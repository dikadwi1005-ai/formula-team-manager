#!/usr/bin/env python3
"""Prepare the five CC-BY source chassis as neutral, metric, independently riggable GLBs.
Run with NumPy/SciPy: python prepare_formula_chassis.py SOURCE_DIR OUTPUT_DIR
Input files must be the official original-format GLBs (file names rb22, sf26, w17, mcl40, r26).
Only the original geometry is used; no branded image/decals are carried into output.
"""
import argparse, hashlib, json, struct
from pathlib import Path
import numpy as np
from scipy.sparse import csr_matrix
from scipy.sparse.csgraph import connected_components

# Connected source mesh panels; Ferrari front uses the four unwelded surface islands
# of its top active element. All other selections use welded source-coordinate islands.
FLAPS={
 'rb22':{'front_flap':{6:[26,87],7:[11,25]},'rear_flap':{6:[24],7:[8]}},
 'mcl40':{'front_flap':{3:[50,99],1:[33,60]},'rear_flap':{3:[48],1:[29]}},
 'r26':{'front_flap':{6:[26,65],7:[10,62]},'rear_flap':{6:[29],7:[12]}},
 'w17':{'front_flap':{4:[16,54]},'rear_flap':{4:[18],8:[5]}},
 'sf26':{'front_flap':{0:[2320,2321,2322,2323]},'rear_flap':{0:[49],24:[2]}},
}
MODELS=['rb22','sf26','w17','mcl40','r26']
WHEELS=['wheel_FL','wheel_FR','wheel_RL','wheel_RR']
MATERIALS={
 'paint_primary':([.38,.40,.43,1],.48,.29),
 'paint_secondary':([.11,.13,.16,1],.36,.34),
 'paint_accent':([.61,.65,.68,1],.55,.27),
 'carbon':([.035,.040,.047,1],.23,.43),
 'rubber':([.025,.027,.031,1],0,.72),
 'wheel_metal':([.075,.080,.088,1],.82,.35),
 'brake_disc':([.14,.15,.16,1],.65,.52),
 'cockpit':([.055,.06,.066,1],.05,.53),
 'mirror':([.20,.24,.27,1],.95,.16),
 'light_red':([.28,.012,.015,1],.10,.35),
 'metal_details':([.16,.17,.18,1],.63,.42),
}

def read(path):
 b=path.read_bytes(); n=struct.unpack_from('<I',b,12)[0]; js=json.loads(b[20:20+n]); blob=memoryview(b)[28+n:]
 assert b[:4]==b'glTF' and len(js['nodes'])==1 and len(js['meshes'])==1
 def acc(i):
  a=js['accessors'][i];bv=js['bufferViews'][a['bufferView']]; typ={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']]; num={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]; itemsize=np.dtype(typ).itemsize
  return np.ndarray((a['count'],num),dtype=typ,buffer=blob,offset=bv.get('byteOffset',0)+a.get('byteOffset',0),strides=(bv.get('byteStride',itemsize*num),itemsize)).copy()
 return js,acc,hashlib.sha256(b).hexdigest()

def components(pos,tri,welded=True):
 if welded: _,weld=np.unique(np.round(pos*40000).astype(np.int32),axis=0,return_inverse=True)
 else:weld=np.arange(len(pos),dtype=np.int32)
 tris=weld[tri];edges=np.concatenate([tris[:,[0,1]],tris[:,[1,2]],tris[:,[2,0]]],axis=0)
 m=csr_matrix((np.ones(len(edges)),(edges[:,0],edges[:,1])),shape=(int(weld.max())+1,int(weld.max())+1))
 _,labels=connected_components(m,directed=False)
 return labels[tris[:,0]]

def iswheel(n):return any(x in n for x in ('sidewall','tread','tyre_sides','wheel_hub','discs'))
def material(name,group):
 n=name.lower()
 if 'decal' in n or 'number' in n:return None
 if iswheel(n):
  if 'disc' in n:return 'brake_disc'
  if 'hub' in n:return 'wheel_metal'
  return 'rubber'
 if 'paint' in n:
  if 'paint2' in n:return 'paint_secondary'
  return 'paint_accent' if group in ('front_flap','rear_flap') else 'paint_primary'
 if 'carbon1_white' in n:return 'paint_accent'
 if 'mirror' in n or 'glass' in n:return 'mirror'
 if 'rear_light' in n or 'kers_red' in n:return 'light_red'
 if 'carbon' in n:return 'carbon'
 if 'driver_color' in n or 'colordriver' in n or n.startswith(('redbull_color','mclaren_color')):return 'paint_secondary'
 if any(x in n for x in ('details','detail','chrome','generics','generic')):return 'metal_details' if 'chrome' in n or 'detail' in n else 'cockpit'
 return 'cockpit'

def transform(p,normal=False):
 return p[:,[0,2,1]]*np.array([1,-1,1],dtype=np.float32)

def bounds(arr):return arr.min(axis=0),arr.max(axis=0)

def build(model,source,out):
 j,a,sourcehash=read(source)
 grouped={};source_tris=0;dropped=0;flapcounts={}
 for idx,p in enumerate(j['meshes'][0]['primitives']):
  orig=j['materials'][p['material']]['name']; name=orig.lower()
  pos=a(p['attributes']['POSITION']);norm=a(p['attributes']['NORMAL']);tri=a(p['indices']).reshape(-1,3)
  source_tris+=len(tri)
  if material(name,'body') is None:dropped+=len(tri);continue
  # Keep wheel components independent from the suspension/body mesh. Wheel source
  # triangles are material-isolated and each individual triangle occupies one quadrant.
  groups=np.full(len(tri),'body',dtype='<U12')
  if iswheel(name):
   avg=pos[tri].mean(axis=1)
   for part,mask in zip(WHEELS,[(avg[:,0]>0)&(avg[:,1]>0),(avg[:,0]<0)&(avg[:,1]>0),(avg[:,0]>0)&(avg[:,1]<0),(avg[:,0]<0)&(avg[:,1]<0)]):groups[mask]=part
   assert not (groups=='body').any(),(model,orig,'wheel face has ambiguous side')
  for flap,table in FLAPS[model].items():
   if idx in table:
    labs=components(pos,tri,not(model=='sf26' and flap=='front_flap'))
    mask=np.isin(labs,table[idx]);assert mask.sum()>0,(model,flap,idx)
    groups[mask]=flap
    flapcounts[flap]=flapcounts.get(flap,0)+int(mask.sum())
  for g in np.unique(groups):
   m=material(name,g)
   t=tri[groups==g]
   ids,inv=np.unique(t.ravel(),return_inverse=True)
   grouped.setdefault((str(g),m),[]).append((transform(pos[ids]),transform(norm[ids]),inv.reshape(-1,3)))
 # Metric frame, measured from source tire surfaces rather than guessed wheel origins.
 wheel_bounds={}
 for w in WHEELS:
  tire=np.concatenate([a[0] for a in grouped[(w,'rubber')]])
  lo,hi=bounds(tire);wheel_bounds[w]=(lo,hi,(lo+hi)/2)
  assert .52<hi[1]-lo[1]<.88 and .52<hi[2]-lo[2]<.88,(model,w,lo,hi)
 allp=np.concatenate([p for x in grouped.values() for p,n,t in x])
 lo,hi=bounds(allp)
 rawwb=np.mean([wheel_bounds[x][2][2] for x in WHEELS[:2]])-np.mean([wheel_bounds[x][2][2] for x in WHEELS[2:]])
 scale=np.array([1.90/(hi[0]-lo[0]),1.0,3.38/rawwb],dtype=np.float32)
 offset=np.array([-(lo[0]+hi[0])/2,-lo[1],-(lo[2]+hi[2])/2],dtype=np.float32)
 # Keep the actual shape and metric height, move the four measured axles to common coordinates.
 def world(v):return (v+offset)*scale
 pivots={'body':np.zeros(3,dtype=np.float32)}
 for w,(_,_,center) in wheel_bounds.items():pivots[w]=world(center)
 for flap in ['front_flap','rear_flap']:
  fpos=np.concatenate([p for (g,m),items in grouped.items() if g==flap for p,n,t in items]);fmin,fmax=bounds(fpos)
  assert fmax[0]-fmin[0]>.85 and fmax[2]-fmin[2]<.8,(model,flap,fmin,fmax)
  # Pivot through the fixed leading edge of original blade, not world origin.
  pivots[flap]=world(np.array([0,(fmin[1]+fmax[1])/2,fmax[2] if flap=='front_flap' else fmax[2]],np.float32))
 # Merge by part/material with stable indices, dedup exact coincident faces and remove degeneracy.
 # Paint gets priority where two source panels occupy the same geometric triangle.
 binbuf=bytearray();accessors=[];views=[];meshes=[];nodes=[];matnames=list(MATERIALS);mats=[]
 for name,(c,metal,rough) in MATERIALS.items():
  mats.append({'name':name,'pbrMetallicRoughness':{'baseColorFactor':c,'metallicFactor':metal,'roughnessFactor':rough},'doubleSided':False})
 def add(arr,typ,component,target,limits=False):
  arr=np.ascontiguousarray(arr)
  while len(binbuf)%4:binbuf.append(0)
  offset=len(binbuf);binbuf.extend(arr.tobytes())
  views.append({'buffer':0,'byteOffset':offset,'byteLength':arr.nbytes,'target':target})
  v={'bufferView':len(views)-1,'componentType':component,'count':len(arr),'type':typ}
  if limits:v.update(min=arr.min(axis=0).tolist(),max=arr.max(axis=0).tolist())
  accessors.append(v);return len(accessors)-1
 report={};all_removed=0
 for group,pivot in pivots.items():
  primitives=[];parts=[];geomkeys=[];owner=[]
  bymat=[(m,grouped[(group,m)]) for m in matnames if (group,m) in grouped]
  # Material order prioritises paint over the base carbon in coincident source panels.
  for mat,arrs in bymat:
   pp=[];nn=[];tt=[];nvert=0
   for p,n,t in arrs:pp.append(world(p));nn.append(n/scale);tt.append(t+nvert);nvert+=len(p)
   p=np.concatenate(pp);n=np.concatenate(nn);t=np.concatenate(tt); n/=np.maximum(1e-8,np.linalg.norm(n,axis=1,keepdims=True))
   # Stable position+normal merging preserves source smoothing and hard edges.
   q=np.concatenate([np.round(p*100000),np.round(n*2000)],axis=1).astype(np.int32)
   _,idx,inv=np.unique(q,axis=0,return_index=True,return_inverse=True);p=p[idx];n=n[idx];t=inv[t]
   triq=np.round(p[t]*10000).astype(np.int32)
   # Sort triangle coordinates lexicographically before comparing (ignore winding).
   order=np.lexsort((triq[:,:,2],triq[:,:,1],triq[:,:,0]),axis=1)
   sortedq=np.take_along_axis(triq,order[:,:,None],axis=1).reshape(-1,9)
   geomkeys.append(sortedq);owner.append(np.full(len(t),len(parts),np.int32))
   parts.append((mat,p,n,t))
  keys=np.concatenate(geomkeys);_,first=np.unique(keys,axis=0,return_index=True);keep=np.zeros(len(keys),bool);keep[first]=True
  cur=0;partcount=0
  for mat,p,n,t in parts:
   mask=keep[cur:cur+len(t)];cur+=len(t)
   before=len(t);t=t[mask]
   # Reject zero-area triangles after weld. No UV/image decal surfaces survive.
   area=np.linalg.norm(np.cross(p[t[:,1]]-p[t[:,0]],p[t[:,2]]-p[t[:,0]]),axis=1)
   t=t[area>1e-10];all_removed+=before-len(t)
   if not len(t):continue
   ids,inv=np.unique(t.ravel(),return_inverse=True);p=p[ids]-pivot;n=n[ids];t=inv.reshape(-1,3)
   itype='<u2' if len(p)<65536 else '<u4'
   primitives.append({'attributes':{'POSITION':add(p.astype('<f4'),'VEC3',5126,34962,True),'NORMAL':add(n.astype('<f4'),'VEC3',5126,34962)},'indices':add(t.reshape(-1).astype(itype),'SCALAR',5123 if itype=='<u2' else 5125,34963),'material':matnames.index(mat),'mode':4})
   partcount+=len(t)
  assert partcount>100,(model,group,partcount)
  nodes.append({'name':group,'mesh':len(meshes),'translation':pivot.tolist()});meshes.append({'name':group,'primitives':primitives})
  report[group]={'triangles':partcount,'pivot':pivot.tolist(),'materials':[matnames[p['material']] for p in primitives]}
 assert all(x in report for x in WHEELS+['front_flap','rear_flap','body'])
 # Plain self-contained standard GLB. No third-party texture or trademark images.
 js={'asset':{'version':'2.0','generator':'Gridforge neutral chassis preparation','copyright':'Tyler_Dave (Sketchfab), CC BY 4.0; modified'} ,'scene':0,'scenes':[{'nodes':list(range(len(nodes)))}],'nodes':nodes,'meshes':meshes,'materials':mats,'accessors':accessors,'bufferViews':views,'buffers':[{'byteLength':len(binbuf)}]}
 hdr=json.dumps(js,separators=(',',':')).encode(); hdr+=b' '*((-len(hdr))%4); binbuf.extend(b'\x00'*((-len(binbuf))%4))
 out.write_bytes(struct.pack('<4sII',b'glTF',2,12+8+len(hdr)+8+len(binbuf))+struct.pack('<I4s',len(hdr),b'JSON')+hdr+struct.pack('<I4s',len(binbuf),b'BIN\0')+binbuf)
 dimensions=(hi-lo)*scale
 assert 4.5<dimensions[2]<6.2 and abs(dimensions[0]-1.9)<1e-4
 return {'source_sha256':sourcehash,'source_triangles':source_tris,'removed_decals':dropped,'removed_duplicates_degenerate':all_removed,'output_triangles':sum(x['triangles'] for x in report.values()),'size_bytes':out.stat().st_size,'raw_wheelbase':float(rawwb),'dimensions':dimensions.tolist(),'flap_source_triangles':flapcounts,'parts':report,'output_sha256':hashlib.sha256(out.read_bytes()).hexdigest()}

if __name__=='__main__':
 p=argparse.ArgumentParser();p.add_argument('source',type=Path);p.add_argument('dest',type=Path);ar=p.parse_args();ar.dest.mkdir(parents=True,exist_ok=True)
 results={}
 for model in MODELS:
  results[model]=build(model,ar.source/(model+'.glb'),ar.dest/(model+'_active.glb'))
  print(model,json.dumps({k:v for k,v in results[model].items() if k!='parts'}),flush=True)
 (ar.dest/'chassis_report.json').write_text(json.dumps(results,indent=2))
