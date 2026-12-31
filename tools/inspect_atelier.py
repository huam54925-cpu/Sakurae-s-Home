import bpy,collections
s=bpy.context.scene
for o in s.objects:
 if o.type=='ARMATURE':print(o.name, o.matrix_world, len(o.data.bones),[(b.name,b.head_local[:],b.tail_local[:]) for b in o.data.bones if b.name.startswith(('スカ','足.','腕.'))])
 if o.type!='MESH' or o.hide_render:continue
 print(o.name,len(o.data.vertices),o.hide_get(),[m.type for m in o.modifiers],[u.name for u in o.data.uv_layers],[(a.name,a.domain) for a in o.data.color_attributes],[(m.name,n) for m,n in zip(o.data.materials,[collections.Counter(f.material_index for f in o.data.polygons)[i] for i in range(len(o.data.materials))])])
 if o.data.shape_keys:print([k.name for k in o.data.shape_keys.key_blocks],o.matrix_world)
for i in bpy.data.images:
 print(i.name,i.size[:],i.packed_file and i.packed_file.size)