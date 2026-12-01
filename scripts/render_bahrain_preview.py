"""Render actual converted Bahrain GLB, no generated replacement geometry."""
import bpy
from mathutils import Vector
import json
from pathlib import Path
import os
root=Path(os.environ["GITHUB_WORKSPACE"])
src=root/"authored"
out=root/"preview"
out.mkdir(exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(src/"bahrain_dilmun.glb"))
scene=bpy.context.scene
mesh=[o for o in scene.objects if o.type=="MESH"]
assert len(mesh)>60, "The actual authored mesh did not load"
world=bpy.data.worlds.new("Daylight")
scene.world=world
world.use_nodes=True
world.node_tree.nodes["Background"].inputs[0].default_value=(.69,.78,.92,1)
world.node_tree.nodes["Background"].inputs[1].default_value=.45
sun=bpy.data.objects.new("Sun",bpy.data.lights.new("Sun","SUN"))
scene.collection.objects.link(sun)
sun.data.energy=2.9
sun.rotation_euler=(.65,-.4,-.7)
camera=bpy.data.objects.new("Inspection camera",bpy.data.cameras.new("Inspection camera"))
scene.collection.objects.link(camera)
scene.camera=camera
camera.data.clip_end=5000
camera.data.lens=42
scene.render.engine="CYCLES"
scene.cycles.device="CPU"
scene.cycles.samples=12
scene.cycles.use_denoising=True
scene.render.resolution_x=1280
scene.render.resolution_y=720
scene.render.resolution_percentage=100
scene.render.image_settings.file_format="PNG"
scene.view_settings.view_transform="Standard"
scene.view_settings.look="Medium High Contrast" if "Medium High Contrast" in [i.name for i in scene.view_settings.bl_rna.properties["look"].enum_items] else "None"
venue=json.loads((src/"bahrain_authored_route.json").read_text())
p=venue["path"]
route=[Vector((-p[i],p[i+1],p[i+2])) for i in range(0,len(p),3)]
def render(name,pos,target,lens=42):
    camera.location=pos
    camera.rotation_euler=(target-pos).to_track_quat("-Z","Y").to_euler()
    camera.data.lens=lens
    scene.render.filepath=str(out/(name+".png"))
    bpy.ops.render.render(write_still=True)
center=sum(route,Vector((0,0,0)))/len(route)
render("01-overview",center+Vector((160,-1250,1510)),center,37)
for name,d in (("02-start-grid",0),("03-turn-one",550),("04-mid-circuit",2600)):
    j=int(d/venue["length"]*len(route))%len(route)
    target=route[j]
    tang=(route[(j+10)%len(route)]-route[(j-10)%len(route)]).normalized()
    side=Vector((-tang.y,tang.x,0))
    pos=target-tang*26+side*10+Vector((0,0,7))
    render(name,pos,target+tang*35+Vector((0,0,2)),34)
print("PASS: rendered",len(mesh),"actual GLB mesh objects into four views")
