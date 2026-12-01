import bpy, math, pathlib,sys
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:]; source=pathlib.Path(args[0]); prepared=pathlib.Path(args[1]); dest=pathlib.Path(args[2]); dest.mkdir(parents=True,exist_ok=True)
models=['rb22','sf26','w17','mcl40','r26']
def look(o,t):
 o.rotation_euler=(Vector(t)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,loc,power,size,colour):
 data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size;data.color=colour;o=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(o);o.location=loc;look(o,(0,0,.55))
def make(path,out):
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.gltf(filepath=str(path))
 mesh=[o for o in bpy.context.scene.objects if o.type=='MESH']
 minimum=min((o.matrix_world@Vector(c)).z for o in mesh for c in o.bound_box)
 # Preserve source world transform, only moving the complete scene onto studio floor.
 bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,minimum-.014))
 plane=bpy.context.object;mat=bpy.data.materials.new('Neutral studio floor');mat.diffuse_color=(.065,.08,.11,1);mat.use_nodes=True
 pr=mat.node_tree.nodes.get('Principled BSDF');pr.inputs['Base Color'].default_value=(.065,.08,.11,1);pr.inputs['Roughness'].default_value=.43;plane.data.materials.append(mat)
 bpy.ops.object.camera_add(location=(5.8,-7.0,3.7+minimum));cam=bpy.context.object;look(cam,(0,0,.54+minimum));cam.data.type='ORTHO';cam.data.ortho_scale=7.2;bpy.context.scene.camera=cam
 area('softbox',(4,-2,7),2100,5,(.88,.94,1));area('rim',(-4,3,5),2000,4,(1,.76,.55));area('fill',(0,-6,4),1300,3,(.85,.92,1));area('strip',(0,4,8),1500,6,(1,1,1))
 scene=bpy.context.scene;scene.world=bpy.data.worlds.new('Studio');scene.world.use_nodes=True;scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.18,.21,.27,1);scene.world.node_tree.nodes['Background'].inputs[1].default_value=.35
 scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=False;scene.render.resolution_x=720;scene.render.resolution_y=405;scene.render.resolution_percentage=100
 scene.render.image_settings.file_format='JPEG';scene.render.image_settings.quality=93;scene.render.filepath=str(out);bpy.ops.render.render(write_still=True)
for k in models:
 for tag,p in [('before',source/(k+'.glb')),('after',prepared/(k+'_active.glb'))]:
  if not (dest/(k+'-'+tag+'.jpg')).exists():make(p,dest/(k+'-'+tag+'.jpg'))
