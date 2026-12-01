"""Original hub-concentric tyres and fitted 2026 race number paint. Operate on authored GLBs only."""
import argparse,json,math,struct
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont

SEGMENTS=128
# Cross section of independently authored slick: rounded shoulder, flat sidewall and bead.
PROFILE=[(-.49,.58),(-.50,.67),(-.50,.76),(-.495,.83),(-.48,.90),(-.45,.95),(-.40,.982),(-.32,1),
         (.32,1),(.40,.982),(.45,.95),(.48,.90),(.495,.83),(.50,.76),(.50,.67),(.49,.58),(.37,.565),(-.37,.565)]

class Glb:
    def __init__(self,path):
        b=path.read_bytes();l=struct.unpack_from('<I',b,12)[0];self.doc=json.loads(b[20:20+l]);self.blob=bytearray(b[28+l:])
    def read(self,i):
        a=self.doc['accessors'][i];v=self.doc['bufferViews'][a['bufferView']]
        n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
        return np.frombuffer(self.blob,dtype={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']],count=a['count']*n,offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,n).copy()
    def put(self,a,kind,comp,target):
        a=np.ascontiguousarray(a);self.blob.extend(b'\0'*((-len(self.blob))%4));o=len(self.blob);self.blob.extend(a.tobytes())
        d=self.doc;d['bufferViews'].append(dict(buffer=0,byteOffset=o,byteLength=a.nbytes,target=target))
        acc=dict(bufferView=len(d['bufferViews'])-1,componentType=comp,count=len(a),type=kind)
        if kind=='VEC3':acc.update(min=a.min(0).tolist(),max=a.max(0).tolist())
        d['accessors'].append(acc);return len(d['accessors'])-1
    def write(self,p):
        self.blob.extend(b'\0'*((-len(self.blob))%4));self.doc['buffers'][0]['byteLength']=len(self.blob)
        d=json.dumps(self.doc,separators=(',',':')).encode();d+=b' '*((-len(d))%4)
        p.write_bytes(struct.pack('<4sII',b'glTF',2,28+len(d)+len(self.blob))+struct.pack('<I4s',len(d),b'JSON')+d+struct.pack('<I4s',len(self.blob),b'BIN\0')+self.blob)

def round_tyre(g,node):
    d=g.doc;mesh=d['meshes'][node['mesh']];p=next(p for p in mesh['primitives'] if d['materials'][p['material']]['name']=='rubber')
    old=g.read(p['attributes']['POSITION']);radius=float(max(abs(old[:,1]).max(),abs(old[:,2]).max()));low,high=old[:,0].min(),old[:,0].max()
    width=float(high-low);mid=float((low+high)/2)
    profile=np.array([(mid+x*width,r*radius) for x,r in PROFILE])
    angle=np.arange(SEGMENTS)*math.tau/SEGMENTS;cs=np.cos(angle);sn=np.sin(angle)
    v=[];n=[];idx=[]
    for i,(x,r) in enumerate(profile):
        # profile winding: inner left to outer left, across tread to right.
        tangent=profile[(i+1)%len(profile)]-profile[(i-1)%len(profile)]
        normal=np.array([-tangent[1],tangent[0]]);normal/=np.linalg.norm(normal)
        v.extend(np.column_stack([np.full(SEGMENTS,x),r*cs,r*sn]))
        n.extend(np.column_stack([np.full(SEGMENTS,normal[0]),normal[1]*cs,normal[1]*sn]))
        for j in range(SEGMENTS):
            a=i*SEGMENTS+j;b=i*SEGMENTS+(j+1)%SEGMENTS;c=((i+1)%len(profile))*SEGMENTS+j;e=((i+1)%len(profile))*SEGMENTS+(j+1)%SEGMENTS
            idx.extend([a,b,c,b,e,c])
    v=np.asarray(v,dtype='<f4');n=np.asarray(n,dtype='<f4');idx=np.asarray(idx,dtype='<u4')
    # Check actual geometric face winding, not just supplied normals.
    t=v[idx.reshape(-1,3)];cross=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])
    if np.sum(cross*n[idx.reshape(-1,3)].mean(1))<0:idx=idx.reshape(-1,3)[:,[0,2,1]].copy().ravel()
    delta=float(np.max(np.ptp(np.linalg.norm(v[:,1:],axis=1).reshape(-1,SEGMENTS),axis=1)))
    assert delta<1e-6 and abs(np.ptp(v[:,1])-np.ptp(v[:,2]))<1e-6 and np.isfinite(n).all()
    p['attributes']={'POSITION':g.put(v,'VEC3',5126,34962),'NORMAL':g.put(n,'VEC3',5126,34962)}
    p['indices']=g.put(idx,'SCALAR',5125,34963)
    return {'wheel':node['name'],'radius':radius,'maxRingDeviationMm':delta*1000,'segments':SEGMENTS}

def ray_grid(tri,m,xs,zs):
    # Highest local body surface at each point. Only the actual exposed paint is valid.
    lo=tri.min(1);hi=tri.max(1)
    mask=(lo[:,0]<=xs[-1]+1e-6)&(hi[:,0]>=xs[0]-1e-6)&(lo[:,2]<=zs[-1]+1e-6)&(hi[:,2]>=zs[0]-1e-6)
    tri=tri[mask];m=m[mask];lo=lo[mask];hi=hi[mask]
    a=tri[:,0];b=tri[:,1]-a;c=tri[:,2]-a;det=b[:,0]*c[:,2]-b[:,2]*c[:,0];safe=np.where(abs(det)>1e-10,det,1)
    ys=np.full((len(zs),len(xs)),-np.inf);mat=np.full(ys.shape,-1,dtype=int)
    for i,z in enumerate(zs):
        for j,x in enumerate(xs):
            cand=(lo[:,0]<=x+1e-6)&(hi[:,0]>=x-1e-6)&(lo[:,2]<=z+1e-6)&(hi[:,2]>=z-1e-6)&(abs(det)>1e-10)
            ids=np.where(cand)[0];aa=a[ids];bb=b[ids];cc=c[ids];dd=safe[ids]
            u=((x-aa[:,0])*cc[:,2]-(z-aa[:,2])*cc[:,0])/dd;v=(bb[:,0]*(z-aa[:,2])-bb[:,2]*(x-aa[:,0]))/dd
            hit=(u>=-1e-5)&(v>=-1e-5)&(u+v<=1.00001)
            if hit.any():
                y=np.where(hit,aa[:,1]+u*bb[:,1]+v*cc[:,1],-np.inf);k=y.argmax();ys[i,j]=y[k];mat[i,j]=m[ids[k]]
    return ys,mat

def number_placement(g,model,tyres):
    d=g.doc;body=next(n for n in d['nodes'] if n['name']=='body');tri=[];m=[];world=[]
    primary=next(i for i,m0 in enumerate(d['materials']) if m0['name']=='paint_primary')
    for node in d['nodes']:
        if 'mesh' not in node:continue
        for p in d['meshes'][node['mesh']]['primitives']:
            v=g.read(p['attributes']['POSITION'])+np.array(node.get('translation',[0,0,0]));world.append(v)
            if node==body:
                f=g.read(p['indices']).reshape(-1,3);tri.append(v[f]);m.extend([p['material']]*len(f))
    tri=np.concatenate(tri);m=np.asarray(m);world=np.concatenate(world)
    center=(world.max(0)+world.min(0))/2;half=np.ptp(world,axis=0)/2
    wheels=[n for n in d['nodes'] if n['name'] in ('wheel_FL','wheel_FR','wheel_RL','wheel_RR')]
    ground=np.mean([n['translation'][1]-next(t['radius'] for t in tyres if t['wheel']==n['name']) for n in wheels])
    # Seek the uninterrupted upper nose between axle and tip; print is never projected over a join.
    # Use small geometry-scaled patch, uniform digit height on all teams.
    best=None
    for width in [.24,.22,.20,.18,.16,.14]:
        for start in [1.79,1.87,1.96,1.68,2.02,1.57,1.46]:
            end=start+.28;xs=np.linspace(-width/2,width/2,13);zs=np.linspace(start,end,17)
            y,mt=ray_grid(tri,m,xs,zs)
            if not (mt==primary).all():continue
            jump=max(abs(np.diff(y,axis=0)).max(),abs(np.diff(y,axis=1)).max())
            if jump>.025:continue
            # Dense independent validation over the entire print rectangle.
            yy,mm=ray_grid(tri,m,np.linspace(-width/2,width/2,33),np.linspace(start,end,41))
            if not (mm==primary).all() or max(abs(np.diff(yy,axis=0)).max(),abs(np.diff(yy,axis=1)).max())>.022:continue
            best=(width,start,end,yy);break
        if best:break
    if best is None:raise ValueError('No continuous nose paint patch '+model)
    w,start,end,y=best
    # y limits are normalized by half length and measured relative to wheel ground.
    # At runtime coordinates are centered / scaled exactly the same way.
    rec=dict(model=model,x=float(center[0]/half[0]),z=float((.5*(start+end)-center[2])/half[2]),
             width=float(w/half[0]),length=float((end-start)/half[2]),
             low=float((y.min()-ground-.009)/half[2]),high=float((y.max()-ground+.009)/half[2]),
             coverage=1353,rawWidth=w,rawStart=start,rawEnd=end)
    return rec

def atlas(font_path,out):
    # Each cell has safe padding and its own optical centering; no squeezed seven-segment figures.
    size=128;ss=3;im=Image.new('RGBA',(size*10,size*10),(0,0,0,255))
    font=ImageFont.truetype(str(font_path),96*ss)
    for i in range(1,100):
        # Single and double digit share cap height; preserve natural aspect ratio.
        t=str(i);bbox=font.getbbox(t);layer=Image.new('L',((bbox[2]-bbox[0])+12*ss,(bbox[3]-bbox[1])+12*ss));draw=ImageDraw.Draw(layer)
        draw.text((6*ss-bbox[0],6*ss-bbox[1]),t,font=font,fill=255,stroke_width=0)
        ink=layer.crop(layer.getbbox());ratio=min(108*ss/ink.width,94*ss/ink.height)
        ink=ink.resize((max(1,round(ink.width*ratio)),max(1,round(ink.height*ratio))),Image.Resampling.LANCZOS)
        cell=Image.new('L',(size*ss,size*ss));cell.paste(ink,((size*ss-ink.width)//2,(size*ss-ink.height)//2))
        from PIL import ImageFilter
        outline=cell.filter(ImageFilter.MaxFilter(23))
        r=cell.resize((size,size),Image.Resampling.LANCZOS);g=outline.resize((size,size),Image.Resampling.LANCZOS)
        im.paste(Image.merge('RGBA',(r,g,Image.new('L',(size,size)),Image.new('L',(size,size),255))),((i%10)*size,(9-i//10)*size))
    im.save(out)

def main():
    p=argparse.ArgumentParser();p.add_argument('root',type=Path);p.add_argument('--font',type=Path,required=True);args=p.parse_args()
    report=[];placements=[]
    for f in sorted(args.root.glob('*.glb')):
        g=Glb(f);w=[round_tyre(g,n) for n in g.doc['nodes'] if n.get('name') in ('wheel_FL','wheel_FR','wheel_RL','wheel_RR')];assert len(w)==4
        rec=number_placement(g,f.stem,w);g.write(f);placements.append(rec);report.append(dict(model=f.stem,wheels=w,number=rec))
        print(f.stem,'4 concentric wheels, uninterrupted nose:',rec['rawWidth'],rec['rawStart'],flush=True)
    assert len(report)==12
    (args.root/'wheel-number-report.json').write_text(json.dumps(report,indent=2)+'\n')
    (args.root/'number-placement.json').write_text(json.dumps({'models':placements},separators=(',',':'))+'\n')
    atlas(args.font,args.root/'race-numbers.png')
if __name__=='__main__':main()
