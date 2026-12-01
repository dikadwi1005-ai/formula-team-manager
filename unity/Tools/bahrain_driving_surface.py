"""Fast, deterministic world-space surface sampling and grid paint from the authored mesh.
The route and marks share exactly one station/lateral coordinate system after Unity handedness conversion.
"""
import base64
import math
import collections
import numpy as np

class Pavement:
    def __init__(self, triangles):
        self.tri=np.asarray(triangles,float)
        self.a=self.tri[:,0]; self.b=self.tri[:,1]-self.a; self.c=self.tri[:,2]-self.a
        self.det=self.b[:,0]*self.c[:,2]-self.b[:,2]*self.c[:,0]
        self.bins=collections.defaultdict(list)
        for i,t in enumerate(self.tri):
            if abs(self.det[i])<1e-8:continue
            lo=np.floor(t[:,[0,2]].min(0)/12).astype(int);hi=np.floor(t[:,[0,2]].max(0)/12).astype(int)
            for x in range(lo[0],hi[0]+1):
                for z in range(lo[1],hi[1]+1):self.bins[x,z].append(i)
        self.bins={key:np.asarray(val,int) for key,val in self.bins.items()}
    def height(self,p):
        ids=self.bins.get((math.floor(p[0]/12),math.floor(p[2]/12)))
        if ids is None:return None
        r=p-self.a[ids]; b=self.b[ids]; c=self.c[ids]; det=self.det[ids]
        u=(r[:,0]*c[:,2]-r[:,2]*c[:,0])/det
        v=(b[:,0]*r[:,2]-b[:,2]*r[:,0])/det
        mask=(u>=-.001)&(v>=-.001)&(u+v<=1.001)
        if not mask.any():return None
        yy=(self.a[ids,1]+u*b[:,1]+v*c[:,1])[mask]
        # Choose the physically adjacent layer rather than an unrelated overlapping surface.
        y=yy[np.argmin(np.abs(yy-p[1]))]
        return float(y) if abs(y-p[1])<1.5 else None

def lane_point(route,d,lane):
    points=np.asarray(route["path"],float).reshape(-1,3)[:,[0,2,1]].copy();points[:,2]*=-1
    return sample(points,np.asarray(route["banks"]),route["length"],d,lane)

def sample(points,banks,length,d,lane):
    f=d%length/length*len(points);i=int(f);u=f-i
    a,b,c,e=(points[(i+k)%len(points)] for k in (-1,0,1,2))
    pos=b+.5*u*(c-a+u*(2*a-5*b+4*c-e+u*(3*b-3*c+e-a)))
    t=.5*(c-a+u*(2*(2*a-5*b+4*c-e)+3*u*(3*b-3*c+e-a)))
    t/=max(1e-8,np.linalg.norm(t[[0,2]]))
    angle=(banks[i]+u*(banks[(i+1)%len(points)]-banks[i]))*np.pi/180
    return pos+lane*np.array([t[2],np.tan(angle),-t[0]])

def smoothstep(x):x=max(0,min(1,x));return x*x*(3-2*x)

def pit_lane(route,d):
    entry,exit=route["pit"][1:];span=(exit-entry)%route["length"];s=(d-entry)%route["length"]
    if s>span:return 0.
    # Both tapers follow the paved branch rather than an abrupt fixed 75m diagonal.
    return 11.7*min(smoothstep(s/125),smoothstep((span-s)/145))

def bake(route, groups, glb):
    tris=[]; kerb_tris=[]
    for (_,tex,_,road,_),(pos,_,_,_) in groups.items():
        if road or (tex and "curb" in tex.lower()):
            t=np.asarray(pos,float).reshape(-1,3,3);t[:,:,0]*=-1
            if road:tris.extend(t)
            else:kerb_tris.extend(t)
    surface=Pavement(tris)
    if not kerb_tris:raise ValueError("No source kerb geometry")
    kerbs=Pavement(kerb_tris)
    points=np.asarray(route["path"],float).reshape(-1,3)[:,[0,2,1]].copy();points[:,2]*=-1
    banks=np.asarray(route["banks"]);length=route["length"];n=len(points)
    lanes=np.arange(-9.,22.01,.5);values=np.full((n,len(lanes)),32767,dtype="<i2")
    kerb_left=np.zeros(n);kerb_right=np.zeros(n)
    record=0
    for i in range(n):
        d=i*length/n
        p=sample(points,banks,length,d,0);side=sample(points,banks,length,d,1)-p
        for j,l in enumerate(lanes):
            probe=p+side*l
            yy=surface.height(probe)
            kk=kerbs.height(probe) if 6.5<=abs(l)<=8.5 else None
            if kk is not None:
                # Raised kerb is a separate contact surface, not a painted asphalt texture.
                if yy is None or abs(kk-yy)<.30:yy=kk if yy is None else max(yy,kk)
                if abs(l)>=7:
                    if l<0:kerb_left[i]=max(kerb_left[i],abs(l))
                    else:kerb_right[i]=max(kerb_right[i],abs(l))
            if yy is not None:values[i,j]=round(yy*1000);record+=1
    route["surfaceMinLane"]=float(lanes[0]);route["surfaceLaneStep"]=.5;route["surfaceLaneCount"]=len(lanes)
    route["surfaceHeights"]=base64.b64encode(values.tobytes()).decode("ascii")
    route["kerbLeft"]=kerb_left.tolist();route["kerbRight"]=kerb_right.tolist()
    assert np.count_nonzero(kerb_left)>100 and np.count_nonzero(kerb_right)>100
    # Reference-derived grid spacing; source texture had decorative 25m repeat and is no longer used for boxes.
    route["grid"]=[-8.,8.,3.2,-1.]
    route["pitDrive"]=[11.7,125.,145.,18.2,48.]
    # Make 24 explicit grid boxes drawn on actual surface at the same coordinates used by the car.
    # Each U marker has a front bar just ahead of the 5m model and short side strokes.
    verts=[]
    def quad(d0,d1,l0,l1):
        corners=[sample(points,banks,length,d,l) for d,l in [(d0,l0),(d1,l0),(d1,l1),(d0,l1)]]
        for p in corners:
            y=surface.height(p)
            assert y is not None,("grid not on pavement",d0,d1,l0,l1)
            p[1]=y+.018;p[0]*=-1
        verts.extend([corners[i] for i in (0,1,2,0,2,3)])
    for i in range(24):
        d=route["grid"][0]-i*route["grid"][1];l=route["grid"][2]*(-1 if i%2==0 else 1)
        front=d+2.85
        quad(front-.09,front+.09,l-1.2,l+1.2)
        quad(front-.75,front+.09,l-1.2,l-1.02)
        quad(front-.75,front+.09,l+1.02,l+1.2)
    def emit(name,verts,color,rough=.75):
        normals=[]
        for i in range(0,len(verts),3):
            triangle=np.asarray(verts[i:i+3]);normal=np.cross(triangle[1]-triangle[0],triangle[2]-triangle[0]);mag=np.linalg.norm(normal)
            normal=normal/mag if mag>1e-8 else np.array([0.,1.,0.])
            normals.extend([normal]*3)
        uv=np.zeros((len(verts),2))
        mat=len(glb.doc["materials"]);glb.doc["materials"].append(dict(name=name,pbrMetallicRoughness=dict(baseColorFactor=[*color,1],metallicFactor=0,roughnessFactor=rough),doubleSided=True))
        prim=dict(attributes=dict(POSITION=glb.accessor(verts,"VEC3"),NORMAL=glb.accessor(normals,"VEC3"),TEXCOORD_0=glb.accessor(uv,"VEC2")),material=mat,mode=4)
        glb.doc["meshes"].append(dict(name=name,primitives=[prim]));glb.doc["nodes"].append(dict(name=name,mesh=len(glb.doc["meshes"])-1));glb.doc["scenes"][0]["nodes"].append(len(glb.doc["nodes"])-1)
    # All grid paint faces are consistently upward in right-handed glTF.
    for i in range(0,len(verts),3):
        if np.cross(verts[i+1]-verts[i],verts[i+2]-verts[i])[1]<0:verts[i+1],verts[i+2]=verts[i+2],verts[i+1]
    emit("GridPaint_24",verts,[.91,.91,.86]);grid_triangles=len(verts)//3
    verts=[]
    a,b=route["pitBoxes"]
    for i in range(12):
        d=route["pit"][1]+a+(b-a)*i/11;l=route["pitDrive"][3]
        quad(d+2.9,d+3.08,l-1.3,l+1.3)
        quad(d-3.0,d+3.08,l-1.3,l-1.16)
        quad(d-3.0,d+3.08,l+1.16,l+1.3)
        # Width verified at actual source station and wheel envelopes.
        for q in (-1.1,0,1.1):
            assert surface.height(sample(points,banks,length,d,l+q)) is not None
    for i in range(0,len(verts),3):
        if np.cross(verts[i+1]-verts[i],verts[i+2]-verts[i])[1]<0:verts[i+1],verts[i+2]=verts[i+2],verts[i+1]
    emit("PitBoxPaint_12",verts,[.94,.94,.89]);pit_triangles=len(verts)//3
    # FIA-style separation at the end of the existing pit wall: continuous
    # white boundary followed by the broken merge marking. Paint is projected
    # onto the original pavement, not an elevated secondary road.
    verts=[]
    for d in np.arange(216.,278.,1.):
        quad(d,min(d+1,278.),7.15,7.33)
    for start in np.arange(278.,338.,6.):
        for d in np.arange(start,start+3.,1.):
            quad(d,d+1,7.15,7.33)
    for i in range(0,len(verts),3):
        if np.cross(verts[i+1]-verts[i],verts[i+2]-verts[i])[1]<0:verts[i+1],verts[i+2]=verts[i+2],verts[i+1]
    emit("PitExitPaint_WhiteBoundary",verts,[.94,.94,.91]);exit_triangles=len(verts)//3
    # Source concrete divider already rises 0.47–0.48m. Extend it, rather than replacing
    # or placing a second wall in the race or fast lane. Retain taper entry/exit.
    verts=[]
    def xyz(d,l,h):
        p=sample(points,banks,length,d,l)
        base=surface.height(sample(points,banks,length,d,6.8))
        if base is None:base=p[1]
        p[1]=base+h;p[0]*=-1;return p
    def wall_quad(a,b,c,d):verts.extend([a,b,c,a,c,d])
    for d in np.arange(5032,length+196,4.):
        e=d+4;lo,hi=7.07,7.41
        a,b,c,f=xyz(d,lo,.46),xyz(e,lo,.46),xyz(e,lo,1.15),xyz(d,lo,1.15)
        q,r,t,u=xyz(d,hi,.46),xyz(e,hi,.46),xyz(e,hi,1.15),xyz(d,hi,1.15)
        wall_quad(a,b,c,f);wall_quad(q,u,t,r);wall_quad(f,c,t,u)
    emit("Architecture_PitWall_Concrete",verts,[.56,.55,.53]);wall_triangles=len(verts)//3
    verts=[]
    # Catch-fence posts and rails above the concrete, distinct from the asphalt and not
    # blocking any simulated driving envelope.
    for d in np.arange(5032,length+196,8.):
        for l in (7.15,7.31):
            wall_quad(xyz(d-.045,l,1.15),xyz(d+.045,l,1.15),xyz(d+.045,l,3.35),xyz(d-.045,l,3.35))
        for h in (1.18,2.2,3.35):
            wall_quad(xyz(d,7.24,h),xyz(d+8,7.24,h),xyz(d+8,7.24,h+.04),xyz(d,7.24,h+.04))
    # Thin physical crossed mesh panels between posts, not isolated floating rails.
    for d in np.arange(5032,length+196,1.15):
        e=d+1.15;l=7.24
        for a,b in ((d,e),(e,d)):
            wall_quad(xyz(a-.025,l,1.15),xyz(a+.025,l,1.15),xyz(b+.025,l,3.35),xyz(b-.025,l,3.35))
    emit("Architecture_PitWall_Fence",verts,[.32,.34,.36],.55);wall_triangles+=len(verts)//3
    # Center & tyre contact envelope check including tapers and the garage side.
    miss=[]
    for d in np.arange(0,length,2.):
        for l in (-6.,0.,6.):
            p=sample(points,banks,length,d,l)
            if surface.height(p) is None:miss.append((float(d),l))
    assert len(miss)<10,("road height grid misses",miss[:20])
    miss_pit=[]
    span=(route["pit"][2]-route["pit"][1])%length
    for s in np.arange(0,span,2.):
        d=route["pit"][1]+s; l=pit_lane(route,d)
        for lane in (l-1.1,l,l+1.1):
            if surface.height(sample(points,banks,length,d,lane)) is None:miss_pit.append((float(d%length),lane))
    assert not miss_pit,("pit branch surface misses",miss_pit[:20])
    print("PASS authored height samples",record,"valid cells; 24 world-space grid boxes; pit tyre envelope clear")
    return {"drive_height_cells":record,"kerb_left_stations":int(np.count_nonzero(kerb_left)),"kerb_right_stations":int(np.count_nonzero(kerb_right)),"pit_fence_total_height_m":3.35,"drive_grid_boxes":24,"drive_grid_spacing_m":8,"drive_pit_envelope_misses":0,"drive_grid_triangles":grid_triangles,"drive_pit_box_triangles":pit_triangles,"drive_pit_wall_triangles":wall_triangles,"drive_pit_exit_paint_triangles":exit_triangles,"pit_exit_solid_m":62,"pit_exit_merge_m":60}

