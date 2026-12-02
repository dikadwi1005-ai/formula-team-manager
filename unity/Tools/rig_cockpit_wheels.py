#!/usr/bin/env python3
"""Articulate existing licensed steering assemblies without importing mod data.
Move only complete position-welded components inside the measured cockpit region.
Preserve all rendered triangles exactly in the neutral pose."""
import argparse,json,struct
from pathlib import Path
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
def convert(src,dst):
    b=src.read_bytes();n=struct.unpack_from('<I',b,12)[0];j=json.loads(b[20:20+n]);base=28+n
    data=bytearray(b[base:base+int(j['buffers'][0]['byteLength'])])
    def read(i):
        a=j['accessors'][i];v=j['bufferViews'][a['bufferView']];k={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
        return np.frombuffer(b,{5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']],a['count']*k,base+v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,k)
    def put(a,typ,component,target):
        a=np.ascontiguousarray(a);data.extend(b'\0'*((-len(data))%4));offset=len(data);data.extend(a.tobytes())
        q={'buffer':0,'byteOffset':offset,'byteLength':a.nbytes,'target':target};j['bufferViews'].append(q)
        q={'bufferView':len(j['bufferViews'])-1,'componentType':component,'count':len(a),'type':typ}
        if typ=='VEC3':q.update(min=a.min(0).tolist(),max=a.max(0).tolist())
        j['accessors'].append(q);return len(j['accessors'])-1
    body=next(k for k in j['nodes'] if k['name']=='body');mesh=j['meshes'][body['mesh']]
    assert not any(x.get('name')=='cockpit_wheel' for x in j['nodes'])
    old=sum(j['accessors'][p['indices']]['count']//3 for m in j['meshes'] for p in m['primitives'])
    from scipy.spatial import cKDTree
    selected=[];rim=None
    for p in mesh['primitives']:
        name=j['materials'][p['material']]['name']
        if name not in ('cockpit','carbon','mirror','metal_details'):continue
        v=read(p['attributes']['POSITION']);f=read(p['indices']).reshape(-1,3)
        vv,ii=np.unique(np.round(v,4),axis=0,return_inverse=True);af=ii[f]
        a=np.concatenate([af[:,0],af[:,1],af[:,2]]);d=np.concatenate([af[:,1],af[:,2],af[:,0]])
        _,labels=connected_components(coo_matrix((np.ones(len(a)),(a,d)),shape=(len(vv),len(vv))),directed=False)
        label=labels[af[:,0]];parts=[]
        for l in np.unique(label):
            q=vv[labels==l];lo=q.min(0);hi=q.max(0)
            if name=='cockpit':
                inside=lo[0]>=-.18 and hi[0]<=.18 and lo[1]>=.47 and hi[1]<=.80 and lo[2]>=.27 and hi[2]<=.60
            else:
                inside=lo[0]>=-.18 and hi[0]<=.18 and lo[1]>=.45 and hi[1]<=.83 and lo[2]>=.22 and hi[2]<=.62
            if not inside:continue
            mask=label==l;parts.append((mask,q))
            if name=='carbon' and hi[0]-lo[0]>.20:
                if rim is None or mask.sum()>rim[0]:rim=(mask.sum(),q)
        selected.append((name,p,v,f,parts))
    assert rim is not None,(src,'missing carbon rim')
    pivot=(rim[1].min(0)+rim[1].max(0))*.5
    # Only actual wheel-envelope components may rotate. In particular the
    # central upper instrument/visor assembly is attached to the chassis,
    # 10-17cm ahead of the measured rim. Never move it with the rack.
    rlo,rhi=rim[1].min(0),rim[1].max(0)
    def wheel_part(q):
        lo,hi=q.min(0),q.max(0)
        return lo[0]>=rlo[0]-.025 and hi[0]<=rhi[0]+.025 and lo[1]>=rlo[1]-.045 and hi[1]<=rhi[1]+.025 and lo[2]>=rlo[2]-.035 and hi[2]<=rhi[2]+.095
    moving=np.concatenate([q for name,p,v,f,parts in selected if name in ('carbon','cockpit') for _,q in parts if wheel_part(q)])
    tree=cKDTree(moving);wheels=[];fixedPanels=[];counts={}
    for name,p,v,f,parts in selected:
        pick=np.zeros(len(f),bool);fixed=np.zeros(len(f),bool)
        for mask,q in parts:
            if name=='mirror':
                # Internal fixed instrument panel must not be a rotating
                # rim, or a side-view mirror receiving the rear-camera feed.
                fixed|=mask
                continue
            if not wheel_part(q):continue
            if name=='metal_details' and np.min(tree.query(q,k=1)[0])>.025:continue
            pick|=mask
        if fixed.any():
            mat=len(j['materials']);clone=json.loads(json.dumps(j['materials'][p['material']]))
            clone['name']='cockpit_display';j['materials'].append(clone)
            fixedPanels.append(dict(attributes=dict(p['attributes']),indices=put(f[fixed].astype('<u4').ravel(),'SCALAR',5125,34963),material=mat,mode=4))
            p['indices']=put(f[~fixed].astype('<u4').ravel(),'SCALAR',5125,34963)
        if not pick.any():continue
        ids,inv=np.unique(f[pick].ravel(),return_inverse=True)
        p['indices']=put(f[~pick].astype('<u4').ravel(),'SCALAR',5125,34963)
        local=(v[ids]-pivot).astype('<f4');assert np.max(abs(local+pivot-v[ids]))<1e-6
        attrs={}
        for key,index in p['attributes'].items():
            access=j['accessors'][index];a=local if key=='POSITION' else read(index)[ids]
            attrs[key]=put(a,access['type'],access['componentType'],34962)
        wheels.append({'attributes':attrs,'indices':put(inv.astype('<u4'),'SCALAR',5125,34963),'material':p['material'],'mode':4})
        counts[name]=int(pick.sum())
    mesh['primitives'].extend(fixedPanels)
    assert counts.get('cockpit',0)>3000 and counts.get('carbon',0)>1000,(src,counts)
    j['meshes'].append({'name':'cockpit_wheel','primitives':wheels})
    node={'name':'cockpit_wheel','mesh':len(j['meshes'])-1,'translation':(pivot+np.array(body.get('translation',[0,0,0]))).tolist()}
    j['nodes'].append(node);j['scenes'][j.get('scene',0)]['nodes'].append(len(j['nodes'])-1)
    new=sum(j['accessors'][q['indices']]['count']//3 for m in j['meshes'] for q in m['primitives']);assert old==new
    data.extend(b'\0'*((-len(data))%4));j['buffers'][0]['byteLength']=len(data)
    js=json.dumps(j,separators=(',',':')).encode();js+=b' '*((-len(js))%4)
    dst.write_bytes(struct.pack('<4sII',b'glTF',2,28+len(js)+len(data))+struct.pack('<I4s',len(js),b'JSON')+js+struct.pack('<I4s',len(data),b'BIN\0')+data)
    return {'model':src.stem,'triangles':sum(counts.values()),'materials':counts,'pivot':pivot.tolist(),'neutralTriangles':int(old)}
def main():
    p=argparse.ArgumentParser();p.add_argument('source',type=Path);p.add_argument('--out',type=Path,required=True);args=p.parse_args();args.out.mkdir(parents=True,exist_ok=True)
    models=sorted(args.source.glob('*.glb'));assert len(models)==12
    report=[convert(f,args.out/f.name) for f in models];(args.out/'cockpit-wheel-report.json').write_text(json.dumps(report,indent=2)+'\n')
    for r in report:print('PASS',r['model'],r['triangles'],'original triangles articulated',r['pivot'])
if __name__=='__main__':main()
