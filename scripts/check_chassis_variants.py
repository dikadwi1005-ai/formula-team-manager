"""Verify all runtime chassis derivatives with independent GLB decoding.
No assumption of exact manufacturer dimensions or livery.
"""
from pathlib import Path
import hashlib, sys
import numpy as np
from check_formula_chassis import read,WHEELS
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'unity/Tools'))
from chassis_variants import VARIANTS
from rim_profiles import PROFILES
root=Path(sys.argv[1])
# Conservative polygon used by the traffic solver (metre car-frame x/z).
hull=np.array([(-.68,-2.78),(.68,-2.78),(.968,-2.32),(.968,2.43),(.18,2.78),(-.18,2.78),(-.968,2.43),(-.968,-2.32)])
def arrays(doc,a,node,material=None):
    return [a(p['attributes']['POSITION']) for p in doc['meshes'][node['mesh']]['primitives'] if material is None or doc['materials'][p['material']]['name']==material]
def geometry(name):
    d,a,sha=read(root/(name+'.glb'));nodes={n['name']:n for n in d['nodes']}
    allpts=np.concatenate([v+np.array(n.get('translation',[0,0,0])) for node,n in nodes.items() for v in arrays(d,a,n)])
    return d,a,nodes,allpts,sha
def check_hull(p,name):
    lo,hi=p.min(0),p.max(0);p=(p-(lo+hi)/2)[:,[0,2]]
    for a,b in zip(hull,np.roll(hull,-1,axis=0)):
        cross=(b[0]-a[0])*(p[:,1]-a[1])-(b[1]-a[1])*(p[:,0]-a[0])
        assert cross.min()>-.002,(name,'outside collision envelope',cross.min())
    assert 1.89<hi[0]-lo[0]<1.91 and 5.2<hi[2]-lo[2]<5.56,(name,hi-lo)
bases={key+'_active':geometry(key+'_active') for key in ('rb22','sf26','w17','mcl40','r26')}
sha={x[-1] for x in bases.values()};wheel_hash=set()
for name,(d,a,ns,p,_sha) in bases.items():
    check_hull(p,name)
    wheel_hash.add(hashlib.sha256(b"".join(v.tobytes() for w in ("wheel_FL","wheel_RL") for v in arrays(d,a,ns[w]) if v is not None)).hexdigest())
for name,spec in VARIANTS.items():
    base=spec[0]+'_active';src,sa,sn,bp,_=bases[base];d,a,ns,p,fingerprint=geometry(name)
    assert fingerprint not in sha;sha.add(fingerprint)
    assert set(ns)==set(sn)
    check_hull(p,name)
    for name2 in ('front_flap','rear_flap','rear_secondary',*WHEELS):
        np.testing.assert_allclose(ns[name2].get('translation'),sn[name2].get('translation'),atol=.0001)
    for w in WHEELS:
        z=arrays(d,a,ns[w],'rubber')[0];ori=arrays(src,sa,sn[w],'rubber')[0]
        np.testing.assert_array_equal(z,ori)
        rim=arrays(d,a,ns[w],'wheel_metal')[0];prev=arrays(src,sa,sn[w],'wheel_metal')[0]
        assert len(rim)>500
        assert np.max(np.linalg.norm(rim[:,1:],axis=1))<np.max(np.linalg.norm(z[:,1:],axis=1))*.75
        assert rim[:,0].min()>z[:,0].min()-.002 and rim[:,0].max()<z[:,0].max()+.002
    h=hashlib.sha256(b"".join(v.tobytes() for w in ('wheel_FL','wheel_RL') for v in arrays(d,a,ns[w]))).hexdigest();assert h not in wheel_hash;wheel_hash.add(h)
    old=arrays(src,sa,sn['body'],'paint_primary')[0];new=arrays(d,a,ns['body'],'paint_primary')[0]
    assert old.shape==new.shape
    delta=np.max(np.linalg.norm(old-new,axis=1));assert delta>.016,(name,delta)
    print('PASS',name, 'body warp',round(float(delta)*1000,1),'mm, original tyre and calibrated pivots,',PROFILES[name][0][0],PROFILES[name][1][0],'front/rear ribs')
for name,profiles in PROFILES.items():
    d,a,ns,p,_=geometry(name)
    for w in WHEELS:
        profile=profiles[0 if w in ('wheel_FL','wheel_FR') else 1]
        prim=next(x for x in d['meshes'][ns[w]['mesh']]['primitives'] if d['materials'][x['material']]['name']=='wheel_disc_'+profile[-1])
        v=a(prim['attributes']['POSITION']);t=a(prim['indices']).reshape(-1,3)
        yz=v[t][:,:,1:];area=np.abs(np.cross(yz[:,1]-yz[:,0],yz[:,2]-yz[:,0])).sum()*.5
        radius=np.linalg.norm(v[:,1:],axis=1).max()
        assert area>np.pi*radius**2*.98,(name,w,area,radius)
        assert np.ptp(v[:,0])<.049
        if profile[-2] in ('molded','recess') and profile[0]>0:assert np.ptp(v[:,0])>.003
        assert any(d['materials'][x['material']]['name']=='wheel_outer_carbon' for x in d['meshes'][ns[w]['mesh']]['primitives'])
    print('PASS closed front/rear wheel faces',name)
assert len(sha)==12 and len(wheel_hash)==12
print('PASS 12 unique geometry and rim resources, conservative physical envelope')
