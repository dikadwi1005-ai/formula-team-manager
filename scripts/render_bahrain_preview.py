"""Render actual integrated Bahrain GLB with reference-based architecture and night lighting."""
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
look=json.loads((root/"assets/data/bahrain-look.json").read_text())
world=bpy.data.worlds.new("Bahrain cohesive sky")
scene.world=world
world.use_nodes=True
nodes=world.node_tree.nodes
links=world.node_tree.links
ambient=nodes["Background"]
visible=nodes.new("ShaderNodeBackground")
coord=nodes.new("ShaderNodeTexCoord")
axis=nodes.new("ShaderNodeSeparateXYZ")
links.new(coord.outputs["Normal"],axis.inputs["Vector"])
ramp=nodes.new("ShaderNodeValToRGB")
ramp.color_ramp.elements[0].position=0.0
ramp.color_ramp.elements[1].position=.78
links.new(axis.outputs["Z"],ramp.inputs["Fac"])
links.new(ramp.outputs["Color"],visible.inputs["Color"])
light_path=nodes.new("ShaderNodeLightPath")
mix=nodes.new("ShaderNodeMixShader")
links.new(light_path.outputs["Is Camera Ray"],mix.inputs[0])
links.new(ambient.outputs[0],mix.inputs[1])
links.new(visible.outputs[0],mix.inputs[2])
links.new(mix.outputs[0],nodes["World Output"].inputs["Surface"])
ambient.inputs[1].default_value=.55
visible.inputs[1].default_value=1.0
sun=bpy.data.objects.new("Sun",bpy.data.lights.new("Sun","SUN"))
scene.collection.objects.link(sun)
import math
sun.rotation_euler=(math.radians(90-look["sunPitch"]),0,math.radians(look["sunYaw"]))
sun.data.angle=math.radians(12)
def weather(wet):
    state=look["wet" if wet else "dry"]
    sun.data.energy=state["sunIntensity"]*1.8
    sun.data.color=state["sunColor"]
    ambient.inputs[0].default_value=(*state["sky"],1)
    ramp.color_ramp.elements[0].color=(*state["horizon"],1)
    ramp.color_ramp.elements[1].color=(*state["zenith"],1)
    for mat in bpy.data.materials:
        if not mat.use_nodes or not mat.name.startswith(("BahrainRoad_","BahrainPit_","BahrainArch_ServiceAsphalt")):continue
        for node in list(mat.node_tree.nodes):
            if node.type=="BSDF_PRINCIPLED":
                node.inputs["Roughness"].default_value=look["wetRoughness" if wet else "dryRoughness"]
                if wet:
                    bc=node.inputs["Base Color"]
                    if bc.is_linked:
                        original=bc.links[0].from_socket
                        multiply=mat.node_tree.nodes.new("ShaderNodeMixRGB")
                        multiply.blend_type="MULTIPLY"
                        multiply.inputs[0].default_value=1
                        multiply.inputs[2].default_value=(*look["wetPavement"],1)
                        mat.node_tree.links.new(original,multiply.inputs[1])
                        mat.node_tree.links.new(multiply.outputs[0],bc)
                    else:
                        color=bc.default_value[:]
                        bc.default_value=tuple(color[i]*look["wetPavement"][i] for i in range(3))+(color[3],)
weather(False)
camera=bpy.data.objects.new("Inspection camera",bpy.data.cameras.new("Inspection camera"))
scene.collection.objects.link(camera)
scene.camera=camera
camera.data.clip_end=5000
camera.data.lens=42
scene.render.engine="CYCLES"
scene.cycles.device="CPU"
# Some distro Blender builds omit Intel Open Image Denoise. Preserve the
# preview on those runners by using more samples without the optional filter.
try:
    import _cycles
    can_denoise = bool(getattr(_cycles, "with_openimagedenoise", False))
except ImportError:
    can_denoise = False
scene.cycles.use_denoising = can_denoise
scene.cycles.samples = 24 if can_denoise else 96
print("PREVIEW: CPU samples =", scene.cycles.samples, "OIDN =", can_denoise)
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
# FIA diagram frame: main straight on left, T1 at the top.
bounds_min=Vector(tuple(min(v[i] for v in route) for i in range(3)))
bounds_max=Vector(tuple(max(v[i] for v in route) for i in range(3)))
mid=(bounds_min+bounds_max)/2
camera.location=mid+Vector((0,0,1500))
camera.rotation_euler=(0,0,math.pi)
camera.data.type="ORTHO"
camera.data.ortho_scale=1500
scene.render.resolution_x=1120;scene.render.resolution_y=1280
scene.render.filepath=str(out/"01-overview.png")
bpy.ops.render.render(write_still=True)
camera.data.type="PERSP"
scene.render.resolution_x=1280;scene.render.resolution_y=720
def trackside(name,d):
    j=int(d/venue["length"]*len(route))%len(route)
    target=route[j]
    tang=(route[(j+10)%len(route)]-route[(j-10)%len(route)]).normalized()
    side=Vector((-tang.y,tang.x,0))
    c=look["camera"]
    pos=target-tang*26-side*(c["tracksideOffset"]+5)+Vector((0,0,c["tracksideHeight"]))
    render(name,pos,target+tang*c["tracksideLookAhead"]+Vector((0,0,1)),42)
# Explicit views toward the pit frontage and tower from the actual track coordinate frame.
report=json.loads((src/"geometry_report.json").read_text())
def point(x,y,z):
    # Existing physical viewpoints, transformed into the corrected frame. Altitude follows DEM.
    q=Vector((-z,-x,y));j=min(range(len(route)),key=lambda i:(route[i].x-q.x)**2+(route[i].y-q.y)**2)
    q.z+=route[j].z-1
    return q
render("02-pit-straight",point(-306,12,-310),point(-70,8,-277),30)
render("03-tower-turn-one",point(490,6,-307),point(387,23,-208),39)
trackside("04-mid-circuit",2600)
render("06-venue-aerial",center+Vector((330,-1100,930)),center,40)
weather(True)
render("05-wet-pit-straight",point(-306,12,-310),point(-70,8,-277),30)
print("PASS: rendered",len(mesh),"actual GLB mesh objects into six dry/wet views")

