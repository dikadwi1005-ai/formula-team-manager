"""Independent projection check on the actual exported GLB and authored route."""
import json, struct
from pathlib import Path
import numpy as np

base=Path("authored")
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
    l=side*(venue["width"]*.5+4.3)*max(0,min(1,d/75,(span-d)/75))
    if not check(p+n*l,allp):miss2.append((float((entry+d)%length),l))
print("Pit misses:",len(miss2),miss2[:30])
print("Actual GLB road triangles:",len(road),"pit-side triangles:",len(pit))
assert not miss and not miss2, "Exported pavement alignment failed"
print("PASS GLB route/pit projection")
