#!/usr/bin/env python3
"""Generate Unity-ready scenery from GRIDFORGE's existing geographic venue datasets.
No Unreal game mesh, textures or executable content is consumed.
"""
import argparse, gzip, json, math
from pathlib import Path
import numpy as np

VENUES=("melbourne","catalunya","hungaroring","jeddah","monaco","monza","shanghai","silverstone","suzuka")

def build(v):
    route=np.asarray(v["path"],dtype=float).reshape(-1,3)
    xy=route[:,:2]
    terrain=v["terrain"]
    import base64
    h=np.frombuffer(base64.b64decode(terrain["h"]),dtype="<i2").reshape(terrain["ny"],terrain["nx"])*.1
    def ground(x,y):
        ix=np.clip((x-terrain["x"])/terrain["step"],0,terrain["nx"]-1)
        iy=np.clip((y-terrain["y"])/terrain["step"],0,terrain["ny"]-1)
        i,j=int(ix),int(iy);u,w=ix-i,iy-j
        return (h[j,i]*(1-u)*(1-w)+h[j,min(i+1,terrain["nx"]-1)]*u*(1-w)+h[min(j+1,terrain["ny"]-1),i]*(1-u)*w+h[min(j+1,terrain["ny"]-1),min(i+1,terrain["nx"]-1)]*u*w)-.45
    def nearest(q): return float(np.sqrt(np.min(np.sum((xy-q)**2,axis=1))))
    builds=[];trees=[];water=[]
    for raw in v.get("buildings",[]):
        if len(raw)<8 or (len(raw)-2)%2:continue
        pts=np.array(raw[2:],dtype=float).reshape(-1,2)
        center=pts.mean(axis=0)
        if nearest(center)>260:continue
        off=pts-center
        matrix=off.T@off
        w,rot=np.linalg.eigh(matrix)
        u=rot[:,1];w=np.array([-u[1],u[0]])
        zz=off@np.stack((u,w),axis=1)
        size=zz.max(axis=0)-zz.min(axis=0)
        midpoint=(zz.max(axis=0)+zz.min(axis=0))*.5
        centre=center+u*midpoint[0]+w*midpoint[1]
        # A conservative rectangular envelope can cross the road for irregular buildings.
        # Keep neighbouring building exteriors clear of actual track/pit corridor.
        local=(xy-centre)@np.stack((u,w),axis=1)
        distance=np.sqrt(np.sum(np.maximum(0,np.abs(local)-size*.5)**2,axis=1)).min()
        if distance<v["width"]*.5+6:continue
        cx,cy=centre
        builds.extend([round(cx,2),round(ground(cx,cy),2),round(-cy,2),round(max(.75,min(100,size[0])),2),round(max(2,min(40,raw[0])),2),round(max(.75,min(100,size[1])),2),round(math.degrees(math.atan2(u[0],-u[1])),2),int(raw[1])])
    for raw in v.get("trees",[]):
        if len(raw)<3:continue
        x,y,typ=raw[:3];d=nearest((x,y))
        if v["width"]*.5+14<d<180:trees.extend([round(x,2),round(ground(x,y),2),round(-y,2),int(typ)])
    # For datasets with no recorded tree points, add explicitly procedural
    # landscaping in safe terrain corridors, not fabricated surveyed objects.
    generated=0
    if not trees and v["style"] in ("park","forest","coast") and v["key"]!="jeddah":
        rng=np.random.default_rng(2026+len(v["key"]))
        for i in range(0,len(xy),9):
            tangent=xy[(i+1)%len(xy)]-xy[(i-1)%len(xy)]
            n=np.array([-tangent[1],tangent[0]])/max(.01,np.linalg.norm(tangent))
            for side in (-1,1):
                q=xy[i]+n*side*rng.uniform(30,74)
                if nearest(q)>v["width"]*.5+18:
                    trees.extend([round(q[0],2),round(ground(*q),2),round(-q[1],2),0]);generated+=1
    # Rasterise actual water polygons on a 12m geographic grid and keep road clear.
    from PIL import Image,ImageDraw
    step=12;origin=xy.min(axis=0)-230;size=np.ceil((xy.max(axis=0)-origin+230)/step).astype(int)
    for raw in v.get("water",[]):
        if len(raw)<7 or (len(raw)-1)%2:continue
        pts=(np.asarray(raw[1:],dtype=float).reshape(-1,2)-origin)/step
        mask=Image.new("1",tuple(size.tolist()),0);ImageDraw.Draw(mask).polygon([tuple(q) for q in pts],fill=1)
        for iy,ix in zip(*np.where(np.asarray(mask))):
            q=origin+np.array([ix+.5,iy+.5])*step
            if nearest(q)>v["width"]*.5+step*1.45:
                water.extend([round(q[0],2),round(raw[0],2),round(-q[1],2),step])
    return {"version":1,"key":v["key"],"buildings":builds,"trees":trees,"water":water,"generatedTrees":generated}

def main():
    p=argparse.ArgumentParser();p.add_argument("--tracks",type=Path,default=Path("assets/tracks"));p.add_argument("--out",type=Path,default=Path("authored/scenery"));a=p.parse_args()
    a.out.mkdir(parents=True,exist_ok=True)
    for key in VENUES:
        with gzip.open(a.tracks/(key+".venue.track"),"rt") as f:v=json.load(f)
        r=build(v)
        assert len(r["buildings"])%8==0 and len(r["trees"])%4==0
        assert all(math.isfinite(x) for x in r["buildings"]+r["trees"])
        (a.out/(key+".json")).write_text(json.dumps(r,separators=(",",":"))+"\n")
        print(f'{key:14} {len(r["buildings"])//8:4} buildings {len(r["trees"])//4:4} trees')
if __name__=="__main__":main()
