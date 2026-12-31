import bpy,zipfile
from pathlib import Path
root=Path(__file__).resolve().parents[1]
with zipfile.ZipFile(Path.home()/'Downloads'/'pink-bedroom-miside.zip') as z:
 (root/'Source/Bedroom.fbx').write_bytes(z.read('source/Bedroom.fbx'))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'Source/Bedroom.fbx'),use_image_search=False)
objs=[o for o in bpy.context.scene.objects if o.type=='MESH']
print('FBX',len(objs),'meshes',sum(len(o.data.loop_triangles) for o in objs),'triangles',len(bpy.data.materials),'materials',len(bpy.data.images),'linked images')
print('Missing texture assignments',[m.name for m in bpy.data.materials if not m.use_nodes or not any(n.type=='TEX_IMAGE' for n in m.node_tree.nodes)])
