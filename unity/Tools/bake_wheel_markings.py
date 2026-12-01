"""Fit original compound bands to the actual neutral source rubber, in wheel-local coordinates.
The source logo/decal layers stay removed. Output is compact text; no new third-party assets.
"""
import json,struct,math
from pathlib import Path
import numpy as np
ROOT=Path(__file__).resolve().parents[2]
def load(path):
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
        vertices=[]
        for i in range(96):
            angle=2*math.pi*i/96
            for factor in (.785,.830):
                y=math.cos(angle)*radius*factor;z=math.sin(angle)*radius*factor
                u=((y-a[:,1])*c[:,2]-(z-a[:,2])*c[:,1])/safe
                w=(b[:,1]*(z-a[:,2])-b[:,2]*(y-a[:,1]))/safe
                hit=valid&(u>=-1e-5)&(w>=-1e-5)&(u+w<=1.00001)
                if not hit.any():raise ValueError((path,name,i,factor))
                x=side*(np.max(side*(a[:,0]+u*b[:,0]+w*c[:,0])[hit])+.0028)
                # Unity's glTF coordinate conversion mirrors X. Exactly conform to actual outer side.
                vertices.extend([round(-float(x),6),round(y,6),round(z,6)])
        result.append(dict(name=name,vertices=vertices))
    assert len(result)==4
    return dict(model=path.stem,wheels=result)
models=[load(p) for p in sorted((ROOT/'assets/native').glob('*_active.glb')) if p.stem!='f226_active']
assert len(models)==5
(ROOT/'assets/data/wheel-markings.json').write_text(json.dumps(dict(models=models),separators=(',',':'))+'\n')
print('PASS 20 actual rubber sidewall profiles, 3840 fitted vertices')
