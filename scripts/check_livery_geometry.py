import argparse,json,struct,pathlib,numpy as np
parser=argparse.ArgumentParser(description='Verify paint projection coverage on the authored chassis meshes')
parser.add_argument('root',type=pathlib.Path)
parser.add_argument('--report',type=pathlib.Path)
args=parser.parse_args();root=args.root
report=[]
for fn in sorted(root.glob('*.glb')):
 b=fn.read_bytes();n=struct.unpack_from('<I',b,12)[0];j=json.loads(b[20:20+n]);base=28+n
 def read(i):
  a=j['accessors'][i];v=j['bufferViews'][a['bufferView']];m={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
  return np.frombuffer(b,{5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']],a['count']*m,base+v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,m)
 p=next(n for n in j['nodes'] if n.get('name')=='body')
 mats=j['materials']
 allpos=[]
 for node in j['nodes']:
  if 'mesh' not in node:continue
  for pr in j['meshes'][node['mesh']]['primitives']:
   allpos.append(read(pr['attributes']['POSITION'])+np.array(node.get('translation',[0,0,0])))
 allpos=np.concatenate(allpos)
 half=(allpos.max(0)-allpos.min(0))/2;center=(allpos.max(0)+allpos.min(0))/2
 # Runtime normalizes width to 1.90m and rec enters bounds; normalized coordinates are invariant.
 area=0; top_area=0; side_area=0; total=0
 for pr in j['meshes'][p['mesh']]['primitives']:
  if 'paint_primary' not in mats[pr.get('material',0)]['name']:continue
  v=read(pr['attributes']['POSITION']);norm=read(pr['attributes']['NORMAL']);f=read(pr['indices']).reshape(-1,3)
  # sample vertices, centroids, and barycentric quarter points; report actual primary paint patches.
  q=np.concatenate([v[f].mean(1),v[f[:,0]]*.6+v[f[:,1]]*.2+v[f[:,2]]*.2,v[f[:,1]]*.6+v[f[:,0]]*.2+v[f[:,2]]*.2,v[f[:,2]]*.6+v[f[:,0]]*.2+v[f[:,1]]*.2])
  normals=np.tile(norm[f].mean(1),(4,1));z=.5+.5*(q[:,2]-center[2])/half[2];x=(q[:,0]-center[0])/half[0]
  top=(abs(x)<.14)&(abs(z-.68)<.0425)&(normals[:,1]>.45)
  side=(abs(z-.48)<.06)&(abs(q[:,1]-allpos.min(0)[1]-.58)<.125)&(abs(normals[:,0])>.38)&(abs(x)>.28)
  top_area+=int(top.sum());side_area+=int(side.sum());total+=len(q)
 report.append({'model':fn.stem,'halfLength':round(float(half[2]),3),'halfWidth':round(float(half[0]),3),'centerX':float(center[0]),'centerZ':float(center[2]),'topStampSamples':top_area,'sideStampSamples':side_area,'samples':total})
 assert top_area>20 and side_area>20,(fn,top_area,side_area)
assert len(report)==12, f'Expected 12 independently rigged models, found {len(report)}'
print(json.dumps(report,indent=2))
if args.report:args.report.write_text(json.dumps(report,indent=2)+'\n')
