import bpy,os
for ext in ['glb','fbx']:
 bpy.ops.wm.read_factory_settings(use_empty=True)
 if ext=='glb':bpy.ops.import_scene.gltf(filepath=os.path.abspath('Elmin_Tee.glb'))
 else:bpy.ops.import_scene.fbx(filepath=os.path.abspath('../../Unity/Assets/KnightVsArcher/Art/Elmin/Elmin_Tee.fbx'),use_image_search=False)
 for o in bpy.context.scene.objects:
  if o.type=='MESH':
   print(ext,o.dimensions[:],list(o.data.uv_layers.keys()),[(m.name,[n.image.size[:] for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image]) for m in o.data.materials])

