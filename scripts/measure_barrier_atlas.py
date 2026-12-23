#!/usr/bin/env python3
"""Measure real barrier surface distances from exported road-facing GLB triangles.
No guessed walls or extrapolation into absent meshes."""
import argparse,json,struct
from pathlib import Path
import numpy as np
from scipy.spatial import cKDTree

def measure(glb,route):
    data=glb.read_bytes()
    js_len,=struct.unpack_from('<I',data,12)
    doc=json.loads(data[20:20+js_len]); bin_start=28+js_len
    materials={i for i,m in enumerate(doc['materials']) if 'tr-barrier' in m.get('name','').lower()}
    if not materials: raise ValueError('No authored barrier material')
    triangles=[]
    for mesh in doc['meshes']:
        for p in mesh['primitives']:
            if p.get('material') not in materials:continue
            ac=doc['accessors'][p['attributes']['POSITION']]; bv=doc['bufferViews'][ac['bufferView']]
            if p.get('indices') is not None or ac['type']!='VEC3' or bv.get('byteStride',12)!=12:raise ValueError('Unexpected barrier layout')
            xyz=np.frombuffer(data,'<f4',count=ac['count']*3,offset=bin_start+bv.get('byteOffset',0)+ac.get('byteOffset',0)).reshape(-1,3).copy()
            xyz[:,0]*=-1
            triangles.append(xyz.reshape(-1,3,3))
    tris=np.concatenate(triangles)
    # Reject near-horizontal decoration; only a vertical physical barrier is a wall.
    normal=np.cross(tris[:,1]-tris[:,0],tris[:,2]-tris[:,0]); norm=np.linalg.norm(normal,axis=1)
    tris=tris[(norm>1e-4)&(np.abs(normal[:,1])/np.maximum(norm,1e-6)<.55)&(np.ptp(tris[:,:,1],axis=1)>.30)]
    if len(tris)==0:raise ValueError('No physical barrier walls')
    # Segments in Unity x,z frame, with height range from actual source vertices.
    plane=tris[:,:,[0,2]]
    a=plane.reshape(-1,2);b=np.roll(plane,-1,axis=1).reshape(-1,2)
    delta=b-a;center=(a+b)*.5
    radii=np.linalg.norm(delta,axis=1)*.5
    tree=cKDTree(center)
    p=np.array(route['path']).reshape(-1,3);xy=p[:,[0,1]].copy();xy[:,1]*=-1
    tangent=np.roll(xy,-2,axis=0)-np.roll(xy,2,axis=0)
    tangent/=np.maximum(np.linalg.norm(tangent,axis=1)[:,None],1e-6)
    right=np.stack((tangent[:,1],-tangent[:,0]),axis=1)
    walls=np.zeros((len(p),2))
    for k,(pos,r) in enumerate(zip(xy,right)):
        ids=tree.query_ball_point(pos,32+float(radii.max()))
        if not ids:continue
        ids=np.asarray(ids);v=delta[ids];q=a[ids]-pos
        cross=lambda x,y:x[...,0]*y[...,1]-x[...,1]*y[...,0]
        den=cross(r,v);valid=np.abs(den)>1e-6
        den=np.where(valid,den,1)
        distance=cross(q,v)/den;u=cross(q,r)/den
        valid&=(u>=-.00001)&(u<=1.00001)&(np.abs(distance)>=route['width']*.5+.18)&(np.abs(distance)<=32)
        for side,sign in enumerate((-1,1)):
            d=distance[valid&(distance*sign>0)]*sign
            if len(d):walls[k,side]=d.min()
    # Require adjacent samples to remove isolated triangle corners without
    # interpolating through wall openings.
    for side in range(2):
        x=walls[:,side];x[(np.roll(x,1)==0)&(np.roll(x,-1)==0)]=0
    route['barrierLeft']=np.round(walls[:,0],3).tolist()
    route['barrierRight']=np.round(walls[:,1],3).tolist()
    report={'triangles':len(tris),'samples':len(p),'left':int(np.count_nonzero(walls[:,0])),'right':int(np.count_nonzero(walls[:,1])),'max_reach_m':32}
    if not report['left']+report['right']:raise ValueError('No route-facing barrier intersections')
    return report

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--glb',default='authored/bahrain_dilmun.glb');parser.add_argument('--route',default='authored/bahrain_authored_route.json');parser.add_argument('--report',default='authored/barrier-atlas-report.json');args=parser.parse_args()
    path=Path(args.route);route=json.loads(path.read_text())
    report=measure(Path(args.glb),route);path.write_text(json.dumps(route,separators=(',',':')))
    Path(args.report).write_text(json.dumps(report,indent=2));print('Measured barrier atlas:',report)
