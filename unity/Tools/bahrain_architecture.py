"""Reference-based, independently authored architectural enrichment of Dilmun.
Road, kerbs, pit asphalt, source crowds and poles are not regenerated.
Coordinates remain in the original source frame until the corrected glTF transform.
"""
import collections
import copy
import io
import json
import math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from bahrain_orientation import Relief, gltf_xyz, gltf_to_source
from bahrain_access_roads import build_access_roads, SurfaceIndex
from bahrain_parking import build_parking

CONFIG=json.loads((Path(__file__).resolve().parents[2]/"assets/data/bahrain-architecture.json").read_text())
PALETTE={
    "Limestone":([.63,.57,.46],0,.86,None),
    "RoofFabric":([.84,.85,.81],0,.72,None),
    "WhiteSteel":([.67,.71,.73],.15,.55,None),
    "BlackFrame":([.055,.065,.078],.05,.55,None),
    "BlueGlass":([.075,.13,.21],.12,.28,[.025,.048,.09]),
    "WarmGlass":([.26,.19,.10],0,.35,[.25,.14,.055]),
    "GarageInterior":([.13,.15,.17],0,.81,[.075,.078,.083]),
    "GarageLamp":([.95,.92,.75],0,.48,[.95,.84,.56]),
    "Floodlight":([.95,.98,1],0,.3,[.98,.98,1]),
    "TowerBand":([.79,.74,.64],0,.56,[.19,.12,.065]),
    "TowerGlazing":([.025,.05,.085],.07,.3,[.018,.044,.10]),
    "PalmTrunk":([.29,.19,.105],0,.95,None),
    "PalmLeaf":([.05,.16,.06],0,.91,None),
    "PalmLeafDark":([.026,.09,.04],0,.93,None),
    "Apron":([.29,.29,.27],0,.94,None),
    "ParkingPaint":([.68,.66,.61],0,.88,None),
    "ServiceWall":([.58,.53,.45],0,.87,None),
    "ServiceRoof":([.39,.40,.38],0,.84,None),
    "MarshalOrange":([.89,.24,.028],0,.77,None),
    "ServiceDoor":([.10,.14,.16],.1,.55,None),
}

def material(glb,name):
    cache=getattr(glb,"architecture_materials",{})
    glb.architecture_materials=cache
    if name in cache:return cache[name]
    color,metal,rough,em=PALETTE[name]
    m=dict(name="BahrainArch_"+name,pbrMetallicRoughness=dict(baseColorFactor=color+[1],metallicFactor=metal,roughnessFactor=rough),doubleSided=True)
    if em:m["emissiveFactor"]=em
    cache[name]=len(glb.doc["materials"]);glb.doc["materials"].append(m)
    return cache[name]

def venue_texture(image,name):
    """Repaint only authored sign/paint layers; retain atlas regions and source UV.
    Plain original typography for geographic identity, not copied logos.
    """
    im=image.copy();w,h=im.size
    font_path=Path(__file__).resolve().parents[2]/"assets/fonts/condensed.ttf"
    dr=ImageDraw.Draw(im)
    def centered(text,box,color,max_size):
        x0,y0,x1,y1=box;size=max_size
        while size>10:
            f=ImageFont.truetype(str(font_path),size)
            l,t,r,b=dr.textbbox((0,0),text,font=f)
            if r-l<=x1-x0-4 and b-t<=y1-y0-2:break
            size-=1
        dr.text(((x0+x1-r+l)/2-l,(y0+y1-b+t)/2-t),text,font=f,fill=color)
    if name=="asphalt2-pits.png":
        # The source repeated box texture does not match the managed team's actual stop stations.
        # Keep outer edge markings, replace only the interior painted boxes with source asphalt.
        y0,y1=int(h*.06),int(h*.37)
        patch=im.crop((0,int(h*.48),w,int(h*.48)+(y1-y0)))
        im.paste(patch,(0,y0))
        return im,True
    if name=="tr-curb-r.png":
        # Preserve the source longitudinal paint pattern and authored UV, add surface ribs and aggregate.
        im=im.resize((512,512),Image.Resampling.LANCZOS)
        a=np.array(im,dtype=np.float32);yy,xx=np.indices((512,512))
        noise=np.random.default_rng(26).normal(0,2.2,(512,512))
        ribs=2.2*np.sin(2*np.pi*yy/32)+1.8*np.sin(2*np.pi*xx/64)
        a[:,:,:3]=np.clip(a[:,:,:3]+(noise+ribs)[:,:,None],0,255)
        return Image.fromarray(a.astype(np.uint8),"RGBA"),True
    if name=="asphalt2-lines-grid.png":
        # Remove the two repeated decorative grid marks while retaining actual road edge lines and asphalt.
        for x0,y0,x1,y1 in ((.39,.56,.455,.84),(.83,.13,.885,.40)):
            box=(int(x0*w),int(y0*h),int(x1*w),int(y1*h));dx=int(.22*w)
            tile=im.crop((box[0]-dx,box[1],box[2]-dx,box[3]))
            mask=Image.new("L",tile.size,255);border=ImageDraw.Draw(mask);border.rectangle((0,0,tile.width-1,tile.height-1),outline=0,width=3)
            im.paste(tile,box,mask.filter(ImageFilter.GaussianBlur(1.2)))
        return im,True
    if name in {"BannerTex10.png","BannerTex12.png","BannerTex1.png"}:
        # upper half is signage; the lower atlas contains frame and gantry components.
        band=int(h*.47)
        palette={"BannerTex10.png":((15,43,70,255),"BAHRAIN INTERNATIONAL CIRCUIT"),
                 "BannerTex12.png":((42,47,52,255),"BAHRAIN GRAND PRIX"),
                 "BannerTex1.png":((21,54,73,255),"BAHRAIN")}
        bg,label=palette[name];dr.rectangle((0,0,w,band),fill=bg)
        dr.rectangle((0,band-int(h*.018),w,band),fill=(212,183,123,255))
        centered(label,(int(w*.035),int(h*.035),int(w*.965),int(h*.265)),(246,247,245,255),int(h*.17))
        return im,True
    if name=="pylon3.png":
        # preserve the source metallic frame and atlas; only the interior name plate changes.
        x0,y0,x1,y1=int(w*.194),int(h*.790),int(w*.793),int(h*.963)
        dr.rectangle((x0,y0,x1,y1),fill=(19,40,57,255))
        centered("BAHRAIN INTERNATIONAL CIRCUIT",(x0+2,y0+1,x1-2,y1-1),(252,247,230,255),int(h*.13))
        return im,True
    if name=="DilmunRunoff.png":
        # remove the fictional painted text with a patch from the same source texture.
        x0,y0,x1,y1=int(w*.13),int(h*.59),int(w*.87),int(h*.82)
        patch=im.crop((x0,int(h*.20),x1,int(h*.20)+(y1-y0)))
        im.paste(patch,(x0,y0));dr=ImageDraw.Draw(im)
        centered("BAHRAIN",(x0,y0,x1,y1),(222,221,203,255),int(h*.16))
        return im,True
    if name in {"DilmunRunoff2.png","DilmunRunoff3.png"}:
        # Retain individual authored painted zones and surface grain; harmonize to
        # the blue/sand runoff palette visible in the real circuit reference.
        a=np.array(im,dtype=np.float32);rgb=a[:,:,:3]
        mask=rgb.max(2)-rgb.min(2)>18
        luminance=rgb.mean(2);base=np.where((rgb[:,:,2]>rgb[:,:,0])[:,:,None],np.array([21,72,116]),np.array([173,143,85]))
        delta=(luminance-np.median(luminance))*.43
        out=np.clip(base+delta[:,:,None],0,255)
        rgb[mask]=out[mask];a[:,:,:3]=rgb
        return Image.fromarray(a.astype(np.uint8),"RGBA"),True
    return image,False

def garage_number_atlas(glb,count):
    cols,rows=8,5;cell=64
    im=Image.new("RGB",(cols*cell,rows*cell),(20,25,29));dr=ImageDraw.Draw(im)
    font=ImageFont.truetype(str(Path(__file__).resolve().parents[2]/"assets/fonts/condensed.ttf"),39)
    for i in range(count):
        x,y=(i%cols)*cell,(i//cols)*cell
        dr.rectangle((x+2,y+2,x+cell-3,y+cell-3),outline=(191,185,170),width=2)
        label=f"{i+1:02d}";l,t,r,b=dr.textbbox((0,0),label,font=font)
        dr.text((x+(cell-r+l)/2-l,y+(cell-b+t)/2-t),label,font=font,fill=(248,240,215))
    out=io.BytesIO();im.save(out,format="PNG",optimize=True)
    glb.doc["images"].append(dict(bufferView=glb.view(out.getvalue()),mimeType="image/png",name="BahrainArch_GarageNumbers"))
    glb.doc["textures"].append(dict(source=len(glb.doc["images"])-1,sampler=0));glb.texture_pixels+=im.width*im.height
    idx=len(glb.doc["materials"])
    glb.doc["materials"].append(dict(name="BahrainArch_GarageNumbers",pbrMetallicRoughness=dict(baseColorTexture=dict(index=len(glb.doc["textures"])-1),metallicFactor=0,roughnessFactor=.9),doubleSided=True))
    return idx
def geographic_fit(geo,world):
    # Identical least squares alignment to geo_comparison (no reflected solution).
    n=360
    def resample(x):
        a=np.vstack([x,x[0]])
        ar=np.r_[0,np.cumsum(np.linalg.norm(np.diff(a,axis=0),axis=1))]
        return np.column_stack([np.interp(np.arange(n)*ar[-1]/n,ar,a[:,i]) for i in range(2)])
    p=resample(np.array(geo["path"]).reshape(-1,3)[:,[0,1]]*[1,-1])
    q=resample(world[:,[0,2]])
    pm,qm=p.mean(0),q.mean(0);p-=pm;q-=qm
    best=None
    for shift in range(n):
        b=np.roll(q,shift,axis=0);u,s,v=np.linalg.svd(b.T@p);rot=u@v
        if np.linalg.det(rot)<0:continue
        scale=s.sum()/(b*b).sum()
        err=float(np.sqrt(np.mean(np.sum((b@rot*scale-p)**2,axis=1))))
        if best is None or err<best[0]:best=(err,rot,scale)
    err,rot,scale=best
    assert err<15
    def transform(x):return (x-pm)@rot.T/scale+qm
    def to_geo(x):return (x-qm)@rot*scale+pm
    return transform,err,to_geo

def triangulate_polygon(poly):
    """Ear clipping for real concave footprints, independent of mesh generation."""
    p=np.asarray(poly)
    ids=list(range(len(p)))
    if len(ids)<3:return []
    signed=np.sum(p[:,0]*np.roll(p[:,1],-1)-p[:,1]*np.roll(p[:,0],-1))
    if signed<0:ids.reverse()
    def cross(a,b,c):
        u=p[b]-p[a];v=p[c]-p[a]
        return u[0]*v[1]-u[1]*v[0]
    result=[]
    while len(ids)>3:
        found=False
        for i,b in enumerate(ids):
            a=ids[i-1];c=ids[(i+1)%len(ids)]
            if cross(a,b,c)<1e-7:continue
            if any(cross(a,b,j)>=-1e-7 and cross(b,c,j)>=-1e-7 and cross(c,a,j)>=-1e-7 for j in ids if j not in (a,b,c)):continue
            result.append((a,b,c));ids.pop(i);found=True;break
        if not found:return []
    result.append(tuple(ids))
    return result

class Scene:
    def __init__(self,glb,poles,road,relief):
        self.glb=glb;self.poles=np.asarray(poles);self.road=road[:,[0,2]];self.relief=relief
        self.groups=collections.defaultdict(lambda:[[],[],[],[]]);self.triangles=0
    def ground_shade(self,pts):
        p=np.asarray(pts)
        dist=np.min(np.sum((p[:,None,[0,2]]-self.poles[None,:,:])**2,axis=2),axis=1)
        k=CONFIG["lighting"];v=k["terrainFloor"]+(k["terrainPeak"]-k["terrainFloor"])*np.exp(-dist/(k["beamRangeM"]**2))
        return np.repeat(v[:,None],3,axis=1)
    def tri(self,zone,mat,a,b,c,uv=None,shade=False):
        p=gltf_xyz(self.relief.deform([a,b,c]))
        n=np.cross(p[1]-p[0],p[2]-p[0]);l=np.linalg.norm(n)
        if l<1e-6:return
        n/=l
        g=self.groups[(zone,mat,shade)];g[0].extend(p.tolist());g[1].extend([n.tolist()]*3)
        if uv is not None:g[2].extend(uv)
        else:g[2].extend([[0,0],[1,1],[1,0]])
        if shade:
            light=self.ground_shade(np.array([a,b,c]))
            if zone.startswith("Access_"):light=.14+.86*light
            g[3].extend(light.tolist())
        self.triangles+=1
    def quad(self,z,m,a,b,c,d,uv=None,shade=False):
        self.tri(z,m,a,b,c,uv[:3] if uv else None,shade)
        self.tri(z,m,a,c,d,[uv[0],uv[2],uv[3]] if uv else None,shade)
    def box(self,z,m,x0,x1,y0,y1,z0,z1):
        a=(x0,y0,z0);b=(x1,y0,z0);c=(x1,y0,z1);d=(x0,y0,z1)
        A=(x0,y1,z0);B=(x1,y1,z0);C=(x1,y1,z1);D=(x0,y1,z1)
        for q in [(a,d,c,b),(A,B,C,D),(a,b,B,A),(b,c,C,B),(c,d,D,C),(d,a,A,D)]:
            # outward orientation is corrected by independent face normals below
            self.quad(z,m,*q[::-1])
    def ring(self,z,m,cx,cz,y0,y1,r0,r1,segments=48,caps=False):
        for i in range(segments):
            a=i*math.tau/segments;b=(i+1)*math.tau/segments
            lo=lambda t:(cx+r0*math.cos(t),y0,cz+r0*math.sin(t))
            hi=lambda t:(cx+r1*math.cos(t),y1,cz+r1*math.sin(t))
            self.quad(z,m,lo(a),hi(a),hi(b),lo(b))
            if caps:
                self.tri(z,m,(cx,y1,cz),hi(b),hi(a))
                self.tri(z,m,(cx,y0,cz),lo(a),lo(b))
    def beam(self,z,m,a,b,width=.16):
        a,b=np.asarray(a),np.asarray(b);t=b-a;t/=max(np.linalg.norm(t),.0001)
        side=np.cross(t,[0,1,0])
        if np.linalg.norm(side)<.01:side=np.cross(t,[1,0,0])
        side=side/np.linalg.norm(side)*width/2;up=np.cross(t,side)
        u=[a-side-up,a+side-up,a+side+up,a-side+up]
        v=[b-side-up,b+side-up,b+side+up,b-side+up]
        for i in range(4):self.quad(z,m,u[i],u[(i+1)%4],v[(i+1)%4],v[i])
    def membrane(self,z,x0,x1,z0,z1,y,peak):
        # Elevation from a smooth, tensioned double-curvature saddle; consistent seams.
        nx,nz=10,5
        def v(i,j):
            u=i/nx;t=j/nz
            h=peak*math.sin(math.pi*u)**1.2*(.65+.35*math.cos(math.pi*t))+.6*math.sin(math.pi*t)
            return (x0+(x1-x0)*u,y+h,z0+(z1-z0)*t)
        for i in range(nx):
            for j in range(nz):self.quad(z,"RoofFabric",v(i,j),v(i,j+1),v(i+1,j+1),v(i+1,j))
        mast=((x0+x1)/2,y+peak+2,z0+(z1-z0)*.18)
        self.beam(z,"WhiteSteel",((x0+x1)/2,y-1,mast[2]),mast,.24)
        for p in [v(0,0),v(nx,0),v(0,nz),v(nx,nz)]:self.beam(z,"WhiteSteel",mast,p,.08)
    def palm(self,zone,x,y,z,seed):
        height=5.1+(seed%5)*.39;tip=(x+.19,y+height,z+.12)
        self.ring(zone,"PalmTrunk",x,z,y,y+height,.25,.14,8)
        for k in range(10):
            a=(k+seed*.19)*math.tau/10;u=np.array([math.cos(a),0,math.sin(a)]);v=np.array([-u[2],0,u[0]])
            root=np.array(tip);mid=root+u*1.25+np.array([0,.75,0]);end=root+u*(2.2+(k%3)*.23)+np.array([0,-.56,0])
            ridge=mid+np.array([0,.16,0]);side=v*.37
            m="PalmLeaf" if k%2 else "PalmLeafDark"
            self.tri(zone,m,root,mid-side,ridge);self.tri(zone,m,root,ridge,mid+side)
            self.tri(zone,m,mid-side,end,ridge);self.tri(zone,m,ridge,end,mid+side)
    def min_clearance(self,poly):
        # sample all edges plus polygon center; excludes geometry in the road/pit corridor.
        points=[]
        for a,b in zip(poly,np.roll(poly,-1,axis=0)):
            points.extend(a+(b-a)*u for u in np.linspace(0,1,max(2,int(np.linalg.norm(b-a)/3)+1)))
        points.append(np.asarray(poly).mean(0))
        return float(np.sqrt(np.min(np.sum((np.array(points)[:,None,:]-self.road[None,:,:])**2,axis=2))))
    def emit(self):
        for (zone,mat,shade),(p,n,uv,col) in sorted(self.groups.items(),key=lambda kv:(kv[0][0],str(kv[0][1]),kv[0][2])):
            if not p:continue
            index=mat if isinstance(mat,int) else material(self.glb,mat)
            attrs={"POSITION":self.glb.accessor(p,"VEC3"),"NORMAL":self.glb.accessor(n,"VEC3"),"TEXCOORD_0":self.glb.accessor(uv,"VEC2")}
            if shade:attrs["COLOR_0"]=self.glb.accessor(col,"VEC3")
            name=f"Architecture_{zone}_{self.glb.doc['materials'][index]['name']}"
            prim=dict(attributes=attrs,material=index,mode=4)
            self.glb.doc["nodes"].append(dict(name=name,mesh=len(self.glb.doc["meshes"])))
            self.glb.doc["scenes"][0]["nodes"].append(len(self.glb.doc["nodes"])-1)
            self.glb.doc["meshes"].append(dict(name=name,primitives=[prim]))
        return len(self.groups)

class Architecture:
    def __init__(self,geo,world,objects,origin,map_data):
        self.geo=geo;self.world=world;self.origin=origin;self.source_objects=objects;self.map_data=map_data
        self.transform,self.fit,to_geo=geographic_fit(geo,world)
        self.relief=Relief(geo,to_geo)
        self.pit_objects=[o for o in objects if o["tex"]=="concdal.png" and o["name"] in ("P1ts1299","P2ts1299","P32ts1372")]
        assert len(self.pit_objects)==3
        self.removed={o["name"] for o in self.pit_objects}
        self.poles={}
        self.roofs=set()
        self.terrain=[o for o in objects if o["tex"]=="Desertsand.png"]
        self.existing_palms=np.array([(o["v"]-origin).mean(0)[[0,2]] for o in objects if o["tex"]=="PalmTree.png"])
        for o in objects:
            v=o["v"]-origin;lo=v.min(0);hi=v.max(0);d=hi-lo
            if o["tex"]=="Brushedmetal.png" and d[1]>CONFIG["lighting"]["poleMinHeightM"] and max(d[0],d[2])<8 and lo[1]<4:
                self.poles[o["name"]]=((lo+hi)/2)[[0,2]]
            if o["tex"]=="concrete.png" and hi[1]>35 and d[0]>10 and d[2]>10:self.roofs.add(o["name"])
        self.pole_xy=np.array(list(self.poles.values()))
        assert len(self.poles)>100 and len(self.roofs)>20
        self.lamp_faces=0;self.roof_faces=0;self.removed_faces=0
    def is_removed(self,o):return o["name"] in self.removed
    def face_override(self,o,triangle,normal):
        # Position and normal already in glTF coordinates; convert to source for tests.
        y=np.asarray(triangle)[:,1]
        if o["name"] in self.roofs and min(y)>32 and abs(normal[1])>.18:
            self.roof_faces+=1;return "RoofFabric"
        if o["name"] in self.poles and min(y)>35 and -.47<normal[1]<-.1:
            self.lamp_faces+=1;return "Floodlight"
        return None
    def shade(self,positions):
        # Vertex colors are only used on the original sand and continuous outer terrain.
        pts=gltf_to_source(positions)
        d=np.min(np.sum((pts[:,None,[0,2]]-self.pole_xy[None,:,:])**2,axis=2),axis=1)
        k=CONFIG["lighting"];v=k["terrainFloor"]+(k["terrainPeak"]-k["terrainFloor"])*np.exp(-d/k["beamRangeM"]**2)
        return np.repeat(v[:,None],3,axis=1).tolist()
    def ground_y(self,x,z):
        q=np.array([x,z]);hits=[]
        for o in self.terrain:
            v=o["v"]-self.origin;lo=v.min(0);hi=v.max(0)
            if x<lo[0] or x>hi[0] or z<lo[2] or z>hi[2]:continue
            for _,_,rr in o["faces"]:
                for j in range(1,len(rr)-1):
                    p=v[[rr[k][0] for k in (0,j,j+1)]]
                    a=p[0,[0,2]];b=p[1,[0,2]]-a;c=p[2,[0,2]]-a
                    det=b[0]*c[1]-b[1]*c[0]
                    if abs(det)<1e-8:continue
                    r=q-a;u=(r[0]*c[1]-r[1]*c[0])/det;w=(b[0]*r[1]-b[1]*r[0])/det
                    if u>=-.001 and w>=-.001 and u+w<=1.001:hits.append(p[0,1]+u*(p[1,1]-p[0,1])+w*(p[2,1]-p[0,1]))
        return float(max(hits)) if hits else None
    def footprint(self,index):
        return self.transform(np.array(self.geo["buildings"][index][2:]).reshape(-1,2)*[1,-1])
    def build(self,glb,glb_terrain_mat):
        s=Scene(glb,self.pole_xy,self.world,self.relief)
        # Retain exactly the original garage length/track-facing wall, preserving pit-box alignment.
        # The old three-wall pit block is replaced, not buried beneath another mesh.
        v=np.concatenate([o["v"]-self.origin for o in self.pit_objects]);lo,hi=v.min(0),v.max(0)
        x0,x1,z0,y=lo[0],hi[0],lo[2],lo[1]
        cfg=CONFIG["pit"];z1=z0+cfg["depthM"];f1=y+cfg["lowerFloorM"];f2=f1+cfg["upperFloorM"]
        zone="PitComplex";bay=(x1-x0)/cfg["garages"];number_mat=garage_number_atlas(glb,cfg["garages"])
        # Continuous foundation, rear and side walls, floor slab, roof; openings have depth.
        s.box(zone,"Apron",x0,x1,y-.22,y,z0,z1)
        s.box(zone,"Limestone",x0,x1,y,f2,z1-.5,z1)
        s.box(zone,"Limestone",x0,x0+.42,y,f2,z0,z1)
        s.box(zone,"Limestone",x1-.42,x1,y,f2,z0,z1)
        s.box(zone,"Limestone",x0,x1,f1-.45,f1+.25,z0,z1)
        s.box(zone,"Limestone",x0,x1,f2-.3,f2+.34,z0-.4,z1+.4)
        for i in range(cfg["garages"]):
            a=x0+i*bay;b=a+bay
            s.box(zone,"Limestone",a,a+.42,y,f1,z0,z1)
            # 10m-deep garage interior, rear dark panel, illumination visible from pit lane.
            s.box(zone,"GarageInterior",a+.43,b-.42,y+.03,y+cfg["doorHeightM"],z0+10,z0+10.35)
            s.box(zone,"GarageInterior",a+.43,b-.42,y+.02,y+.08,z0,z0+10)
            s.box(zone,"BlackFrame",a+.43,b-.42,y+cfg["doorHeightM"],f1-.45,z0,z0+.5)
            s.box(zone,"GarageLamp",a+.9,b-.9,y+cfg["doorHeightM"]-.32,y+cfg["doorHeightM"]-.2,z0+.65,z0+.85)
            # Number plates on each existing frontage bay.
            u0=(i%8)/8;u1=u0+1/8;v0=(i//8)/5;v1=v0+1/5
            c=(a+b)/2;yb=y+cfg["doorHeightM"]+.04;yt=yb+.64;front=z0-.027
            s.quad(zone,number_mat,(c-.32,yb,front),(c-.32,yt,front),(c+.32,yt,front),(c+.32,yb,front),uv=[(u1,v1),(u1,v0),(u0,v0),(u0,v1)])
            # Recessed race-weekend equipment. All assets are independently
            # authored and stay behind the garage frontage, away from the pit lane.
            # A continuous tool bench, cabinet faces and monitor surfaces read
            # appropriately in low pit-lane camera shots.
            s.box(zone,"GarageInterior",a+.64,b-.65,y+.10,y+.89,z0+8.2,z0+9.4)
            s.box(zone,"WhiteSteel",a+.63,b-.64,y+.89,y+.99,z0+8.15,z0+9.49)
            for drawer in range(3):
                h=y+.24+drawer*.21
                s.box(zone,"BlackFrame",a+.78,b-.80,h,h+.045,z0+8.145,z0+8.185)
            s.box(zone,"ServiceDoor",a+.75,a+1.60,y+.10,y+2.25,z0+4.9,z0+5.65)
            s.box(zone,"WhiteSteel",a+.75,a+1.60,y+2.25,y+2.31,z0+4.9,z0+5.65)
            for m in range(2):
                xx=c+(m-.5)*1.45
                s.box(zone,"BlackFrame",xx-.48,xx+.48,y+1.25,y+1.95,z0+8.16,z0+8.31)
                s.quad(zone,"BlueGlass",(xx-.42,y+1.29,z0+8.151),(xx-.42,y+1.90,z0+8.151),(xx+.42,y+1.90,z0+8.151),(xx+.42,y+1.29,z0+8.151))
            # Ceiling lighting continues into the bay, rather than a single
            # bright strip outside an otherwise empty building.
            s.box(zone,"GarageLamp",a+1.05,b-1.05,f1-.54,f1-.45,z0+4.1,z0+4.25)
            s.box(zone,"GarageLamp",a+1.05,b-1.05,f1-.54,f1-.45,z0+7.8,z0+7.95)
            # Upper hospitality ribbon with mullions and a deep balcony edge.
            s.box(zone,"BlueGlass" if i%4 else "WarmGlass",a+.45,b-.45,f1+.55,f2-.52,z0+.6,z0+.77)
            s.box(zone,"BlackFrame",a+.3,a+.45,f1+.55,f2-.52,z0+.52,z0+.79)
            s.box(zone,"WhiteSteel",a+.5,b-.5,f1+.2,f1+.36,z0-1.2,z0+.2)
        # Hospitality guests at the actual upper pit balcony (one group per 3
        # garage bays). Keep behind the parapet, not on the track or pit lane.
        for i in range(0,cfg["garages"],3):
            center=x0+(i+.5)*bay
            for j in range(4):
                px=center+(j-1.5)*.53;pz=z0-.53
                s.box("PitComplex","WhiteSteel" if (i+j)%3 else "BlackFrame",px-.18,px+.18,f1+.36,f1+1.11,pz-.16,pz+.16)
                s.box("PitComplex","Limestone",px-.115,px+.115,f1+1.11,f1+1.35,pz-.11,pz+.11)
        for a in np.arange(x0,x1-.2,cfg["canopyBayM"]):
            b=min(a+cfg["canopyBayM"],x1)
            s.membrane(zone,a,b,z0-1.8,z1+.1,f2+.35,2.9)
        pit_clear=s.min_clearance(np.array([[x0,z0],[x1,z0],[x1,z1],[x0,z1]]))
        assert pit_clear>18, ("pit building too close to main road",pit_clear)
        # Tower footprint is sourced from the circular OSM feature at the real venue.
        t=CONFIG["tower"];poly=self.footprint(t["footprintIndex"]);cx,cz=poly.mean(0)
        radius=float(np.mean(np.linalg.norm(poly-[cx,cz],axis=1)))
        assert len(poly)>12 and 12<radius<25, ("wrong tower footprint",radius,len(poly))
        assert s.min_clearance(poly)>22
        ground=self.ground_y(cx,cz);assert ground is not None,"Tower footprint has no source ground"
        y0=ground+.18;h=t["floorHeightM"];segments=t["ringSegments"];zone="SakhirTower"
        s.ring(zone,"Limestone",cx,cz,ground-.65,y0,radius*1.08,radius*1.08,segments,True)
        s.ring(zone,"Limestone",cx,cz,y0,y0+2,radius*.67,radius*.67,segments,True)
        for i in range(t["floors"]):
            r=radius*(.66+.30*i/(t["floors"]-1));base=y0+2+i*h
            s.ring(zone,"TowerBand",cx,cz,base,base+.46,r+.55,r+.55,segments)
            s.ring(zone,"TowerGlazing",cx,cz,base+.46,base+h-.28,r-.28,r-.28,segments)
            s.ring(zone,"TowerBand",cx,cz,base+h-.28,base+h,r+.3,r+.3,segments)
            for k in range(24):
                a=k*math.tau/24;xx=cx+(r-.18)*math.cos(a);zz=cz+(r-.18)*math.sin(a)
                s.beam(zone,"WhiteSteel",(xx,base+.46,zz),(xx,base+h-.28,zz),.11)
        roof_y=y0+2+t["floors"]*h
        s.ring(zone,"Limestone",cx,cz,roof_y-.1,roof_y+.4,radius,radius,segments,True)
        # Pointed tensile white crown with eight structural peaks (not a copied game model).
        def roof(a,rr):
            peak=(.5+.5*math.cos(a*8))**1.5
            return (cx+radius*rr*math.cos(a),roof_y+.6+2.1*(1-rr)+peak*(1.2+4.4*rr),cz+radius*rr*math.sin(a))
        for i in range(segments):
            a=i*math.tau/segments;b=(i+1)*math.tau/segments
            for r0,r1 in [(0.12,.48),(.48,.78),(.78,1.0)]:
                s.quad(zone,"RoofFabric",roof(a,r0),roof(b,r0),roof(b,r1),roof(a,r1))
            s.tri(zone,"RoofFabric",(cx,roof_y+3.7,cz),roof(b,.12),roof(a,.12))
        for k in range(8):
            a=k*math.tau/8;xx=cx+radius*.87*math.cos(a);zz=cz+radius*.87*math.sin(a)
            top=(xx,roof_y+t["roofMastM"],zz)
            s.beam(zone,"WhiteSteel",(xx,roof_y-.1,zz),top,.28)
            for da in [-math.pi/8,math.pi/8]:s.beam(zone,"WhiteSteel",top,roof(a+da,1),.08)
        # Mapped date palms near the landmark, grounded against retained source terrain.
        trees=self.transform(np.array(self.geo["trees"])[:,:2]*[1,-1]);palms=0
        for i,(px,pz) in enumerate(trees):
            dist=math.hypot(px-cx,pz-cz)
            if not 24<dist<82:continue
            if np.min(np.linalg.norm(self.existing_palms-[px,pz],axis=1))<3:continue
            if np.min(np.linalg.norm(s.road-[px,pz],axis=1))<19:continue
            py=self.ground_y(px,pz)
            if py is None:continue
            s.palm("TowerLandscape",px,py,pz,i);palms+=1
        # Mapped team/hospitality footprints, behind the garage block; continuous real façades.
        added=[]
        for idx in CONFIG["paddock"]["footprints"]:
            q=self.footprint(idx)
            clear=s.min_clearance(q)
            if clear<25:raise ValueError(f"Paddock footprint {idx} encroaches on race corridor: {clear}")
            zone="Paddock_"+str(idx);center=q.mean(0);gy=self.ground_y(*center);base=(gy if gy is not None else 1.15)-.15;top=base+CONFIG["paddock"]["heightM"]
            for a,b in zip(q,np.roll(q,-1,axis=0)):
                A=(a[0],base,a[1]);B=(b[0],base,b[1]);C=(b[0],top,b[1]);D=(a[0],top,a[1])
                s.quad(zone,"Limestone",A,B,C,D)
                # Slightly offset glass bands between stone edges, actual footprint orientation.
                out=(a+b)/2-center;out/=max(np.linalg.norm(out),.001)
                for k in range(max(1,int(np.linalg.norm(b-a)/3.2))):
                    n=max(1,int(np.linalg.norm(b-a)/3.2));p=a+(b-a)*(k+.13)/n+out*.04;r=a+(b-a)*(k+.86)/n+out*.04
                    for l in [base+1.1,base+4.5]:
                        s.quad(zone,"WarmGlass" if k%3==0 else "BlueGlass",(p[0],l,p[1]),(r[0],l,r[1]),(r[0],l+1.9,r[1]),(p[0],l+1.9,p[1]))
                s.tri(zone,"RoofFabric",(center[0],top+.25,center[1]),(b[0],top+.25,b[1]),(a[0],top+.25,a[1]))
            added.append(idx)
        # Real mapped auxiliary footprints. Avoid duplicate author buildings, pit, tower,
        # and the complete main/pit corridor. Heights/façades remain approximations.
        extra=CONFIG["service"]
        occupied=[(np.array([x0,z0]),np.array([x1,z1]))]
        for o in self.pit_objects:
            a=o["v"]-self.origin
            occupied.append((a[:,[0,2]].min(0),a[:,[0,2]].max(0)))
        occupied.append((np.array([cx-radius,cz-radius]),np.array([cx+radius,cz+radius])))
        for idx in added:
            q=self.footprint(idx);occupied.append((q.min(0),q.max(0)))
        # Existing source structures of substantial height (grandstands/gantries/buildings).
        for o in self.source_objects:
            a=o["v"]-self.origin;lo,hi=a.min(0),a.max(0);d=hi-lo
            if d[1]>2.8 and hi[1]>4 and d[0]>2 and d[2]>2 and max(d[0],d[2])<360 and o["tex"] not in ("PalmTree.png","Brushedmetal.png","Desertsand.png"):
                occupied.append((lo[[0,2]],hi[[0,2]]))
        services=[]
        for idx in extra["footprints"]:
            q=self.footprint(idx);lo,hi=q.min(0),q.max(0)
            if any(np.all(hi>a-3) and np.all(lo<b+3) for a,b in occupied):continue
            if s.min_clearance(q)<extra["clearanceM"]:continue
            service_ground=[self.ground_y(*v) for v in q]
            if any(x is None for x in service_ground):continue
            tris=triangulate_polygon(q)
            if not tris:continue
            area=abs(np.sum(q[:,0]*np.roll(q[:,1],-1)-q[:,1]*np.roll(q[:,0],-1)))/2
            h=extra["heightM"][0 if area<160 else 1 if area<900 else 2]
            base=min(service_ground)-.18;top=max(service_ground)+h
            mid=q.mean(0)
            zone="Auxiliary_"+str(int(mid[0]//650))+"_"+str(int(mid[1]//650))
            for a,b in zip(q,np.roll(q,-1,axis=0)):
                s.quad(zone,"ServiceWall",(a[0],base,a[1]),(b[0],base,b[1]),(b[0],top,b[1]),(a[0],top,a[1]))
            for a,b,c in tris:
                s.tri(zone,"ServiceRoof",(q[a,0],top+.10,q[a,1]),(q[b,0],top+.10,q[b,1]),(q[c,0],top+.10,q[c,1]))
            # Original facade detailing on the longest wall, not a copied texture.
            i=int(np.argmax(np.linalg.norm(np.roll(q,-1,axis=0)-q,axis=1)));a=q[i];b=q[(i+1)%len(q)]
            out=(a+b)/2-mid;out/=max(np.linalg.norm(out),.001)
            n=max(1,min(5,int(np.linalg.norm(b-a)/7)))
            for k in range(n):
                u=a+(b-a)*(k+.21)/n+out*.058;v=a+(b-a)*(k+.79)/n+out*.058
                s.quad(zone,"ServiceDoor",(u[0],base+.2,u[1]),(v[0],base+.2,v[1]),(v[0],min(top-.45,base+2.6),v[1]),(u[0],min(top-.45,base+2.6),u[1]))
            occupied.append((lo,hi));services.append(idx)
        assert len(services)>=24, ("missing mapped auxiliary structures",len(services))
        # Reuse source unmarked asphalt, never overwrite an authored surface.
        asphalt=next(i for i,m in enumerate(glb.doc['materials']) if m['name']=='Bahrain_asphalt2-nolines-sandy.png')
        road_mat=copy.deepcopy(glb.doc['materials'][asphalt])
        road_mat['name']='BahrainArch_ServiceAsphalt'
        road_mat['pbrMetallicRoughness']['baseColorFactor']=[.86,.81,.72,1]
        asphalt=len(glb.doc['materials']);glb.doc['materials'].append(road_mat)
        access=build_access_roads(self,s,self.map_data,occupied,asphalt,CONFIG['access'])
        parking=build_parking(self,s,self.map_data,occupied,asphalt,CONFIG['parkingRoadIndices'])
        # Race-weekend detail only on verified unpaved terrain, outside every mapped
        # building, access road, pavement and runoff. The desert outside the venue
        # remains desert. Posts are original plausible temporary event fixtures.
        sand,paved=SurfaceIndex(),SurfaceIndex()
        for obj in self.source_objects:
            tex=(obj['tex'] or '').lower()
            index=sand if tex=='desertsand.png' else paved if any(t in tex for t in ('asphalt','runoff','curb','concrete','concdal')) else None
            if index is None:continue
            verts=obj['v']-self.origin
            for _,_,refs in obj['faces']:
                for j in range(1,len(refs)-1):
                    index.add(verts[[refs[k][0] for k in (0,j,j+1)]])
        segments=[]
        for width,x,y,xx,yy in self.map_data['roads']:
            a,b=self.transform(np.array([[x,-y],[xx,-yy]]));segments.append((a,b,width))
        def event_site(p,half):
            lo=p-half;hi=p+half
            if paved.overlaps(lo-1,hi+1) or any(np.all(hi>=a-2) and np.all(lo<=b+2) for a,b in occupied):return None
            q=np.array([lo,[hi[0],lo[1]],hi,[lo[0],hi[1]],p])
            if s.min_clearance(q[:4])<20:return None
            for a,b,width in segments:
                u=b-a;v=np.dot(p-a,u)/max(.0001,np.dot(u,u))
                if np.linalg.norm(p-a-np.clip(v,0,1)*u)<width*.5+half*1.42+9:return None
            if len(self.existing_palms) and np.min(np.linalg.norm(self.existing_palms-p,axis=1))<half+3:return None
            h=[sand.height(v) for v in q]
            if any(v is None for v in h) or max(h)-min(h)>.65:return None
            return max(h)
        posts=0
        # One safe site per physical section, away from the pit exit and track.
        count=len(s.road)
        for k in range(20):
            i=int((k+.45)*count/20)%count;center=s.road[i]
            tangent=s.road[(i+3)%count]-s.road[(i-3)%count];tangent/=max(.001,np.linalg.norm(tangent));normal=np.array([-tangent[1],tangent[0]])
            for distance in (25,33,42,53,65):
                for side in (-1,1):
                    p=center+normal*distance*side;gy=event_site(p,2.7)
                    if gy is None:continue
                    x,z=p;y=gy;zone="EventPost"
                    # Raised marshal shelter, broad sunshade, equipment cabinet,
                    # and two clearly readable original orange-clad marshal silhouettes.
                    s.box(zone,"ServiceWall",x-1.65,x+1.65,y-.28,y+.22,z-1.4,z+1.4)
                    for dx in (-1.4,1.4):
                        for dz in (-1.1,1.1):s.box(zone,"WhiteSteel",x+dx-.065,x+dx+.065,y+.15,y+2.35,z+dz-.065,z+dz+.065)
                    s.box(zone,"WhiteSteel",x-1.88,x+1.88,y+2.32,y+2.54,z-1.66,z+1.66)
                    s.box(zone,"ServiceWall",x+.75,x+1.34,y+.22,y+1.25,z+.55,z+1.13)
                    for dx in (-.7,.38):
                        s.box(zone,"MarshalOrange",x+dx-.20,x+dx+.20,y+.72,y+1.50,z-.20,z+.20)
                        s.box(zone,"ServiceWall",x+dx-.12,x+dx+.12,y+1.50,y+1.73,z-.12,z+.12)
                        for leg in (-.10,.10):s.box(zone,"ServiceWall",x+dx+leg-.07,x+dx+leg+.07,y+.20,y+.74,z-.09,z+.09)
                    occupied.append((p-3,p+3));posts+=1;break
                else:continue
                break
        # Real mapped date palms around the active circuit perimeter and public
        # access frontage (not randomly placed greenery across sand dunes).
        extra_palms=0
        for i,p in enumerate(trees):
            if extra_palms>=38:break
            if math.hypot(*(p-[cx,cz]))<82:continue
            if np.min(np.linalg.norm(s.road-p,axis=1))>125:continue
            gy=event_site(p,1.45)
            if gy is None:continue
            s.palm("TowerLandscape",*([p[0],gy,p[1],i]));occupied.append((p-2.5,p+2.5));extra_palms+=1
        print("Race-weekend service posts",posts,"mapped perimeter palms",extra_palms)
        # Continuous desert surround starts at the exact authored terrain perimeter.
        # Only outside the authored ground is extended; no fabricated road or venue buildings.
        vv=np.concatenate([o["v"]-self.origin for o in self.terrain])
        low,high=vv.min(0),vv.max(0);ext=CONFIG["surround"]["extentM"];step=CONFIG["surround"]["stepM"]
        edge=float(np.median(vv[(np.isclose(vv[:,0],low[0],atol=.05))|(np.isclose(vv[:,0],high[0],atol=.05))|(np.isclose(vv[:,2],low[2],atol=.05))|(np.isclose(vv[:,2],high[2],atol=.05)),1]))
        strips=[(-ext,low[0],-ext,ext),(high[0],ext,-ext,ext),(low[0],high[0],-ext,low[2]),(low[0],high[0],high[2],ext)]
        for i,(xa,xb,za,zb) in enumerate(strips):
            xx=np.linspace(xa,xb,max(2,math.ceil((xb-xa)/step)+1));zz=np.linspace(za,zb,max(2,math.ceil((zb-za)/step)+1))
            for ix in range(len(xx)-1):
                for iz in range(len(zz)-1):
                    p=[(xx[ix],edge-.025,zz[iz]),(xx[ix],edge-.025,zz[iz+1]),(xx[ix+1],edge-.025,zz[iz+1]),(xx[ix+1],edge-.025,zz[iz])]
                    s.quad("Desert_"+str(i),glb_terrain_mat,*p,uv=[(a[0]/18,-a[2]/18) for a in p],shade=True)
        batches=s.emit()
        assert s.triangles<=CONFIG["budget"]["maxNewTriangles"] and batches<=CONFIG["budget"]["maxNewBatches"],(s.triangles,batches)
        return dict(architecture_triangles=s.triangles,architecture_batches=batches,pit_garages=cfg["garages"],pit_clearance_m=round(pit_clear,2),
                    detailed_garage_bays=cfg["garages"],tower_floors=t["floors"],tower_center_unity_m=[round(cz,2),round(cx,2)],tower_footprint_radius_m=round(radius,2),
                    tower_footprint_index=t["footprintIndex"],tower_ground_y_m=round(ground+float(self.relief.height([cx,cz])),2),mapped_tower_palms=palms,paddock_footprints=added,mapped_auxiliary_footprints=services,source_poles=len(self.poles),source_lamp_faces=self.lamp_faces,
                    source_roof_faces=self.roof_faces,source_pit_objects_replaced=len(self.removed),geographic_fit_rms_m=round(self.fit,2),
                    source_pit_triangles_removed=self.removed_faces,event_marshal_posts=posts,mapped_perimeter_palms=extra_palms,**access,**parking)

