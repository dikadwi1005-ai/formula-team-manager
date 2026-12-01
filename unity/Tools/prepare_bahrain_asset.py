#!/usr/bin/env python3
"""Convert the author's AC3D geometry into a mobile GLB; derive route from real mesh.
Source: Peter Collings, Dilmun (2023), Free Art License. No procedural geometry.
"""
import argparse
import collections
import gzip
import hashlib
import io
import json
import math
import re
import shlex
import struct
import zipfile
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter
from bahrain_architecture import Architecture, material as architecture_material, venue_texture
from bahrain_orientation import gltf_xyz, unity_xyz, signed_winding
from bahrain_driving_surface import bake

LOOK=json.loads((Path(__file__).resolve().parents[2]/"assets/data/bahrain-look.json").read_text())

SHARED_TEXTURES = {"concrete.png":"ee9c49e7e7e8010e5e1261c6e051acbfd8650bed", "tr-barrier.png":"924eac35996a3818f4abd23d316e388064d69937"}
SOURCE_SHA = "63746e0e53c655c6ceb65a85074cd9848bdd3d9c94274775497a87f53a200484"
AUTHOR = "Peter Collings"
SOURCE = "https://sourceforge.net/p/speed-dreams/discussion/tracks/thread/4365857cc3/"
LICENSE = "https://artlibre.org/licence/lal/en/"


def parse_ac(raw):
    lines = raw.decode("utf-8").splitlines()
    assert lines[0] == "AC3Db"
    materials, objects = [], []
    i = 1
    while i < len(lines):
        line = lines[i]
        if line.startswith("MATERIAL "):
            tokens = shlex.split(line)
            k = tokens.index("rgb")
            materials.append([float(v) for v in tokens[k+1:k+4]])
            i += 1
            continue
        if not line.startswith("OBJECT "):
            i += 1
            continue
        obj = {"name": "", "tex": None, "v": [], "faces": []}
        i += 1
        while i < len(lines):
            line = lines[i]
            i += 1
            if line.startswith("name "):
                obj["name"] = shlex.split(line)[1]
            elif line.startswith("texture "):
                obj["tex"] = shlex.split(line)[1]
            elif line.startswith("loc ") or line.startswith("rot "):
                raise ValueError("Unexpected AC local transform; cannot silently flatten")
            elif line.startswith("numvert "):
                nv = int(line.split()[1])
                obj["v"] = np.array([list(map(float, s.split())) for s in lines[i:i+nv]])
                i += nv
            elif line.startswith("numsurf "):
                ns = int(line.split()[1])
                for _ in range(ns):
                    assert lines[i].startswith("SURF ") and lines[i+1].startswith("mat ") and lines[i+2].startswith("refs ")
                    flags = int(lines[i].split()[1], 0)
                    mi = int(lines[i+1].split()[1])
                    n = int(lines[i+2].split()[1])
                    i += 3
                    refs = [s.split() for s in lines[i:i+n]]
                    i += n
                    assert flags & 0x0f == 0 and n >= 3, "Unsupported AC primitive"
                    obj["faces"].append((mi, flags, [(int(v), float(u), float(w)) for v,u,w in refs]))
            elif line.startswith("kids "):
                break
        if len(obj["v"]):
            objects.append(obj)
    assert len(objects)>2000 and len(materials)>0
    return materials, objects


def cross_sections(objects, prefix):
    roads = sorted((o for o in objects if re.fullmatch(prefix+r"\d+", o["name"])),
                   key=lambda o: int(re.search(r"\d+",o["name"]).group()))
    result = []
    for o in roads:
        assert len(o["v"]) % 2 == 0
        for pair in o["v"].reshape(-1,2,3):
            result.append((o["name"],pair))
    return result


def sample_route(sections, nominal_length):
    # AC3D's main strip contains alternating left/right vertices at consecutive stations.
    pairs=[]
    for _,p in sections:
        width=np.linalg.norm((p[1]-p[0])[[0,2]])
        assert 12<width<16, f"Unexpected width {width}"
        if not pairs or np.linalg.norm(p.mean(axis=0)-pairs[-1].mean(axis=0))>.01:
            pairs.append(p)
    center=np.array(pairs).mean(axis=1)
    gaps=np.linalg.norm(np.diff(center[:,[0,2]],axis=0),axis=1)
    assert max(gaps)<7, f"Discontinuous centerline: {max(gaps)}"
    gap=float(np.linalg.norm((center[-1]-center[0])[[0,2]]))
    assert gap<1, f"Unclosed authored lap: {gap}m"
    # Snap the existing main road endpoints together at the source seam.
    seam=(sections[0][1]+sections[-1][1])/2
    sections[0][1][:]=seam
    sections[-1][1][:]=seam
    center[0]=seam.mean(axis=0)
    center=center[:-1]; pairs=np.array(pairs[:-1])
    origin=center.mean(axis=0)
    origin[1]=0
    c=np.vstack((center,center[0]))
    lengths=np.linalg.norm(np.diff(c[:,[0,2]],axis=0),axis=1)
    arc=np.r_[0,np.cumsum(lengths)]
    measured=float(arc[-1])
    assert abs(measured-nominal_length)<nominal_length*.03, (measured,nominal_length)
    n=math.ceil(nominal_length/2)
    d=np.arange(n)*measured/n
    raw=np.column_stack([np.interp(d,arc,c[:,i]) for i in range(3)])
    # Retain the source reference frame for footprint/DEM fitting before final orientation.
    unity=raw-origin
    # derive lateral slope in Unity from the source edges
    bank=np.degrees(np.arctan2(pairs[:,0,1]-pairs[:,1,1],np.linalg.norm((pairs[:,1,:]-pairs[:,0,:])[:,[0,2]],axis=1)))
    bank=np.interp(d,arc,np.r_[bank,bank[0]])
    return raw,unity,bank,origin,measured,gap


def geo_comparison(geo, world, nominal):
    p=np.array(geo["path"]).reshape(-1,3)[:,[0,1]]*np.array([1,-1])
    q=world[:,[0,2]]
    # Compare shape without claiming an official survey: optimize phase, rotation, scale.
    n=360
    def resample(x):
        a=np.vstack([x,x[0]])
        ar=np.r_[0,np.cumsum(np.linalg.norm(np.diff(a,axis=0),axis=1))]
        return np.column_stack([np.interp(np.arange(n)*ar[-1]/n,ar,a[:,i]) for i in range(2)])
    p=resample(p);q=resample(q)
    p-=p.mean(axis=0);q-=q.mean(axis=0)
    best=None
    best_mirror=None
    for direction in [1,-1]:
        qq=q[::direction]
        for shift in range(n):
            b=np.roll(qq,shift,axis=0)
            u,s,v=np.linalg.svd(b.T@p)
            rot=u@v
            mirrored=bool(np.linalg.det(rot)<0)
            scale=float(s.sum()/(b*b).sum())
            errors=np.linalg.norm(b@rot*scale-p,axis=1)
            candidate=(float(np.sqrt(np.mean(errors**2))),float(np.max(errors)),shift,direction,scale)
            if mirrored:
                if best_mirror is None or candidate[0]<best_mirror[0]:best_mirror=candidate
            elif best is None or candidate[0]<best[0]:best=candidate
    assert best is not None
    def describe(v):return dict(rms_m=round(v[0],3),max_m=round(v[1],3),phase_m=round(v[2]*nominal/n,3),direction=v[3],scale=round(v[4],5))
    return dict(rotation=describe(best),reflection=describe(best_mirror))


def pit_analysis(objects, raw, nominal):
    rows=[]
    for o in objects:
        if not re.fullmatch(r"tkRS\d+",o["name"]):continue
        p=o["v"]
        if len(p)%2:continue
        for pair in p.reshape(-1,2,3):
            width=float(np.linalg.norm((pair[1]-pair[0])[[0,2]]))
            if width<7:continue
            c=pair.mean(axis=0)
            j=int(np.argmin(np.sum((raw[:,[0,2]]-c[[0,2]])**2,axis=1)))
            diff=c-raw[j]
            tangent=raw[(j+1)%len(raw)]-raw[(j-1)%len(raw)]
            right=np.array([-tangent[2],0,tangent[0]])
            right/=max(np.linalg.norm(right),.001)
            offset=float(diff@right)
            rows.append((j*nominal/len(raw),width,offset,o["tex"],o["name"]))
    rows.sort()
    return [{"d":round(d,2),"width":round(w,2),"offset":round(o,2),"texture":tex,"object":name} for d,w,o,tex,name in rows]


class GLB:
    def __init__(self, archive, materials, origin, shared):
        self.shared=shared
        self.z=archive
        self.source_materials=materials
        self.origin=origin
        self.binary=bytearray()
        self.doc=dict(asset=dict(version="2.0",generator="Gridforge AC3D source converter",
                                 copyright=f"{AUTHOR}, Dilmun, Free Art License; source {SOURCE}"),
                      scene=0,scenes=[dict(nodes=[])],nodes=[],meshes=[],materials=[],textures=[],images=[],
                      samplers=[dict(magFilter=9729,minFilter=9987,wrapS=10497,wrapT=10497)],
                      accessors=[],bufferViews=[],buffers=[])
        self.tex_cache={}
        self.normal_cache={}
        self.flat_normals=set()
        self.source_pixels={}
        self.mat_cache={}
        self.entries={s.casefold():s for s in archive.namelist()}
        self.texture_pixels=0
        self.repainted_textures=[]

    def view(self,raw,target=None):
        while len(self.binary)%4:self.binary.append(0)
        offset=len(self.binary);self.binary.extend(raw)
        v=dict(buffer=0,byteOffset=offset,byteLength=len(raw))
        if target:v["target"]=target
        self.doc["bufferViews"].append(v)
        return len(self.doc["bufferViews"])-1

    def accessor(self,array,ty):
        a=np.asarray(array,dtype="<f4")
        assert len(a)>0 and np.all(np.isfinite(a))
        v=self.view(a.tobytes(),34962)
        at=dict(bufferView=v,componentType=5126,count=len(a),type=ty)
        if ty=="VEC3":
            at.update(min=a.min(axis=0).tolist(),max=a.max(axis=0).tolist())
        self.doc["accessors"].append(at)
        return len(self.doc["accessors"])-1

    def texture(self,name):
        if name in self.tex_cache:return self.tex_cache[name]
        source=self.entries.get(("Dilmun/"+name).casefold())
        if source:
            raw=self.z.read(source)
        else:
            assert name in SHARED_TEXTURES, f"Missing source texture: {name}"
            raw=(self.shared/name).read_bytes()
            digest=hashlib.sha1(("blob "+str(len(raw))+"\0").encode()+raw).hexdigest()
            assert digest==SHARED_TEXTURES[name], f"Shared texture changed: {name}"
        im=Image.open(io.BytesIO(raw)).convert("RGBA")
        im,repainted=venue_texture(im,name)
        if repainted:self.repainted_textures.append(name)
        im.thumbnail((2048,2048),Image.Resampling.LANCZOS)
        self.texture_pixels+=im.width*im.height
        if "asphalt" in name.lower():self.source_pixels[name]=im.convert("L")
        transparent=im.getchannel("A").getextrema()[0]<255
        out=io.BytesIO()
        if transparent:
            im.save(out,format="PNG",optimize=True)
            mime="image/png"
        else:
            im.convert("RGB").save(out,format="JPEG",quality=94,subsampling=0)
            mime="image/jpeg"
        v=self.view(out.getvalue())
        self.doc["images"].append(dict(bufferView=v,mimeType=mime,name=name))
        self.doc["textures"].append(dict(source=len(self.doc["images"])-1,sampler=0))
        idx=len(self.doc["textures"])-1
        self.tex_cache[name]=(idx,transparent)
        return idx,transparent

    def asphalt_normal(self,name):
        # Retain the author's base texture. Derive only low-amplitude micro-relief
        # from its high-frequency luminance, not new road or marking geometry.
        if name in self.normal_cache:return self.normal_cache[name]
        if name in self.flat_normals:return None
        size=int(LOOK["asphaltNormalSize"])
        gray=self.source_pixels[name].resize((size,size),Image.Resampling.LANCZOS)
        height=np.asarray(gray,dtype=np.float32)/255
        low=np.asarray(gray.filter(ImageFilter.GaussianBlur(2.0)),dtype=np.float32)/255
        micro=np.clip(height-low,-.045,.045)
        dx=(np.roll(micro,-1,axis=1)-np.roll(micro,1,axis=1))*LOOK["asphaltNormalStrength"]
        dy=(np.roll(micro,-1,axis=0)-np.roll(micro,1,axis=0))*LOOK["asphaltNormalStrength"]
        n=np.stack((-dx,dy,np.ones_like(dx)),axis=-1)
        n/=np.linalg.norm(n,axis=-1,keepdims=True)
        rgb=np.rint((n*.5+.5)*255).astype(np.uint8)
        if np.ptp(rgb[:,:,0])==0 and np.ptp(rgb[:,:,1])==0:
            self.flat_normals.add(name);return None
        out=io.BytesIO();Image.fromarray(rgb,"RGB").save(out,format="PNG",optimize=True)
        self.doc["images"].append(dict(bufferView=self.view(out.getvalue()),mimeType="image/png",name=name+"-micro-normal"))
        self.doc["textures"].append(dict(source=len(self.doc["images"])-1,sampler=0))
        index=len(self.doc["textures"])-1
        self.normal_cache[name]=index
        self.texture_pixels+=size*size
        return index

    @staticmethod
    def triangle_tangent(pos,uv,normal):
        e1,e2=pos[1]-pos[0],pos[2]-pos[0]
        d1,d2=uv[1]-uv[0],uv[2]-uv[0]
        det=d1[0]*d2[1]-d1[1]*d2[0]
        if abs(det)>1e-8:
            t=(e1*d2[1]-e2*d1[1])/det
            b=(e2*d1[0]-e1*d2[0])/det
        else:
            t=e1;b=np.cross(normal,t)
        t=t-normal*np.dot(normal,t)
        length=np.linalg.norm(t)
        if length<1e-8:
            t=np.cross(normal,[1,0,0] if abs(normal[0])<.9 else [0,1,0]);length=np.linalg.norm(t)
        t=t/length
        return [*t.tolist(),-1.0 if np.dot(np.cross(normal,t),b)<0 else 1.0]

    def material(self,tex,idx,road):
        key=(tex,idx,road)
        if key in self.mat_cache:return self.mat_cache[key]
        pbr=dict(baseColorFactor=self.source_materials[idx]+[1],metallicFactor=0,roughnessFactor=LOOK['dryRoughness'] if road else .9)
        m=dict(name=("BahrainRoad_" if road==1 else "BahrainPit_" if road==2 else "Bahrain_")+(tex or str(idx)),pbrMetallicRoughness=pbr,doubleSided=True)
        if tex:
            ti,alpha=self.texture(tex)
            pbr["baseColorTexture"]=dict(index=ti)
            if alpha:m.update(alphaMode="MASK",alphaCutoff=.35)
            if road and "asphalt" in tex.lower():
                normal=self.asphalt_normal(tex)
                if normal is not None:m["normalTexture"]=dict(index=normal)
        self.doc["materials"].append(m)
        k=len(self.doc["materials"])-1
        self.mat_cache[key]=k
        return k

    @staticmethod
    def correct_sign_uv(vertices,refs,texture):
        # Validate readability after converting the source into corrected glTF coordinates.
        # Preserve left-to-right readability on the existing near-vertical panels.
        # Correct each complete UV island (the original polygon), not each triangle.
        if not texture or not re.fullmatch(r"(?:BannerTex\d+\.png|pylon3\.png|turn\d+[LR]\.rgb)",texture,re.I):return refs,False
        for j in range(1,len(refs)-1):
            rr=[refs[i] for i in (0,j,j+1)]
            pos=np.array([vertices[a[0]] for a in rr])
            uv=np.array([(u,1-w) for _,u,w in rr])
            e1,e2=pos[1]-pos[0],pos[2]-pos[0]
            normal=np.cross(e1,e2);length=np.linalg.norm(normal)
            if length<1e-7:continue
            normal/=length
            if abs(normal[1])>.25:return refs,False
            d1,d2=uv[1]-uv[0],uv[2]-uv[0]
            det=d1[0]*d2[1]-d1[1]*d2[0]
            if abs(det)<1e-8:continue
            tangent=(e1*d2[1]-e2*d1[1])/det;tlen=np.linalg.norm(tangent)
            right=np.cross(-normal,[0,1,0]);rlen=np.linalg.norm(right)
            if tlen<1e-8 or rlen<1e-8:return refs,False
            if np.dot(tangent/tlen,right/rlen)<-.75:
                umin=min(a[1] for a in refs);umax=max(a[1] for a in refs)
                return [(idx,umin+umax-u,w) for idx,u,w in refs],True
            return refs,False
        return refs,False

    def export(self,objects,out,architecture,route):
        groups=collections.defaultdict(lambda:[[],[],[],[]])
        triangles=0
        degenerate=0
        corrected_signs=0
        for o in objects:
            if architecture.is_removed(o):
                architecture.removed_faces+=sum(len(refs)-2 for _,_,refs in o['faces']);continue
            source_v=o["v"]-self.origin
            v=gltf_xyz(architecture.relief.deform(source_v))
            road=1 if re.fullmatch(r"tkMn\d+",o["name"]) else 2 if o["tex"] and "asphalt" in o["tex"].lower() and re.fullmatch(r"(?:tkRS|t\d+RB)\d+",o["name"]) else 0
            for mi,flags,refs in o["faces"]:
                refs,corrected=self.correct_sign_uv(v,refs,o["tex"])
                corrected_signs+=int(corrected)
                for j in range(1,len(refs)-1):
                    rr=[refs[i] for i in (0,j,j+1)] # source-to-glTF is a proper rotation
                    pos=np.array([v[a[0]] for a in rr])
                    normal=np.cross(pos[1]-pos[0],pos[2]-pos[0])
                    length=float(np.linalg.norm(normal))
                    if length<1e-7:degenerate+=1;continue
                    if road and normal[1]<0:
                        rr[1],rr[2]=rr[2],rr[1]
                        pos[[1,2]]=pos[[2,1]]
                        normal=-normal
                    normal/=length
                    mid=pos.mean(axis=0)
                    cell=(math.floor(mid[0]/300),math.floor(mid[2]/300))
                    override=architecture.face_override(o,source_v[[a[0] for a in rr]],normal)
                    key=(cell,o["tex"],mi,road,override)
                    g=groups[key]
                    g[0].extend(pos.tolist())
                    g[1].extend([normal.tolist()]*3)
                    uv=np.array([(u,1-w) for _,u,w in rr]);g[2].extend(uv.tolist())
                    if road and o['tex'] and 'asphalt' in o['tex'].lower():g[3].extend([self.triangle_tangent(pos,uv,normal)]*3)
                    triangles+=1
        terrain_mat=None
        for (cell,tex,mi,road,override),(pos,norm,uv,tangent) in groups.items():
            mat=architecture_material(self,override) if override else self.material(tex,mi,road)
            primitive=dict(attributes=dict(POSITION=self.accessor(pos,"VEC3"),NORMAL=self.accessor(norm,"VEC3"),TEXCOORD_0=self.accessor(uv,"VEC2")),material=mat,mode=4)
            if tex=="Desertsand.png" and not override:
                primitive["attributes"]["COLOR_0"]=self.accessor(architecture.shade(pos),"VEC3");terrain_mat=mat
            elif road:
                # Bake local lamp attenuation into road vertices with a bright floor for night racing.
                tint=np.asarray(architecture.shade(pos));primitive["attributes"]["COLOR_0"]=self.accessor((.78+.22*tint).tolist(),"VEC3")
            if "normalTexture" in self.doc["materials"][mat]:
                assert len(tangent)==len(pos)
                primitive["attributes"]["TANGENT"]=self.accessor(tangent,"VEC4")
            name=f"{'Road' if road==1 else 'Pit' if road==2 else 'Circuit'}_{cell[0]}_{cell[1]}_{mat}"
            self.doc["meshes"].append(dict(name=name,primitives=[primitive]))
            self.doc["nodes"].append(dict(name=name,mesh=len(self.doc["meshes"])-1))
            self.doc["scenes"][0]["nodes"].append(len(self.doc["nodes"])-1)
        assert terrain_mat is not None
        arch_report=architecture.build(self,terrain_mat)
        drive_report=bake(route, groups, self)
        assert arch_report["source_lamp_faces"]>1500 and arch_report["source_roof_faces"]>500
        assert self.normal_cache, "No authored asphalt micro-normal maps"
        assert corrected_signs>0, "Expected source signage readability corrections"
        while len(self.binary)%4:self.binary.append(0)
        self.doc["buffers"]=[dict(byteLength=len(self.binary))]
        js=json.dumps(self.doc,separators=(",",":")).encode()
        js+=b" "*((-len(js))%4)
        data=struct.pack("<4sII",b"glTF",2,12+8+len(js)+8+len(self.binary))+struct.pack("<I4s",len(js),b"JSON")+js+struct.pack("<I4s",len(self.binary),b"BIN\0")+self.binary
        out.write_bytes(data)
        return dict(triangles=triangles+arch_report['architecture_triangles']+drive_report['drive_grid_triangles']+drive_report['drive_pit_box_triangles']+drive_report['drive_pit_wall_triangles']+drive_report['drive_pit_exit_paint_triangles'],source_triangles_retained=triangles,degenerate=degenerate,mesh_batches=len(self.doc['meshes']),**arch_report,**drive_report,materials=len(self.doc["materials"]),normal_textures=len(self.normal_cache),corrected_sign_uv_faces=corrected_signs,repainted_textures=self.repainted_textures,textures=len(self.doc["textures"]),texture_pixels=self.texture_pixels,glb_bytes=len(data),texture_rgba_memory_estimate=round(self.texture_pixels*4/1048576,2))


def main():
    p=argparse.ArgumentParser()
    p.add_argument("--source",type=Path,required=True)
    p.add_argument("--venue",type=Path,required=True)
    p.add_argument("--out",type=Path,required=True)
    p.add_argument("--shared-textures",type=Path,required=True)
    args=p.parse_args()
    args.out.mkdir(parents=True,exist_ok=True)
    assert hashlib.sha256(args.source.read_bytes()).hexdigest()==SOURCE_SHA
    geo=json.loads(gzip.decompress(args.venue.read_bytes()))
    map_data=json.loads(gzip.decompress((args.venue.parent/"mapdetail.track").read_bytes()))["bahrain"]
    with zipfile.ZipFile(args.source) as z:
        mats,objects=parse_ac(z.read("Dilmun/Dilmun.ac"))
        sections=cross_sections(objects,"tkMn")
        raw,unity,banks,origin,measured,gap=sample_route(sections,geo["length"])
        report=dict(author=AUTHOR,source=SOURCE,license=LICENSE,objects=len(objects),sections=len(sections),
                    nominal_lap_m=geo["length"],source_lap_m=round(measured,3),source_seam_m=round(gap,3),
                    road_min_y=float(raw[:,1].min()),road_max_y=float(raw[:,1].max()),
                    geographic_min_y=min(geo["path"][2::3]),geographic_max_y=max(geo["path"][2::3]),
                    comparison=geo_comparison(geo,unity,geo["length"]))
        report["pit_sections"]=pit_analysis(objects,raw,geo["length"])
        glb=GLB(z,mats,origin,args.shared_textures)
        architecture=Architecture(geo,unity,objects,origin,map_data)
        route=dict(geo)
        corrected=unity_xyz(architecture.relief.deform(unity))
        route["path"]=np.column_stack([corrected[:,0],-corrected[:,2],corrected[:,1]]).round(5).ravel().tolist()
        route["banks"]=architecture.relief.bank(unity,banks).round(5).tolist()
        report["corrected_winding_deg"]=round(signed_winding(corrected),3)
        report["corrected_road_min_y"]=round(float(corrected[:,1].min()),3)
        report["corrected_road_max_y"]=round(float(corrected[:,1].max()),3)
        assert abs(report["corrected_winding_deg"]+360)<.01, "Bahrain must be clockwise"
        assert np.ptp(corrected[:,1])>12, "Geographic terrain relief not applied"
        route["width"]=14.0
        # Actual source lamp pole positions, in the same corrected metre frame as the road.
        pole_lamps=[]
        for obj in objects:
            if obj["name"] in architecture.poles:
                v=obj["v"]-origin;lo,hi=v.min(0),v.max(0);q=(lo+hi)/2;q[1]=hi[1]-1.8
                pole_lamps.extend(unity_xyz(architecture.relief.deform(q)).round(4).tolist())
        route["floodlights"]=pole_lamps
        assert len(pole_lamps)//3==len(architecture.poles)
        # Pit box positions come directly from the author's marked pit asphalt.
        marker=[r["d"] for r in report["pit_sections"] if r["texture"]=="asphalt2-pits.png"]
        assert len(marker)>40
        entry=min(marker)-120
        exit_m=375.0
        route["pit"]=[1,entry,exit_m]
        route["pitBoxes"]=[min(marker)+12-entry,max(marker)-12-entry]
        # Entry/merge are geometry stations, not the 80 km/h control gates.
        # 421 m nominal limiter zone, covering all marked service boxes.
        route["pitLimiter"]=[78.0,499.0]
        assert route["pitLimiter"][0]<route["pitBoxes"][0]<route["pitBoxes"][1]<route["pitLimiter"][1]
        report.update(glb.export(objects,args.out/"bahrain_dilmun.glb",architecture,route))
        report["pit_gate"]={"entry":entry,"exit":exit_m,"first_box":min(marker)+12,"last_box":max(marker)-12,"limiter_start":entry+78,"limiter_end":entry+499,"limiter_length_m":421}
        assert report["comparison"]["rotation"]["rms_m"]<15, "Authored road shape differs excessively from geographic layout"
        assert report["comparison"]["rotation"]["direction"]==1, "Wrong travel direction"
        (args.out/"bahrain_authored_route.json").write_text(json.dumps(route,separators=(",",":")))
        (args.out/"geometry_report.json").write_text(json.dumps(report,indent=2))
        (args.out/"ATTRIBUTION.txt").write_text(f"Dilmun (Grand Prix of Bahrain), {AUTHOR}, March 2023.\nOriginal author source: {SOURCE}\nFree Art License: {LICENSE}\nModified: AC3D-to-glTF conversion, FIA-clockwise corrected axis handedness and geographic DEM relief, sub-metre seam snap, material/texture batching, mobile texture limits, source-derived asphalt micro-normal maps with tangent basis, restored front-facing signage UV orientation, original pit building replaced with reference-based independent 39-bay architecture with original garage equipment and lights, mapped parking bays with independently modeled stationary vehicles, mapped eight-floor tower and team facilities (OpenStreetMap contributors, ODbL), white canopy material on existing roofs, emissive original pole lenses, vertex-colored desert surround, selectively projected OSM-derived mapped access roads on uncovered source ground, independently lettered real venue name panels and source runoff recolor, sampled centerline and pit positions, pavement height atlas and independent world-space start grid boxes replacing decorative repeated grid texture. Shared concrete.png and tr-barrier.png are from Speed Dreams project common artwork, mirrored at https://github.com/argos-research/speed-dreams/tree/master/data/data/textures ; exact upstream Git blobs recorded in converter. Source art remains separately available from the author.\n")
        summary={k:v for k,v in report.items() if k!="pit_sections"}
        print(json.dumps(summary,indent=2))
        print("PIT TEXTURE RANGES")
        for tex in sorted(set(r["texture"] or "" for r in report["pit_sections"])):
            r=[x for x in report["pit_sections"] if (x["texture"] or "")==tex]
            print(tex,len(r),[(r[i]["d"],r[i]["width"],r[i]["offset"]) for i in range(0,len(r),max(1,len(r)//20))])
        assert report["triangles"]>50000 and report["textures"]>=20 and report["glb_bytes"]<80_000_000
        print("PASS source geometry, track continuity and GLB conversion")


if __name__=="__main__":
    main()
