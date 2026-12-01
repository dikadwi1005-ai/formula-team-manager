#!/usr/bin/env python3
"""Build regenerated Unity rig variants from the five licensed, packaged neutral GLBs.
No source assets are downloaded or duplicated in git. Preserve every source panel except
duplicate mirror lens underlays; move only selected complete connected aero components.
Round tyre/wheel assemblies around their measured hubs, rather than rotating ellipses.
"""
import argparse, json, struct, sys, math
from pathlib import Path
import numpy as np
from prepare_formula_chassis import components
from chassis_variants import VARIANTS, warped
from rim_profiles import PROFILES, closed_rim
ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT/'scripts'))
from check_formula_chassis import read, MODELS, WHEELS
# Connected islands on the bundled v0.6.11 neutral asset (not arbitrary triangle cropping).
MIDDLE={'mcl40':{0:[29],2:[54]},'r26':{0:[20]},'rb22':{0:[8],2:[38]},'sf26':{2:[2],3:[51]},'w17':{0:[6]}}
# The glTF node/mesh coordinate basis remains unchanged, so Unity's handedness conversion stays consistent.
def generate(path,out,variant=None):
    key=path.stem.removesuffix('_active')
    doc,a,sha=read(path);materials=doc['materials'];names=[m['name'] for m in materials]
    nodes={n['name']:n for n in doc['nodes']}
    group={};radii={};lens={};wheel_centers={};moved=0
    def add(groupName,mat,v,n,t):
        if len(t):group.setdefault((groupName,mat),[]).append((v,n,t))
    for name,node in nodes.items():
        trans=np.asarray(node.get('translation',[0,0,0]),dtype=np.float32)
        prim=doc['meshes'][node['mesh']]['primitives']
        scale=np.ones(3,dtype=np.float32);center=np.zeros(3,dtype=np.float32)
        if name in WHEELS:
            rubber=next(p for p in prim if names[p['material']]=='rubber')
            vv=a(rubber['attributes']['POSITION']);half=(vv.max(0)-vv.min(0))*.5;rad=float((half[1]+half[2])*.5)
            scale[1:]=rad/half[1:]
            center[1:]=(vv.max(0)+vv.min(0))[1:]*.5;wheel_centers[name]=center
            radii[name]={'before_mm':round(float(abs(half[1]-half[2]))*1000,3),'radius_m':round(rad,6)}
        for idx,p in enumerate(prim):
            mat=names[p['material']];v=a(p['attributes']['POSITION']);n=a(p['attributes']['NORMAL']);t=a(p['indices']).reshape(-1,3)
            if name in WHEELS:
                v=(v-center)*scale;n=n/scale;n/=np.linalg.norm(n,axis=1,keepdims=True)
            if name in WHEELS and mat=='wheel_metal':
                profile=PROFILES[out.stem][0 if name in ('wheel_FL','wheel_FR') else 1]
                for m,(rv,rn,rt) in closed_rim(v,1 if trans[0]>0 else -1,profile,out.stem,0 if name in ("wheel_FL","wheel_FR") else 1).items():add(name,m,rv,rn,rt)
                continue
            if variant and name=='body':
                # Keep movable rear wing panels and the separate mirror/headlamp source
                # exactly at their calibrated hinge/lens positions. The spatial warp
                # is zero in those regions by construction.
                v,n=warped(v,n,variant)
            if name=='body' and idx in MIDDLE[key]:
                l=components(a(p['attributes']['POSITION']),t,True);mask=np.isin(l,MIDDLE[key][idx]);assert mask.sum()>40,(key,idx)
                add('rear_secondary',mat,v,n,t[mask]);add(name,mat,v,n,t[~mask]);moved+=int(mask.sum());continue
            if name=='body' and mat=='light_red':
                mid=v[t].mean(axis=1); amber=(mid[:,2]>0)&(abs(mid[:,0])>.45);red=mid[:,2]<-2
                add(name,'light_amber',v,n,t[amber]);add(name,'light_red',v,n,t[red]);add(name,'cockpit',v,n,t[~(amber|red)]);continue
            if name=='body' and mat=='mirror':
                l=components(v,t,True);mask=np.zeros(len(t),bool)
                for c in np.unique(l):
                    z=v[t[l==c]].reshape(-1,3);lo=z.min(0);hi=z.max(0);size=hi-lo;mid=(lo+hi)/2
                    if abs(mid[0])>.45 and mid[2]>0 and size[0]<.06 and size[1]<.06 and size[2]<.075:
                        mask|=l==c
                # A narrow lens from the Ferrari mirror is the source safety-light geometry.
                # Other models already have a light_red lens here: remove its duplicate reflective underlay.
                if key=='sf26':add(name,'light_amber',v,n,t[mask])
                add(name,mat,v,n,t[~mask]);continue
            add(name,mat,v,n,t)
    pivots={name:np.asarray(n.get('translation',[0,0,0]),dtype=np.float32) for name,n in nodes.items()}
    for name,center in wheel_centers.items():pivots[name]+=center
    sec=np.concatenate([v[t.ravel()] for (g,mat),items in group.items() if g=='rear_secondary' for v,n,t in items])
    lo=sec.min(0);hi=sec.max(0);pivots['rear_secondary']=np.array([(lo[0]+hi[0])*.5,(lo[1]+hi[1])*.5,hi[2]],np.float32)
    assert hi[0]-lo[0]>.95 and hi[2]-lo[2]>.09 and moved>100,(key,lo,hi,moved)
    # Local coordinates for the secondary blade were originally the body frame.
    for (g,mat),items in list(group.items()):
        if g=='rear_secondary':group[(g,mat)]=[(v-pivots[g],n,t) for v,n,t in items]
    materials=[dict(m, doubleSided=True,alphaMode='OPAQUE') for m in materials]
    amber={'name':'light_amber','doubleSided':True,'alphaMode':'OPAQUE','pbrMetallicRoughness':{'baseColorFactor':[.25,.11,.01,1],'metallicFactor':.05,'roughnessFactor':.4}}
    materials.append(amber);names.append('light_amber')
    for detail,col,metal,rough in [('carbon',[.035,.043,.054,1],.08,.43),('metal',[.17,.19,.21,1],.78,.31),('white',[.76,.79,.81,1],.52,.36)]:
        name='wheel_disc_'+detail;names.append(name);materials.append({'name':name,'doubleSided':True,'alphaMode':'OPAQUE','pbrMetallicRoughness':{'baseColorFactor':col,'metallicFactor':metal,'roughnessFactor':rough}})
    for name,col,metal,rough in [
        ('wheel_outer_carbon',[.014,.017,.021,1],.14,.52),
        ('wheel_accent_blue',[.025,.12,.64,1],.25,.38),
        ('wheel_accent_cyan',[.12,.46,.80,1],.25,.38),
        ('wheel_accent_purple',[.38,.10,.48,1],.22,.44),
        ('wheel_accent_white',[.76,.78,.80,1],.12,.40),
        ('wheel_accent_lime',[.54,.70,.028,1],.12,.45),
        ('wheel_accent_gold',[.75,.58,.05,1],.56,.33),
        ('wheel_accent_red',[.54,.025,.03,1],.44,.37)]:
        names.append(name);materials.append({'name':name,'doubleSided':True,'alphaMode':'OPAQUE','pbrMetallicRoughness':{'baseColorFactor':col,'metallicFactor':metal,'roughnessFactor':rough}})
    buf=bytearray();views=[];access=[];meshes=[];newnodes=[]
    def put(arr,typ,comp,target):
        arr=np.ascontiguousarray(arr);buf.extend(b'\0'*((-len(buf))%4));offset=len(buf);buf.extend(arr.tobytes())
        views.append({'buffer':0,'byteOffset':offset,'byteLength':arr.nbytes,'target':target})
        ac={'bufferView':len(views)-1,'componentType':comp,'count':len(arr),'type':typ}
        if typ=='VEC3' and target==34962:ac.update(min=arr.min(0).tolist(),max=arr.max(0).tolist())
        access.append(ac);return len(access)-1
    tris=0
    for name,pivot in pivots.items():
        prims=[]
        for mat in names:
            if (name,mat) not in group:continue
            vs=[];ns=[];ts=[];off=0
            for v,n,t in group[(name,mat)]:
                ids,inv=np.unique(t.ravel(),return_inverse=True);vs.append(v[ids]);ns.append(n[ids]);ts.append(inv.reshape(-1,3)+off);off+=len(ids)
            v=np.concatenate(vs).astype('<f4');n=np.concatenate(ns).astype('<f4');t=np.concatenate(ts).astype('<u4').ravel();tris+=len(t)//3
            prims.append({'attributes':{'POSITION':put(v,'VEC3',5126,34962),'NORMAL':put(n,'VEC3',5126,34962)},'indices':put(t,'SCALAR',5125,34963),'material':names.index(mat),'mode':4})
            if mat in ('light_amber','light_red'):lens[mat]=int(len(t)//3)
        assert prims,name
        meshes.append({'name':name,'primitives':prims});newnodes.append({'name':name,'mesh':len(meshes)-1,'translation':pivot.tolist()})
    assert lens.get('light_amber',0)>=10 and lens.get('light_red',0)>=30,(key,lens)
    buf.extend(b'\0'*((-len(buf))%4))
    output={'asset':{'version':'2.0','generator':'Gridforge rig preparation 0.6.21'},'scene':0,'scenes':[{'nodes':list(range(len(newnodes)))}],'nodes':newnodes,'meshes':meshes,'materials':materials,'accessors':access,'bufferViews':views,'buffers':[{'byteLength':len(buf)}]}
    data=json.dumps(output,separators=(',',':')).encode();data+=b' '*((-len(data))%4);out.write_bytes(struct.pack('<4sII',b'glTF',2,12+8+len(data)+8+len(buf))+struct.pack('<I4s',len(data),b'JSON')+data+struct.pack('<I4s',len(buf),b'BIN\0')+buf)
    print(key,'round tyre geometry',radii,'moving middle blade triangles',moved,'lens',lens,flush=True)
    return dict(model=out.stem,base=path.stem,variant=variant is not None,source_sha256=sha,triangles=tris,wheels=radii,middle_triangles=moved,lenses=lens)
def main():
    p=argparse.ArgumentParser();p.add_argument('--source',type=Path,default=ROOT/'assets/native');p.add_argument('--out',type=Path,required=True);args=p.parse_args();args.out.mkdir(parents=True,exist_ok=True)
    report=[generate(args.source/(key+'_active.glb'),args.out/(key+'_active.glb')) for key in MODELS]
    for name,spec in VARIANTS.items():
        report.append(generate(args.source/(spec[0]+'_active.glb'),args.out/(name+'.glb'),spec))
    (args.out/'rig-report.json').write_text(json.dumps(report,indent=2)+'\n')
if __name__=='__main__':main()
