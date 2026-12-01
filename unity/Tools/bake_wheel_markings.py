"""Fit original compound bands to the actual neutral source rubber, in wheel-local coordinates.
The source logo/decal layers stay removed. Output is compact text; no new third-party assets.
"""
import json,struct,math,argparse
from pathlib import Path
import numpy as np
ROOT=Path(__file__).resolve().parents[2]
def load(path,treads=False):
    with open(path,'rb') as f:
        f.read(12);n,_=struct.unpack('<II',f.read(8));doc=json.loads(f.read(n));n,_=struct.unpack('<II',f.read(8));blob=f.read(n)
    def read(i):
        a=doc['accessors'][i];b=doc['bufferViews'][a['bufferView']];n={'VEC3':3,'SCALAR':1}[a['type']];typ={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']]
        return np.frombuffer(blob,dtype=typ,count=a['count']*n,offset=b.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,n)
    result=[]
    for node in doc['nodes']:
        name=node.get('name','')
        if not name.startswith('wheel_'):continue
        prim=next(p for p in doc['meshes'][node['mesh']]['primitives'] if doc['materials'][p['material']]['name']=='rubber')
        v=read(prim['attributes']['POSITION']);tri=v[read(prim['indices']).ravel()].reshape(-1,3,3) if 'indices' in prim else v.reshape(-1,3,3)
        side=1 if node['translation'][0]>0 else -1
        a=tri[:,0];b=tri[:,1]-a;c=tri[:,2]-a;det=b[:,1]*c[:,2]-b[:,2]*c[:,1];valid=np.abs(det)>1e-9;safe=np.where(valid,det,1)
        radius=float(max(np.max(abs(v[:,1])),np.max(abs(v[:,2]))))
        def fit_sidewall(factors,count=96,clear=.0028):
            vertices=[]
            for i in range(count):
                angle=2*math.pi*i/count
                for factor in factors:
                    y=math.cos(angle)*radius*factor;z=math.sin(angle)*radius*factor
                    u=((y-a[:,1])*c[:,2]-(z-a[:,2])*c[:,1])/safe
                    w=(b[:,1]*(z-a[:,2])-b[:,2]*(y-a[:,1]))/safe
                    hit=valid&(u>=-1e-5)&(w>=-1e-5)&(u+w<=1.00001)
                    if not hit.any():raise ValueError((path,name,i,factor))
                    x=side*(np.max(side*(a[:,0]+u*b[:,0]+w*c[:,0])[hit])+clear)
                    vertices.extend([round(-float(x),6),round(y,6),round(z,6)])
            return vertices
        vertices=fit_sidewall((.785,.830))
        # Copy the actual visible-facing rubber triangles instead of guessing a
        # curved sidewall using a loosely fitted annulus. Polar coordinates
        # are evaluated analytically by the shader; no UV seams or bridging.
        sidewall=[]
        if treads:
            normals=read(prim['attributes']['NORMAL'])[read(prim['indices']).ravel()].reshape(-1,3,3)
            radial=np.linalg.norm(tri[:,:,1:],axis=2)/radius
            mask=(side*normals[:,:,0].mean(1)>.03)&(radial.max(1)>.76)&(radial.min(1)<.98)
            real=tri[mask].copy()
            real[:,:,0]=-(real[:,:,0]+side*.0012)
            sidewall=np.round(real.ravel(),6).tolist()
            assert len(sidewall)>2000, (path,name,len(sidewall))
        # Conform dark visual groove channels to the actual tread surface.
        # These are original material-like overlays, not relief/deformed rubber.
        minx,maxx=float(v[:,0].min()),float(v[:,0].max());mid=(minx+maxx)*.5;half=(maxx-minx)*.5
        def surface(x,theta):
            # Intersect a radial ray at fixed axial coordinate with the rubber triangles.
            c0,s0=math.cos(theta),math.sin(theta)
            t0=tri[:,:,2]*c0-tri[:,:,1]*s0
            r0=tri[:,:,1]*c0+tri[:,:,2]*s0
            a0=tri[:,0,0];bx=tri[:,1,0]-a0;cx=tri[:,2,0]-a0
            by=t0[:,1]-t0[:,0];cy=t0[:,2]-t0[:,0]
            det=bx*cy-by*cx;good=np.abs(det)>1e-9;d=np.where(good,det,1)
            u=((x-a0)*cy+t0[:,0]*cx)/d;w=(-bx*t0[:,0]-by*(x-a0))/d
            hit=good&(u>=-1e-5)&(w>=-1e-5)&(u+w<=1.00001)
            if not hit.any():raise ValueError((path,name,'tread',x,theta))
            r=float(np.max((r0[:,0]+u*(r0[:,1]-r0[:,0])+w*(r0[:,2]-r0[:,0]))[hit]))+.0018
            return [-x,r*c0,r*s0]
        def grooves(count,wide):
            out=[]
            def patch(x0,a0,x1,a1,width):
                for j in range(5):
                    l=j/5;h=(j+1)/5
                    aa=x0+(x1-x0)*l;bb=x0+(x1-x0)*h
                    c=a0+(a1-a0)*l;d=a0+(a1-a0)*h
                    q=[surface(aa,c-width),surface(bb,d-width),surface(bb,d+width),surface(aa,c+width)]
                    for k in [0,1,2,0,2,3]:out.extend(round(float(x),6) for x in q[k])
            for j in range(count):
                t=2*math.pi*j/count
                patch(mid-half*.69,t+.057,mid-half*.065,t,.013 if wide else .009)
                patch(mid+half*.065,t,mid+half*.69,t+.057,.013 if wide else .009)
                if wide:
                    patch(mid-half*.38,t+.085,mid+half*.38,t+.085,.008)
            return out
        result.append(dict(name=name,vertices=vertices, radius=round(radius,6),inter=grooves(25,False) if treads else [],wet=grooves(36,True) if treads else [],sidewall=sidewall))
    assert len(result)==4
    return dict(model=path.stem,wheels=result)
parser=argparse.ArgumentParser();parser.add_argument('--source',type=Path,default=ROOT/'assets/native');parser.add_argument('--out',type=Path,default=ROOT/'assets/data/wheel-markings.json');parser.add_argument('--treads',action='store_true');args=parser.parse_args()
models=[load(p,args.treads) for p in sorted(args.source.glob('*_active.glb')) if p.stem!='f226_active']
assert len(models)==5
if not args.treads:
    for m in models:
        for w in m['wheels']:
            for k in ['radius','inter','wet','sidewall']:w.pop(k)
args.out.write_text(json.dumps(dict(models=models),separators=(',',':'))+'\n')
print('PASS 20 actual rubber sidewall profiles; direct surface triangles' if args.treads else 'PASS 20 actual rubber sidewall profiles, 3840 fitted vertices')

