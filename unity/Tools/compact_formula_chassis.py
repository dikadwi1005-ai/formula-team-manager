import bpy, pathlib, sys, json
args=sys.argv[sys.argv.index('--')+1:]; src=pathlib.Path(args[0]); dest=pathlib.Path(args[1])
for f in sorted(src.glob('*_active.glb')):
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.gltf(filepath=str(f))
 stats={}
 for obj in list(bpy.context.scene.objects):
  if obj.type!='MESH':continue
  original=len(obj.data.polygons)
  # Eliminate redundant topology in the source's tessellated body and wheel hubs;
  # retain hinge geometry intact. No change to world/pivot transforms.
  ratio=1.0 if 'flap' in obj.name else .48 if obj.name.startswith('body') else .59
  if ratio<1:
   bpy.context.view_layer.objects.active=obj
   mod=obj.modifiers.new('Silhouette preserving mesh reduction','DECIMATE');mod.decimate_type='COLLAPSE';mod.ratio=ratio
   bpy.ops.object.modifier_apply(modifier=mod.name)
  stats[obj.name]={'before':original,'after':len(obj.data.polygons)}
 bpy.ops.export_scene.gltf(filepath=str(dest/f.name),export_format='GLB',export_texcoords=False,export_normals=True,export_cameras=False,export_lights=False,export_materials='EXPORT')
 print('CHASSIS',f.name,stats,flush=True)
