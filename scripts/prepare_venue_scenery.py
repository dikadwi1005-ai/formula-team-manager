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
    # The source Melbourne route is an unsurveyed approximation and omitted
    # Albert Park Lake entirely. The event venue is around a central lake:
    # https://www.australia.gp/en/albert-park-circuit
    # Fit a conservative illustrative water body inside the route; not a shoreline survey.
    approximate_lake=False
    if v["key"]=="melbourne" and not water:
        centre=xy.mean(axis=0);off=xy-centre
        _,axes=np.linalg.eigh(off.T@off);coords=off@axes
        radius=np.ptp(coords,axis=0)*np.array([.27,.34])
        mask=Image.new("1",tuple(size.tolist()),0)
        ImageDraw.Draw(mask).polygon([tuple(q) for q in (xy-origin)/step],fill=1)
        for iy,ix in zip(*np.where(np.asarray(mask))):
            q=origin+np.array([ix+.5,iy+.5])*step
            c=(q-centre)@axes
            # Asymmetric outline, trimmed well inside the actual road corridor.
            ellipse=float(np.sum((c/np.maximum(1,radius))**2))
            if ellipse<1+.12*math.sin(c[1]/85) and nearest(q)>68:
                water.extend([round(q[0],2),round(ground(*q)+.16,2),round(-q[1],2),step])
        approximate_lake=bool(water)
    # Sparse landscapes: bounded clusters in park/forest, keep all trees away from
    # mapped or illustrative water and the existing race/pit corridor.
    if v["key"] in ("melbourne","suzuka"):
        rng=np.random.default_rng(32026+len(v["key"]))
        wet_pts=np.asarray(water,dtype=float).reshape(-1,4)
        tree_pts=[np.array([x,-z]) for x,y,z,t in np.asarray(trees).reshape(-1,4)]
        def clear_water(q):
            return not len(wet_pts) or not np.any(np.sum((wet_pts[:,[0,2]]*np.array([1,-1])-q)**2,axis=1)<18**2)
        tree_pts=[q for q in tree_pts if clear_water(q)]
        trees=[]
        for q in tree_pts:trees.extend([round(q[0],2),round(ground(*q),2),round(-q[1],2),1])
        for i in range(0,len(xy),4):
            tangent=xy[(i+2)%len(xy)]-xy[(i-2)%len(xy)]
            normal=np.array([-tangent[1],tangent[0]])/max(.01,np.linalg.norm(tangent))
            for side in (-1,1):
                for off in (31,63,102):
                    if len(trees)//4>=1100:break
                    q=xy[i]+normal*side*(off+rng.uniform(-9,9))+tangent/max(1,np.linalg.norm(tangent))*rng.uniform(-9,9)
                    if nearest(q)<v["width"]*.5+17 or not clear_water(q):continue
                    if tree_pts and np.min(np.sum((np.asarray(tree_pts)-q)**2,axis=1))<12**2:continue
                    tree_pts.append(q);trees.extend([round(q[0],2),round(ground(*q),2),round(-q[1],2),int(rng.integers(0,2))])
                    generated+=1
    # Original, explicitly procedural race infrastructure, not surveyed buildings.
    # Oriented footprint validation against the full track, pit corridor, mapped
    # buildings/water and other accepted structures prevents objects on asphalt.
    stands=[];services=[];occupied=[]
    obs=np.asarray(builds,dtype=float).reshape(-1,8)
    wet=np.asarray(water,dtype=float).reshape(-1,4)
    npoints=len(xy);length=float(v["length"]);half=v["width"]*.5
    pit_side,entry,exit=v["pit"];pit_span=(exit-entry)%length
    def placement(d,side,depth,long,offset,height,kind):
        i=int((d%length)/length*npoints)%npoints
        tangent=xy[(i+3)%npoints]-xy[(i-3)%npoints]
        tangent=tangent/max(.01,np.linalg.norm(tangent))
        normal=np.array([-tangent[1],tangent[0]])
        # Avoid the pit-side corridor at entry/exit and along the pit lane.
        if side==pit_side and ((d-entry+90)%length)<pit_span+180:return None
        q=xy[i]+normal*side*offset
        frame=np.stack((normal,tangent),axis=1)
        local=(xy-q)@frame
        clearance=float(np.sqrt(np.sum(np.maximum(0,np.abs(local)-np.array([depth,long])*.5)**2,axis=1)).min())
        if clearance<half+5.5:return None
        if len(obs):
            diff=(obs[:,[0,2]]*np.array([1,-1])-q)@frame
            # Conservative bounding circle for existing mapped structures.
            radius=np.sqrt(obs[:,3]**2+obs[:,5]**2)*.5
            sep=np.sqrt(np.sum(np.maximum(0,np.abs(diff)-np.array([depth,long])*.5)**2,axis=1))
            if np.any(sep<radius+2):return None
        if len(wet):
            diff=(wet[:,[0,2]]*np.array([1,-1])-q)@frame
            if np.any(np.all(np.abs(diff)<np.array([depth,long])*.5+wet[:,3,None]*.72,axis=1)):return None
        for prev,r in occupied:
            if np.linalg.norm(q-prev)<r+math.hypot(depth,long)*.5+3:return None
        occupied.append((q,math.hypot(depth,long)*.5))
        yaw=math.degrees(math.atan2(tangent[0],-tangent[1]))
        return [round(q[0],2),round(ground(*q),2),round(-q[1],2),round(depth,2),round(long,2),round(height,2),round(yaw,2),int(side if kind=="stand" else kind)]
    # Prioritise the main straight and scattered braking areas, keeping density bounded.
    for d in np.linspace(60,length-60,20):
        if len(stands)//8>=8:break
        found=None
        for depth,long,offset,height in [(14,50,half+22,6.2),(10,30,half+18,4.6),(8,19,half+15,3.8)]:
            for side in (-pit_side,pit_side):
                found=placement(d,side,depth,long,offset,height,"stand")
                if found:break
            if found:break
        if found:stands.extend(found)
    for j,d in enumerate(np.linspace(135,length-125,36)):
        if len(services)//8>=22:break
        for side in (-1,1):
            size=(5.5,8.5,half+24,3.7) if j%3==0 else (3.5,4.6,half+13.5,2.8)
            found=placement(d,side,*size,1 if j%3==0 else 0)
            if found:services.extend(found);break
    # Remove procedural/surveyed tree renderers that would visibly intersect
    # accepted event structures; original geographic points remain unmodified.
    tree_array=np.asarray(trees,dtype=float).reshape(-1,4)
    if len(tree_array) and occupied:
        keep=np.ones(len(tree_array),dtype=bool)
        for centre,radius in occupied:
            keep &= np.linalg.norm(tree_array[:,[0,2]]*np.array([1,-1])-centre,axis=1)>radius+2.6
        trees=tree_array[keep].reshape(-1).tolist()
    return {"version":2,"key":v["key"],"buildings":builds,"trees":trees,"water":water,"generatedTrees":generated,"approximateLake":approximate_lake,"stands":stands,"services":services}

def main():
    p=argparse.ArgumentParser();p.add_argument("--tracks",type=Path,default=Path("assets/tracks"));p.add_argument("--out",type=Path,default=Path("authored/scenery"));a=p.parse_args()
    a.out.mkdir(parents=True,exist_ok=True)
    for key in VENUES:
        with gzip.open(a.tracks/(key+".venue.track"),"rt") as f:v=json.load(f)
        r=build(v)
        assert len(r["buildings"])%8==0 and len(r["trees"])%4==0
        assert len(r["stands"])%8==0 and len(r["services"])%8==0
        assert all(math.isfinite(x) for x in r["buildings"]+r["trees"]+r["stands"]+r["services"])
        (a.out/(key+".json")).write_text(json.dumps(r,separators=(",",":"))+"\n")
        print(f'{key:14} {len(r["buildings"])//8:4} buildings {len(r["trees"])//4:4} trees {len(r["stands"])//8:2} stands {len(r["services"])//8:2} service structures')
if __name__=="__main__":main()
