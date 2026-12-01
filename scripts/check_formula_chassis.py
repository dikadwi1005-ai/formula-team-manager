#!/usr/bin/env python3
"""Independently check packaged GLB shapes, joint pivots, materials and topology."""
import json,struct,sys,hashlib
from pathlib import Path
import numpy as np
MODELS=('rb22','sf26','w17','mcl40','r26')
WHEELS=('wheel_FL','wheel_FR','wheel_RL','wheel_RR')
def read(p):
 b=p.read_bytes();assert b[:4]==b'glTF' and struct.unpack_from('<I',b,8)[0]==len(b)
 n=struct.unpack_from('<I',b,12)[0];j=json.loads(b[20:20+n]);raw=memoryview(b)[28+n:]
 def a(i):
  x=j['accessors'][i];v=j['bufferViews'][x['bufferView']];dt=np.dtype({5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[x['componentType']]);c={'SCALAR':1,'VEC3':3,'VEC2':2}[x['type']];return np.ndarray((x['count'],c),dtype=dt,buffer=raw,offset=v.get('byteOffset',0)+x.get('byteOffset',0),strides=(v.get('byteStride',dt.itemsize*c),dt.itemsize)).copy()
 return j,a,hashlib.sha256(b).hexdigest()
def check(p):
 j,a,h=read(p);nodes={n['name']:n for n in j['nodes']}
 assert set(nodes)=={'body','front_flap','rear_flap',*WHEELS},p
 assert not j.get('images') and not j.get('textures'),p
 mats={m['name'] for m in j['materials']};assert {'paint_primary','paint_secondary','paint_accent','rubber','carbon'}<=mats,p
 parts={};positions=[];geometry_hash=hashlib.sha256()
 for name,node in nodes.items():
  center=np.array(node.get('translation',[0,0,0]),dtype=np.float64);assert 'rotation' not in node and 'scale' not in node,p
  ntri=0;ps=[]
  for q in j['meshes'][node['mesh']]['primitives']:
   pos=a(q['attributes']['POSITION']);norm=a(q['attributes']['NORMAL']);idx=a(q['indices']).reshape(-1,3)
   assert np.isfinite(pos).all() and np.isfinite(norm).all() and idx.max()<len(pos),p
   assert (np.linalg.norm(norm,axis=1)>.9).all(),p
   # No zero area triangles; preserve authored shape even after optimisation.
   area=np.linalg.norm(np.cross(pos[idx[:,1]]-pos[idx[:,0]],pos[idx[:,2]]-pos[idx[:,0]]),axis=1)
   assert not (area<1e-12).any(),(p,name,'degenerate')
   ps.append(pos+center);ntri+=len(idx)
  ps=np.concatenate(ps)
  if name=='body':geometry_hash.update(np.round(ps*100000).astype('<i4').tobytes())
  parts[name]={'pivot':center,'triangles':ntri,'bounds':(ps.min(axis=0),ps.max(axis=0))}
  positions.append(ps)
 ps=np.concatenate(positions);lo=ps.min(axis=0);hi=ps.max(axis=0)
 assert 1.88<hi[0]-lo[0]<1.92 and 4.5<hi[2]-lo[2]<6.2 and .9<hi[1]-lo[1]<1.4,p
 for name in WHEELS:
  pt=parts[name];pivot=pt['pivot'];mn,mx=pt['bounds'];size=mx-mn
  assert .50<size[1]<.86 and .50<size[2]<.90 and .12<size[0]<.55 and pt['triangles']>3000,(p,name,size)
  assert np.linalg.norm(pivot-(mn+mx)/2)<.06,(p,name,'hub not centred')
 wb=np.mean([parts[n]['pivot'][2] for n in WHEELS[:2]])-np.mean([parts[n]['pivot'][2] for n in WHEELS[2:]])
 assert abs(wb-3.38)<.02,(p,wb)
 assert parts['wheel_FL']['pivot'][0]>0>parts['wheel_FR']['pivot'][0] and parts['wheel_RL']['pivot'][0]>0>parts['wheel_RR']['pivot'][0],p
 assert parts['front_flap']['pivot'][2]>1.8 and parts['rear_flap']['pivot'][2]<-1.8,p
 assert all(parts[n]['triangles']>500 for n in ('front_flap','rear_flap')),p
 n=sum(t['triangles'] for t in parts.values());assert 110000<n<160000,(p,n)
 print(f'PASS {p.stem}: {n:,} triangles; {hi[0]-lo[0]:.3f}m width, {hi[2]-lo[2]:.3f}m length; {wb:.3f}m wheelbase; four separate wheels, two original wing blades, neutral materials')
 return h,geometry_hash.hexdigest(),n
if __name__=='__main__':
 result=[check(Path(sys.argv[1])/(k+'_active.glb')) for k in MODELS]
 assert len({r[0] for r in result})==5 and len({r[1] for r in result})==5
 print('PASS five unique source chassis body geometries')
