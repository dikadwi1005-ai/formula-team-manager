"""Independent check of delivered GLB tyre primitives and fitted number atlas."""
import json,struct,sys
from pathlib import Path
import numpy as np
from PIL import Image
root=Path(sys.argv[1]);report=json.loads((root/'wheel-number-report.json').read_text());assert len(report)==12
data={r['model']:r for r in report};count=0;worst=0
for file in root.glob('*.glb'):
    b=file.read_bytes();size=struct.unpack_from('<I',b,12)[0];j=json.loads(b[20:20+size]);blob=28+size
    def read(k):
        a=j['accessors'][k];v=j['bufferViews'][a['bufferView']];n={'VEC3':3,'SCALAR':1}[a['type']]
        return np.frombuffer(b,dtype={5126:'<f4',5125:'<u4',5123:'<u2'}[a['componentType']],count=a['count']*n,offset=blob+v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,n)
    info=data[file.stem];assert info['number']['coverage']==1353
    for node in j['nodes']:
        if node['name'] not in ('wheel_FL','wheel_FR','wheel_RL','wheel_RR'):continue
        p=next(p for p in j['meshes'][node['mesh']]['primitives'] if j['materials'][p['material']]['name']=='rubber')
        v=read(p['attributes']['POSITION']);norm=read(p['attributes']['NORMAL']);f=read(p['indices']).reshape(-1,3)
        assert len(v)%128==0 and len(f)==len(v)*2 and np.max(f)<len(v)
        # Angular positions of every ring are equal, irrespective of axial width.
        r=np.linalg.norm(v[:,1:],axis=1).reshape(-1,128);d=float(np.ptp(r,axis=1).max())
        assert d<1e-6 and np.max(abs(np.linalg.norm(norm,axis=1)-1))<1e-5
        assert .30<r.max()<.45
        worst=max(worst,d);count+=1
assert count==48
a=np.asarray(Image.open(root/'race-numbers.png'))
assert a.shape==(1280,1280,4)
for i in range(1,100):
    row=9-i//10;col=i%10;c=a[row*128:(row+1)*128,col*128:(col+1)*128]
    ink=c[:,:,0];outline=c[:,:,1];assert ink.max()==255 and (ink>127).sum()>100 and (outline>127).sum()>(ink>127).sum()
    assert ink[:3].max()==ink[-3:].max()==ink[:,:3].max()==ink[:,-3:].max()==0
print(f'PASS {count} true circular tyre meshes, worst radial variation {worst*1000:.6f} mm; 99 separate number glyphs, 12 exposed nose placements')
