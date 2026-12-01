"""Independent projection check on the actual exported GLB and authored route."""
import json, struct, sys
from pathlib import Path
import numpy as np

base=Path(sys.argv[1] if len(sys.argv)>1 else "authored")
blob=(base/"bahrain_dilmun.glb").read_bytes()
assert blob[:4]==b"glTF"
n,kind=struct.unpack_from("<I4s",blob,12)
assert kind==b"JSON"
doc=json.loads(blob[20:20+n])
offset=20+n+8
road=[]; pit=[]
for m in doc["meshes"]:
    if m["name"].startswith("Road_"): target=road
    elif m["name"].startswith("Pit_"): target=pit
    else: continue
    for p in m["primitives"]:
        ac=doc["accessors"][p["attributes"]["POSITION"]]
        v=doc["bufferViews"][ac["bufferView"]]
        assert ac["componentType"]==5126 and ac["type"]=="VEC3"
        xyz=np.frombuffer(blob,dtype="<f4",count=ac["count"]*3,offset=offset+v.get("byteOffset",0)+ac.get("byteOffset",0)).reshape(-1,3).copy()
        xyz[:,0]*=-1
        target.append(xyz.reshape(-1,3,3))
road=np.concatenate(road)
pit=np.concatenate(pit)
venue=json.loads((base/"bahrain_authored_route.json").read_text())
v=np.asarray(venue["path"]).reshape(-1,3)[:,[0,2,1]]
v[:,2]*=-1
banks=np.asarray(venue["banks"])
# Independent physical handedness test: T1 must turn right and lap is clockwise.
xy=v[:,[0,2]]
t=np.roll(xy,-1,axis=0)-xy
heading=np.arctan2(t[:,1],t[:,0])
winding=float(np.degrees(np.sum((np.roll(heading,-1)-heading+np.pi)%(2*np.pi)-np.pi)))
assert abs(winding+360)<.01 and venue["pit"][0]==1, (winding,venue["pit"])
assert np.ptp(v[:,1])>12, "DEM relief was lost"
h0=xy[round(400/venue["length"]*len(v))]-xy[round(380/venue["length"]*len(v))]
h1=xy[round(520/venue["length"]*len(v))]-xy[round(500/venue["length"]*len(v))]
assert h0[0]*h1[1]-h0[1]*h1[0]<0, "T1 is not right-handed"
print("PASS Bahrain clockwise winding, right-hand Turn 1, right-side pit and geographic relief",winding,float(np.ptp(v[:,1])))
length=venue["length"]
steps=len(v)
def sample(d):
    q=(d%length)/length*steps
    i=int(q); f=q-i
    a,b,c,e=(v[(i+x)%steps] for x in (-1,0,1,2))
    p=b+.5*f*(c-a+f*(2*a-5*b+4*c-e+f*(3*b-3*c+e-a)))
    t=.5*(c-a+f*(2*(2*a-5*b+4*c-e)+3*f*(3*b-3*c+e-a)))
    t=t/np.linalg.norm(t[[0,2]])
    angle=(banks[i]+f*(banks[(i+1)%steps]-banks[i]))*np.pi/180
    return p,np.array([t[2],np.tan(angle),-t[0]])
def check(p,tri):
    q=p[[0,2]]
    a=tri[:,0,:][:,[0,2]]; b=tri[:,1,:][:,[0,2]]-a; c=tri[:,2,:][:,[0,2]]-a
    r=q-a
    det=b[:,0]*c[:,1]-b[:,1]*c[:,0]
    valid=np.abs(det)>1e-8
    det=np.where(valid,det,1)
    u=(r[:,0]*c[:,1]-r[:,1]*c[:,0])/det
    w=(b[:,0]*r[:,1]-b[:,1]*r[:,0])/det
    y=tri[:,0,1]+u*(tri[:,1,1]-tri[:,0,1])+w*(tri[:,2,1]-tri[:,0,1])
    return np.any(valid&(u>=-.001)&(w>=-.001)&(u+w<=1.001)&(np.abs(y-p[1])<.65))
miss=[]
for d in np.arange(0,length,4):
    p,n=sample(d)
    for l in (0,-5.7,5.7):
        if not check(p+n*l,road):miss.append((float(d),l))
print("Main road misses:",len(miss),miss[:30])
allp=np.concatenate((road,pit))
side,entry,exit=venue["pit"];span=(exit-entry)%length
miss2=[]
for d in np.arange(0,span,4):
    p,n=sample(entry+d)
    if venue.get("pitDrive"):
        speed_lane,entry_taper,exit_taper,service_lane,approach=venue["pitDrive"]
        sm=lambda t:max(0,min(1,t))**2*(3-2*max(0,min(1,t)))
        l=side*speed_lane*min(sm(d/entry_taper),sm((span-d)/exit_taper))
    else:l=side*(venue["width"]*.5+4.3)*max(0,min(1,d/75,(span-d)/75))
    if not check(p+n*l,allp):miss2.append((float((entry+d)%length),l))
print("Pit misses:",len(miss2),miss2[:30])
print("Actual GLB road triangles:",len(road),"pit-side triangles:",len(pit))
assert not miss and not miss2, "Exported pavement alignment failed"
print("PASS GLB route/pit projection")
if venue.get("surfaceHeights"):
    import base64
    heights=np.frombuffer(base64.b64decode(venue["surfaceHeights"]),dtype="<i2").reshape(steps,venue["surfaceLaneCount"])
    assert np.count_nonzero(heights!=32767)>steps*14
    for name,count in [("GridPaint_24",24),("PitBoxPaint_12",12)]:
        mesh=next(m for m in doc["meshes"] if m["name"]==name)
        ac=doc["accessors"][mesh["primitives"][0]["attributes"]["POSITION"]];bv=doc["bufferViews"][ac["bufferView"]]
        vs=np.frombuffer(blob,dtype="<f4",count=ac["count"]*3,offset=offset+bv.get("byteOffset",0)+ac.get("byteOffset",0)).reshape(-1,3).copy();vs[:,0]*=-1
        assert len(vs)==count*18
        for p in vs:
            assert check(p,allp),("paint not on actual pavement",name,p)
    gates=venue["pitLimiter"]
    assert abs(gates[1]-gates[0]-421)<.001 and gates[0]<venue["pitBoxes"][0]<venue["pitBoxes"][1]<gates[1]<span
    mark=next(m for m in doc["meshes"] if m["name"]=="PitExitPaint_WhiteBoundary")
    ac=doc["accessors"][mark["primitives"][0]["attributes"]["POSITION"]];bv=doc["bufferViews"][ac["bufferView"]]
    vs=np.frombuffer(blob,dtype="<f4",count=ac["count"]*3,offset=offset+bv.get("byteOffset",0)+ac.get("byteOffset",0)).reshape(-1,3).copy();vs[:,0]*=-1
    assert len(vs)==(62+30)*6
    for point in vs:
        assert check(point,allp),("pit exit paint off actual pavement",point)
    print("PASS independent pit limiter gates, 62m solid boundary and broken merge paint")
    for i in range(12):
        a,b=venue["pitBoxes"];d=entry+a+(b-a)*i/11;p,n=sample(d)
        for lane in (service_lane-1.1,service_lane,service_lane+1.1):
            assert check(p+n*lane,allp),("pit service clearance",i,lane)
    assert len(venue["floodlights"])//3>=100
    print("PASS height atlas, 24 grid and 12 service marks, actual authored floodlight positions")



# Independently inspect exported access meshes (not the converter's report alone).
# Source asphalt, pit, runoff/kerb surfaces retain absolute priority.
access=[];protected=[];ground=[]
for m in doc['meshes']:
    for p in m['primitives']:
        mat=doc['materials'][p['material']]['name']
        target=None
        if m['name'].startswith('Architecture_Access_'):
            assert mat=='BahrainArch_ServiceAsphalt' and 'COLOR_0' in p['attributes']
            target=access
        elif m['name'].startswith(('Road_','Pit_')) or (m['name'].startswith('Circuit_') and any(t in mat.lower() for t in ('asphalt','runoff','curb','concrete','concdal'))):target=protected
        elif m['name'].startswith('Circuit_') and 'desertsand' in mat.lower():target=ground
        if target is None:continue
        ac=doc['accessors'][p['attributes']['POSITION']];bv=doc['bufferViews'][ac['bufferView']]
        xyz=np.frombuffer(blob,dtype='<f4',count=ac['count']*3,offset=offset+bv.get('byteOffset',0)+ac.get('byteOffset',0)).reshape(-1,3).copy();xyz[:,0]*=-1
        target.append(xyz.reshape(-1,3,3))
assert access and protected and ground
access,protected,ground=map(np.concatenate,(access,protected,ground))
# All exported access triangles must be outside original pavement AABBs in XZ.
pmin=protected[:,:,[0,2]].min(1);pmax=protected[:,:,[0,2]].max(1)
amin=access[:,:,[0,2]].min(1);amax=access[:,:,[0,2]].max(1)
for lo,hi in zip(amin,amax):
    assert not np.any(np.all(hi>=pmin,axis=1)&np.all(lo<=pmax,axis=1)), 'Access mesh overlaps authored pavement'
points=access.reshape(-1,3)
min_clear=min(float(np.sqrt(np.min(np.sum((q[:,None,[0,2]]-xy[None,:,:])**2,axis=2)))) for q in np.array_split(points,max(1,len(points)//100)))
assert min_clear>=20, ('Access mesh racing clearance',min_clear)
# Test actual ground projection at every access mesh vertex using barycentric height.
ga=ground[:,0,:][:,[0,2]];gb=ground[:,1,:][:,[0,2]]-ga;gc=ground[:,2,:][:,[0,2]]-ga
gd=gb[:,0]*gc[:,1]-gb[:,1]*gc[:,0];valid=np.abs(gd)>1e-8;gd=np.where(valid,gd,1)
worst=0.
for pos in np.unique(points,axis=0):
    r=pos[[0,2]]-ga;u=(r[:,0]*gc[:,1]-r[:,1]*gc[:,0])/gd;w=(gb[:,0]*r[:,1]-gb[:,1]*r[:,0])/gd
    hit=valid&(u>=-.001)&(w>=-.001)&(u+w<=1.001)
    assert np.any(hit), ('Access vertex not grounded',pos)
    elevations=ground[:,0,1]+u*(ground[:,1,1]-ground[:,0,1])+w*(ground[:,2,1]-ground[:,0,1])
    dy=float(np.min(np.abs(elevations[hit]-pos[1])));worst=max(worst,dy)
    assert dy<.2, ('Access vertex too far from source terrain',pos,dy)
report=json.loads((base/'geometry_report.json').read_text())
assert len(access)==report['mapped_access_triangles']<=2040
assert report['mapped_access_networks']>=1 and report['mapped_access_segments']>=12
print('PASS mapped access GLB:',len(access),'triangles, minimum race clearance',round(min_clear,3),'m, worst ground projection',round(worst,3),'m, zero overlap with source pavement')

# Verify the exported kerb contact atlas and newly grounded venue details.
assert venue['surfaceLaneStep']==.5 and venue['surfaceLaneCount']==63
for side in ('Left','Right'):
    k=np.asarray(venue['kerb'+side])
    assert len(k)==steps and np.count_nonzero(k)>500 and np.all((k>=0)&(k<=9))
assert report['mapped_parking_rows']>=1 and report['mapped_parking_bays']>=50
def mesh_vertices(prefix):
    result=[]
    for m in doc['meshes']:
        if not m['name'].startswith(prefix):continue
        for p in m['primitives']:
            ac=doc['accessors'][p['attributes']['POSITION']];bv=doc['bufferViews'][ac['bufferView']]
            xyz=np.frombuffer(blob,dtype='<f4',count=ac['count']*3,offset=offset+bv.get('byteOffset',0)+ac.get('byteOffset',0)).reshape(-1,3).copy()
            xyz[:,0]*=-1
            result.append(xyz)
    assert result, prefix
    return np.concatenate(result)
for name in ('Architecture_ParkingApron','Architecture_ParkingPaint'):
    vertices=mesh_vertices(name)
    for lo,hi in zip(vertices.reshape(-1,3,3)[:,:,[0,2]].min(1),vertices.reshape(-1,3,3)[:,:,[0,2]].max(1)):
        assert not np.any(np.all(hi>=pmin,axis=1)&np.all(lo<=pmax,axis=1)), ('Parking overlaps authored pavement',name)
fence=mesh_vertices('Architecture_PitWall_Fence')
wall=mesh_vertices('Architecture_PitWall_Concrete')
assert np.ptp(fence[:,1])>2 and np.ptp(wall[:,1])>1
assert report['pit_fence_total_height_m']==3.35
print('PASS kerb contact atlas, pit catch-fence and mapped parking meshes:',report['mapped_parking_bays'],'bays')

# New garage equipment and stationary parked event vehicles are actual exported meshes.
if "detailed_garage_bays" in report:
    assert report["detailed_garage_bays"]==39
    cabinets=mesh_vertices("Architecture_PitComplex_BahrainArch_ServiceDoor")
    assert len(cabinets)==39*36, ("garage equipment count",len(cabinets))
    parked=mesh_vertices("Architecture_ParkingVehicles")
    assert 15<=report["mapped_parked_vehicles"]<=report["mapped_parking_bays"]
    # No new car intersects mapped race pavement or the racing corridor.
    for lo,hi in zip(parked.reshape(-1,3,3)[:,:,[0,2]].min(1),parked.reshape(-1,3,3)[:,:,[0,2]].max(1)):
        assert not np.any(np.all(hi>=pmin,axis=1)&np.all(lo<=pmax,axis=1)), "Parked vehicle on source pavement"
    min_vehicle_clear=min(float(np.sqrt(np.min(np.sum((q[:,None,[0,2]]-xy[None,:,:])**2,axis=2)))) for q in np.array_split(parked,max(1,len(parked)//100)))
    assert min_vehicle_clear>=45
    print("PASS 39 recessed equipment bays and",report["mapped_parked_vehicles"],"stationary car meshes; race clearance",round(min_vehicle_clear,2),"m")
