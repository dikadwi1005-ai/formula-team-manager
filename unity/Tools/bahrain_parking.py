"""Enhance the mapped parallel access grid at the south-west BIC car park.
All rows follow existing OSM segments, are terrain-projected and excluded from source
road/kerb/runoff meshes. Parking bay dimensions and paint are original approximations.
"""
import math
import numpy as np
from bahrain_access_roads import SurfaceIndex

def build_parking(arch,scene,map_data,occupied,asphalt,indices):
    sand,paved=SurfaceIndex(),SurfaceIndex()
    for obj in arch.source_objects:
        tex=(obj['tex'] or '').lower()
        ix=sand if tex=='desertsand.png' else paved if any(t in tex for t in ('asphalt','runoff','curb','concrete','concdal')) else None
        if ix is None:continue
        v=obj['v']-arch.origin
        for _,_,refs in obj['faces']:
            for j in range(1,len(refs)-1):
                tri=v[[refs[k][0] for k in (0,j,j+1)]]
                ix.add(tri)
    def quad(name,mat,q,lift):
        lo,hi=q.min(0),q.max(0)
        if paved.overlaps(lo-.3,hi+.3) or any(np.all(hi>=a) and np.all(lo<=b) for a,b in occupied):return False
        probes=np.vstack((q,q.mean(0)))
        if np.min(np.sum((probes[:,None,:]-arch.world[None,:,[0,2]])**2,axis=2))<45**2:return False
        hh=[sand.height(x) for x in q]
        if any(h is None for h in hh) or max(hh)-min(hh)>1.1:return False
        pts=[(p[0],h+lift,p[1]) for p,h in zip(q,hh)]
        scene.quad(name,mat,*pts,uv=[(p[0]/8,-p[2]/8) for p in pts],shade=True)
        return True
    stalls=0;rows=0;vehicles=0
    for idx in indices:
        width,x,y,xx,yy=map_data['roads'][idx]
        a,b=arch.transform(np.array([[x,-y],[xx,-yy]]));length=float(np.linalg.norm(b-a))
        if length<100 or width>5:continue
        tangent=(b-a)/length;side=np.array([-tangent[1],tangent[0]])
        row_stalls=0
        for sign in (-1,1):
            n=sign*side
            # Leave clear gap to existing pavement strips, then add perpendicular parking bays.
            for d in np.arange(8,length-10,7.5):
                p=a+tangent*d;far=p+5.4*n+2.9*n;near=p+2.8*n
                def patch(u0,u1,s0,s1):return np.array([p+tangent*u0+n*s0,p+tangent*u1+n*s0,p+tangent*u1+n*s1,p+tangent*u0+n*s1])
                if not quad('ParkingApron',asphalt,patch(-3.7,3.7,2.8,8.3),.12):continue
                # U markings laid above the contiguous parking pavement.
                good=True
                for a0,a1,b0,b1 in ((-1.32,-1.18,3.0,7.9),(1.18,1.32,3.0,7.9),(-1.32,1.32,7.76,7.9)):
                    good &= quad('ParkingPaint','ParkingPaint',patch(a0,a1,b0,b1),.158)
                row_stalls+=int(good)
                # Populate every third counted mapped bay, only when all paint
                # and pavement fit. This is event atmosphere, not a claim about
                # the actual occupants or precise vehicle models.
                if good and (int(d/7.5)+idx+sign)%3==0:
                    center=p+5.5*n
                    corners=np.array([center+tangent*x+n*y for x,y in [(-.94,-2.16),(.94,-2.16),(.94,2.16),(-.94,2.16)]])
                    hh=[sand.height(q) for q in corners]
                    if all(v is not None for v in hh) and max(hh)-min(hh)<.7:
                        ground_plane=np.linalg.lstsq(np.array([[1,-.94,-2.16],[1,.94,-2.16],[1,.94,2.16],[1,-.94,2.16]]),hh,rcond=None)[0]
                        def q(x,z,y):
                            # Fit the original terrain once, the scene applies DEM relief once.
                            base=float(ground_plane@np.array([1,x,z]))+.12
                            return (center[0]+tangent[0]*x+n[0]*z,base+y,center[1]+tangent[1]*x+n[1]*z)
                        coat=['ServiceRoof','WhiteSteel','Limestone'][(vehicles+idx)%3]
                        # Faceted original sedan/van silhouettes, wheel wells,
                        # tapered roof with dark windshield, all under 40 faces.
                        low=[q(-.91,-2.10,.28),q(.91,-2.10,.28),q(.91,2.10,.28),q(-.91,2.10,.28)]
                        high=[q(-.89,-2.06,.79),q(.89,-2.06,.79),q(.89,2.06,.68),q(-.89,2.06,.68)]
                        roof=[q(-.68,-1.14,1.43),q(.68,-1.14,1.43),q(.67,.94,1.43),q(-.67,.94,1.43)]
                        for k in range(4):
                            m=(k+1)%4
                            scene.quad('ParkingVehicles',coat,low[k],low[m],high[m],high[k])
                            scene.quad('ParkingVehicles','ServiceDoor',high[k],high[m],roof[m],roof[k])
                        scene.quad('ParkingVehicles',coat,*roof)
                        for wheel_side in (-1,1):
                            for off in (-1.30,1.28):
                                # Wheel volume is kept inside the vehicle hull.
                                wheel_x=wheel_side*.91
                                scene.quad('ParkingVehicles','BlackFrame',q(wheel_x,off-.31,0),q(wheel_x,off+.31,0),q(wheel_x,off+.31,.50),q(wheel_x,off-.31,.50))
                        vehicles+=1
        stalls+=row_stalls
        rows+=row_stalls>0
    print('Mapped parking rows',rows,'bays',stalls)
    return dict(mapped_parking_rows=int(rows),mapped_parking_bays=int(stalls),mapped_parked_vehicles=int(vehicles))
