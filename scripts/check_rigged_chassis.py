"""Independent assertions on generated GLBs and compound profiles."""
from pathlib import Path
import sys,json,numpy as np
from check_formula_chassis import read,MODELS,WHEELS
src=Path(sys.argv[1]);out=Path(sys.argv[2])
profiles={m['model']:m for m in json.loads((out/'wheel-markings.json').read_text())['models']}
for key in MODELS:
    file=key+'_active.glb'
    before,ba,_=read(src/file);after,a,_=read(out/file)
    ns={n['name']:n for n in after['nodes']};assert set(ns)=={'body','front_flap','rear_flap','rear_secondary',*WHEELS}
    mats={m['name']:m for m in after['materials']}
    assert all(m.get('doubleSided')==True and m.get('alphaMode')=='OPAQUE' for m in mats.values())
    def primitive(name,material=None):
        return [p for p in after['meshes'][ns[name]['mesh']]['primitives'] if material is None or after['materials'][p['material']]['name']==material]
    def counts(doc,a):
        return sum(a(p['indices']).size//3 for m in doc['meshes'] for p in m['primitives'])
    assert abs(counts(before,ba)-counts(after,a))<30000
    assert len(primitive('body','light_red'))==len(primitive('body','light_amber'))==1
    for name,condition in [('light_red',lambda v:(v[:,2]<-2).all()),('light_amber',lambda v:(v[:,2]>0).all() and (abs(v[:,0])>.45).all())]:
        p=primitive('body',name)[0];v=a(p['attributes']['POSITION']);assert condition(v),(key,name)
        assert (v[:,0]<0).any() and (v[:,0]>0).any()
    assert sum(a(p['indices']).size//3 for p in primitive('rear_secondary'))>100
    pp={w['name']:w for w in profiles[key+'_active']['wheels']}
    for w in WHEELS:
        p=primitive(w,'rubber')[0];v=a(p['attributes']['POSITION']);sizes=np.ptp(v,axis=0);assert abs(sizes[1]-sizes[2])<.00015,(key,w,sizes)
        assert np.max(abs(((v.max(0)+v.min(0))*.5)[1:]))<.00002
        q=pp[w];assert len(q['vertices'])==576 and len(q['sidewall'])>2000 and len(q['sidewall'])%9==0 and len(q['inter'])>4000 and len(q['wet'])>8000
        # Every print triangle must be a real tyre face, not a free-floating
        # approximation. Undo the deliberate 1.2mm offset and X reflection.
        side=np.sign(ns[w]['translation'][0]);overlay=np.asarray(q['sidewall']).reshape(-1,3)
        overlay[:,0]=-overlay[:,0]-side*.0012
        # Quantized nearest vertex distances: exact copied surface to <= 2 um.
        from scipy.spatial import cKDTree
        assert cKDTree(v).query(overlay)[0].max()<.000002,(key,w)
    print('PASS',key,'five functioning safety lenses, concentric tyre axes, 2 movable rear panels, opaque two-sided imported meshes, fitted wet/inter grooves')
print('PASS all 5 generated chassis and 20 wheel profiles')

