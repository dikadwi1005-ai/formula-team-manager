"""Fit original Unity model pivots from actual produced GLB triangles.
No mod assets or animation curves are used. The report includes swept
cross-section clearance tests; preserves every neutral source vertex.
"""
import argparse,json,struct,math
from pathlib import Path
import numpy as np
from scipy.spatial import ConvexHull,QhullError
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components

def read_glb(path):
    raw=path.read_bytes();size=struct.unpack_from('<I',raw,12)[0];doc=json.loads(raw[20:20+size]);base=28+size
    def read(i):
        a=doc['accessors'][i];v=doc['bufferViews'][a['bufferView']];sz={'VEC3':3,'SCALAR':1}[a['type']]
        return np.frombuffer(raw,dtype={5126:'<f4',5125:'<u4',5123:'<u2'}[a['componentType']],count=a['count']*sz,offset=base+v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,sz)
    return doc,read
def geometry(doc,read,name):
    n=next(n for n in doc['nodes'] if n['name']==name);origin=np.array(n.get('translation',[0,0,0]));ts=[]
    for p in doc['meshes'][n['mesh']]['primitives']:
        v=read(p['attributes']['POSITION'])+origin;ts.append(v[read(p['indices']).reshape(-1,3)])
    return np.concatenate(ts),origin
def section(t,x):
    t=t[(t[:,:,0].min(1)<x)&(t[:,:,0].max(1)>=x)]
    seg=[]
    for q in t:
        pts=[]
        for i in range(3):
            a=q[i];b=q[(i+1)%3]
            if (a[0]<=x<b[0]) or (b[0]<=x<a[0]):
                pts.append((a+(b-a)*(x-a[0])/(b[0]-a[0]))[1:])
        if len(pts)==2:seg.append(pts)
    return np.asarray(seg,dtype=float).reshape(-1,2,2)
def hull(v):
    v=np.unique(np.round(np.asarray(v).reshape(-1,2),6),axis=0)
    if len(v)<3:return None
    try:return v[ConvexHull(v).vertices]
    except QhullError:return None
def components(segments):
    # Connected contours, not a hull spanning unrelated fixed objects.
    if len(segments)==0:return []
    v,ids=np.unique(np.round(segments.reshape(-1,2),4),axis=0,return_inverse=True)
    parent=np.arange(len(v))
    def find(a):
        while parent[a]!=a:parent[a]=parent[parent[a]];a=parent[a]
        return a
    for a,b in ids.reshape(-1,2):parent[find(a)]=find(b)
    label=np.array([find(i) for i in range(len(v))]);out=[]
    for i in np.unique(label):
        h=hull(v[label==i])
        if h is not None:out.append(h)
    return out
def incidence(p):
    vals,vec=np.linalg.eigh(np.cov(p.T));u=vec[:,1];u*=1 if u[1]>=0 else -1
    return math.degrees(math.atan2(u[0],u[1])),u
def pivot(p,fraction):
    # Chord fractions start at the leading edge (+z). Pick centre thickness.
    _,u=incidence(p);n=np.array([-u[1],u[0]]);q=p@u;v=p@n
    return u*(q.max()+(q.min()-q.max())*fraction)+n*(v.min()+v.max())*.5
def rotate(poly,p,a):
    r=math.radians(a);c,s=math.cos(r),math.sin(r)
    return (poly-p)@np.array([[c,s],[-s,c]])+p
def penetration(a,b):
    # Separating-axis test on convex section envelopes. Positive = overlap.
    edge=np.concatenate([np.roll(a,-1,axis=0)-a,np.roll(b,-1,axis=0)-b])
    length=np.linalg.norm(edge,axis=1);edge=edge[length>1e-8];length=length[length>1e-8]
    axes=np.column_stack([-edge[:,1],edge[:,0]])/length[:,None]
    x=a@axes.T;y=b@axes.T
    return max(0,float(np.min(np.minimum(x.max(0),y.max(0))-np.maximum(x.min(0),y.min(0)))))
def s01(a):
    a=np.clip(a,0,1);return a*a*(3-2*a)
def phases(t,mode):
    # All positions are deterministic functions of the same reversible command.
    if mode==1:return s01(t*1.23),s01((t-.13)/.87)
    if mode==2:return s01((t-.13)/.87),s01(t*1.23)
    if mode==3:return s01(t*1.4),s01((t-.27)/.73)
    if mode==4:return s01((t-.27)/.73),s01(t*1.4)
    if mode==5:return s01(t*1.65),s01((t-.39)/.61)
    if mode==6:return s01((t-.39)/.61),s01(t*1.65)
    return s01(t),s01(t)

def fit(path):
    d,read=read_glb(path);ts={};origin={}
    for k in ('front_flap','rear_flap','rear_secondary','body','cockpit_wheel'):ts[k],origin[k]=geometry(d,read,k)
    # Slice at actual span stations rather than fitting to the outer AABB.
    fw=ts['front_flap'].reshape(-1,3);rw=ts['rear_flap'].reshape(-1,3);half=min(np.max(abs(rw[:,0])),np.max(abs(ts['rear_secondary'][:,:,0])))
    front_xs=np.max(abs(fw[:,0]))*np.array([.27,.49,.70,.86])
    rear_xs=half*np.array([.20,.44,.66,.85])
    body=ts['body']
    def fixed(x,front=False):
        seg=section(body,x)
        if front:seg=seg[(seg[:,:,0].min(1)>.11)&(seg[:,:,0].max(1)<.46)&(seg[:,:,1].min(1)>1.77)]
        else:seg=seg[(seg[:,:,0].min(1)>.72)&(seg[:,:,1].max(1)<-2.10)]
        return components(seg)
    front_sections=[]
    for x in front_xs:
        p=hull(section(ts['front_flap'],x))
        if p is not None:front_sections.append((p,fixed(x,True)))
    rear_sections=[]
    for x in rear_xs:
        p=hull(section(ts['rear_flap'],x));q=hull(section(ts['rear_secondary'],x))
        assert p is not None and q is not None
        rear_sections.append((p,q,fixed(x)))
    assert len(front_sections)>=3
    fc=front_sections[1][0];uc=rear_sections[1][0];lc=rear_sections[1][1]
    fpoints=np.unique(np.round(fw[(np.abs(fw[:,0])>.25*np.max(abs(fw[:,0])))&(np.abs(fw[:,0])<.73*np.max(abs(fw[:,0])))][:,1:],5),axis=0)
    fa=min(-5,incidence(fpoints)[0]);ua=min(-10,incidence(uc)[0]);la=min(-8,incidence(lc)[0])
    fa=float(np.clip(fa+1,-28,-5));ua=float(np.clip(ua+3,-80,-8));la=float(np.clip(la+3,-42,-5))
    def front_score(p,a):
        m=0
        for t in np.linspace(0,1,13):
            for f,obstacles in front_sections:
                moved=rotate(f,p,a*s01(t))
                for o in obstacles:m=max(m,penetration(moved,o)-penetration(f,o))
        return max(0,m)
    def score(up,lo,angle,lower,phase,samples=13):
        m=0
        for t in np.linspace(0,1,samples):
            a,b=phases(t,phase)
            for u,l,obs in rear_sections:
                uu=rotate(u,up,angle*a);ll=rotate(l,lo,lower*b)
                m=max(m,penetration(uu,ll)-penetration(u,l))
                for o in obs:m=max(m,penetration(uu,o)-penetration(u,o),penetration(ll,o)-penetration(l,o))
        return max(0,m)
    # Cache neutral overlaps, reduce inner search to candidate progress and fixed profiles.
    fn=(1e9,None,None)
    for fr in [.05,.12,.28,.46,.62,.76,.90,.96]:
        p=pivot(fc,fr)
        for scale in [1,.90,.80,.70,.58,.45,.30]:
            a=fa*scale;m=front_score(p,a);cost=m*12000+(1-scale)*9+abs(fr-.46)*.7
            if cost<fn[0]:fn=(cost,p,a)
    _,fp,fa=fn
    def fit_rear(angle,flip=False):
        best=None
        for uf in ([.50,.58,.64,.72,.78,.86,.90] if flip else [.50,.64,.78,.90]):
            up=pivot(uc,uf)
            for lf in [.50,.66,.80,.92]:
                lo=pivot(lc,lf)
                for phase in ([0,1,2,3,4,5,6] if flip else [0,1,2,3,4]):
                    for lower in [la,la*.75,la*.50] if not flip else [la,la*.82,la*.62,la*.4,0.]:
                        m=score(up,lo,angle,lower,phase,9)
                        cost=m*8000+abs(lower-la)*.11+abs(uf-.64)*.8+abs(lf-.66)*.6+(phase!=0)*.2
                        if best is None or cost<best[0]:best=(cost,up,lo,angle,lower,phase,m)
                    # If a full-amplitude phase is entirely clear, retain it but
                    # continue evaluating other hinges for the best fixed position.
        _,up,lo,angle,lower,phase,m=best
        worst=score(up,lo,angle,lower,phase,33)
        if flip and worst>.001:
            # A measured axis may lie anywhere inside the central section.
            # Fine tune the location by millimetres, not by moving the panel.
            bounds=ConvexHull(uc).equations
            best=(worst,up,lo)
            for dy in [-.003,-.0015,0,.0015,.003]:
                for dz in [-.003,-.0015,0,.0015,.003]:
                    p=up+np.array([dy,dz])
                    if np.max(bounds[:,:2]@p+bounds[:,2])>.0004:continue
                    m=score(p,lo,angle,lower,phase,33)
                    if m<best[0]:best=(m,p,lo)
            worst,up,lo=best
        return up,lo,angle,lower,phase,worst
    up,lp,ua,la2,phase,rear_error=fit_rear(ua)
    # Only source teams documented with different upper assembly modes need inversion.
    flip_angle=180 if path.stem=='sf26_active' else -180 if path.stem=='rb22_active' else -166 if path.stem=='mcl40_active' else 0
    if flip_angle:
        fup,flp,fang,fla,fphase,flip_error=fit_rear(flip_angle,True)
    else:fup,flp,fang,fla,fphase,flip_error=up,lp,ua,la2,phase,rear_error
    # The rim/hand grips determine the tilted steering rotation axis.
    node=next(n for n in d['nodes'] if n['name']=='cockpit_wheel')
    rim=next(p for p in d['meshes'][node['mesh']]['primitives'] if d['materials'][p['material']]['name']=='carbon')
    v=read(rim['attributes']['POSITION']);f=read(rim['indices']).reshape(-1,3)
    vv,ii=np.unique(np.round(v,4),axis=0,return_inverse=True);af=ii[f]
    links=np.concatenate([af[:,0],af[:,1],af[:,2]]);ends=np.concatenate([af[:,1],af[:,2],af[:,0]])
    _,labels=connected_components(coo_matrix((np.ones(len(links)),(links,ends)),shape=(len(vv),len(vv))),directed=False)
    rimLabel=np.argmax(np.bincount(labels[af[:,0]]));cw=vv[labels==rimLabel]
    vals,vec=np.linalg.eigh(np.cov(cw.T));axis=vec[:,0];axis=np.array([0.,axis[1],axis[2]]);axis*=1 if axis[2]>=0 else -1;axis/=np.linalg.norm(axis)
    assert abs(axis[2])>.75,(path,axis)
    cp=np.zeros(3)
    def local(p,name):return [0.,float(p[0]-origin[name][1]),float(p[1]-origin[name][2])]
    # Independent hinge positions for the conventional and inversion secondary
    # geometries. Runtime chooses before the command, never translates a moving flap.
    result=dict(model=path.stem,frontPivot=local(fp,'front_flap'),frontAngle=fa,
        rearPivot=local(up,'rear_flap'),rearAngle=ua,secondaryPivot=local(lp,'rear_secondary'),secondaryAngle=la2,rearPhase=int(phase),
        flipPivot=local(fup,'rear_flap'),flipSecondaryPivot=local(flp,'rear_secondary'),flipAngle=fang,flipSecondaryAngle=fla,flipPhase=int(fphase),
        cockpitPivot=cp.tolist(),cockpitAxis=axis.tolist(),frontNewOverlapMm=front_score(fp,fa)*1000,rearNewOverlapMm=rear_error*1000,flipNewOverlapMm=flip_error*1000)
    return result

def main():
    p=argparse.ArgumentParser();p.add_argument('root',type=Path);a=p.parse_args();report=[]
    for f in sorted(a.root.glob('*.glb')):
        r=fit(f);report.append(r);print(f.stem,'front/rear/flip extra overlap mm',*[round(r[x],3) for x in ('frontNewOverlapMm','rearNewOverlapMm','flipNewOverlapMm')],flush=True)
    assert len(report)==12
    (a.root/'articulation.json').write_text(json.dumps({'models':report},indent=2)+'\n')
if __name__=='__main__':main()
