"""Bake the local Atelier character into three skinned meshes with shared materials.
Run using Blender 4.2 in background mode. All changes happen in memory.
"""
from pathlib import Path
import bpy, bmesh
import numpy as np
root = Path(__file__).resolve().parents[1]
bpy.ops.wm.open_mainfile(filepath=str(root/'Source/Pink_Atelier.blend'),load_ui=False,use_scripts=False)
C=bpy.context
rig=bpy.data.objects['wendingban14_arm']
rig.animation_data_clear()
rig.data.pose_position='REST'
for pb in rig.pose.bones:
 pb.matrix_basis.identity()
 for c in pb.constraints:c.mute=True
body=bpy.data.objects['wendingban14_mesh']
cloth=next(o for o in C.scene.objects if o.name.startswith('D01 '))
objects=[o for o in C.scene.objects if o.type=='MESH' and not o.hide_render]
assert len(objects)==38
for im in bpy.data.images:
 if im.packed_file:
  key={'斜纹':'Twill','针织':'Knit','罗纹':'Rib'}[im.name.split('|')[1].strip().split(' ')[0]]
  (root/'Assets/Textures'/(key+'.png')).write_bytes(im.packed_file.data)
for ob in objects:
 if ob.data.shape_keys:
  ob.data.shape_keys.animation_data_clear()
  for k in ob.data.shape_keys.key_blocks:k.value=0
 for mod in list(ob.modifiers):
  if mod.type=='ARMATURE':continue
  if ob==cloth and mod.type=='SUBSURF':
   mod.levels=1;mod.uv_smooth='NONE';continue
  ob.modifiers.remove(mod)
 if '腿部衔接' in ob.name:
  # The mobile knit combines fibre and undercolour in a single opaque pass.
  bm=bmesh.new();bm.from_mesh(ob.data)
  bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.z<.688],context='VERTS')
  bm.to_mesh(ob.data);bm.free();ob.data.update()
# Keep the portion of the original upper arms under the sleeve caps inset.
# Apply the identical bind-space offset to every facial pose to preserve deltas.
indices={i for f in body.data.polygons if f.material_index==1 for i in f.vertices}
delta=np.zeros((len(body.data.vertices),3),'f')
for j in indices:
 x,y,z=body.data.vertices[j].co
 along=(abs(x)-.118)*.706+(1.298-z)*.708
 radial=(abs(x)-.118)*.708-(1.298-z)*.706
 if .12<abs(x)<.245 and abs(y-.006)<.075 and abs(radial)<.078 and .015<along<.116:
  t=np.clip((.116-along)/.042,0.,1.)
  f=.40*t*t*(3-2*t)
  delta[j]=(-np.sign(x)*.708*radial*f,-(y-.006)*f,-.706*radial*f)
for key in body.data.shape_keys.key_blocks:
 coords=np.empty_like(delta)
 key.data.foreach_get('co',coords.ravel());coords+=delta;key.data.foreach_set('co',coords.ravel())
body.data.update()
# Subdivide the dress once, repeating the identical operation on the three corrections.
# Put seam distance in UV2 before subdivision so it is interpolated linearly.
me=cloth.data
attr=me.attributes['Tailoring']
seam=np.empty((len(me.loops),3),'f');attr.data.foreach_get('vector',seam.ravel())
me.uv_layers.new(name='Seam').data.foreach_set('uv',np.ascontiguousarray(seam[:,:2]).ravel())
def snapshot():
 C.view_layer.update()
 mesh=cloth.evaluated_get(C.evaluated_depsgraph_get()).data
 coords=np.empty(len(mesh.vertices)*3,'f')
 mesh.vertices.foreach_get('co',coords)
 return coords
keys=cloth.data.shape_keys.key_blocks
morphs=[]
for i,k in enumerate(list(keys)[1:]):
 k.value=1;coords=snapshot();k.value=0
 morphs.append((['SleeveL','SleeveR','Stride'][i],coords))
C.view_layer.update()
deps=C.evaluated_depsgraph_get()
new=bpy.data.meshes.new_from_object(cloth.evaluated_get(deps),preserve_all_data_layers=True,depsgraph=deps)
cloth.modifiers.remove(next(m for m in cloth.modifiers if m.type=='SUBSURF'))
cloth.data=new
cloth.shape_key_add(name='Basis',from_mix=False)
for name,coords in morphs:
 k=cloth.shape_key_add(name=name,from_mix=False);k.data.foreach_set('co',coords)
# Keep portrait, eyes and warm skin as face-corner paint. All other tones are
# the Blender base colours. The material ids select lighting and textile response.
categories={'蜜桃妆':'Peach','暖肤':'Warm','樱瞳':'Iris','珍珠白发':'Pearl','细发':'Pearl','亮边':'Pearl',
 '编织发带':'Jewels','玫瑰滚边':'Jewels','甲面':'Jewels',
 '01':'Uniform','02':'Trim','03':'Trim','04':'Trim','05':'Jewels','06':'Jewels','07':'Jewels',
 '08':'Stockings','09':'Cuffs','10':'Shoes','11':'Trim','12':'Trim','13':'Jewels','14':'Cap','15':'Shoes','16':'Trim'}
materials={}
for ob in objects:
 me=ob.data
 local=[]
 idx=np.array([f.material_index for f in me.polygons],int)
 loops=np.repeat(idx,[f.loop_total for f in me.polygons])
 colors=np.ones((len(me.loops),4),'f')
 original=me.color_attributes.get('Sakura Paint')
 if original:original.data.foreach_get('color',colors.ravel())
 ids=[]
 for j,ma in enumerate(me.materials):
  tag=ma.name.split('|')[-1].strip().split(' ')[0]
  name=categories.get(tag,'Features')
  if name not in materials:materials[name]=bpy.data.materials.new('Atelier_'+name)
  if name not in local:local.append(name)
  ids.append(local.index(name))
  if name not in ('Warm','Peach','Iris') or not original:colors[loops==j]=ma.diffuse_color[:]
  if ob==body and (loops==j).any():
   print(tag,name,'sRGB mean',np.round(np.mean(colors[loops==j,:3]**(1/2.2),axis=0),3))
 colors[:,3]=1
 while me.color_attributes:me.color_attributes.remove(me.color_attributes[0])
 lay=me.color_attributes.new(name='Paint',type='BYTE_COLOR',domain='CORNER')
 lay.data.foreach_set('color',colors.ravel());me.color_attributes.active_color=lay;me.color_attributes.render_color_index=0
 me.materials.clear()
 for name in local:me.materials.append(materials[name])
 me.polygons.foreach_set('material_index',np.array(ids,'i')[idx])
 if me.uv_layers:me.uv_layers[0].name='Fabric'
 # Drop simulator masks. Normalize to four actual influences per vertex.
 for g in list(ob.vertex_groups):
  if g.name not in rig.data.bones:ob.vertex_groups.remove(g)
 for v in me.vertices:
  weights=sorted([(g.group,g.weight) for g in v.groups if g.weight>0],key=lambda p:-p[1])
  assert weights,(ob.name,v.index)
  if len(weights)>4 or abs(sum(t for _,t in weights)-1)>.0001:
   total=sum(t for _,t in weights[:4])
   for j,t in weights[4:]:ob.vertex_groups[j].remove([v.index])
   for j,t in weights[:4]:ob.vertex_groups[j].add([v.index],t/total,'REPLACE')
 me.update()
bpy.ops.object.select_all(action='DESELECT')
items=[o for o in objects if o not in [body,cloth]]
for o in items:o.select_set(True)
C.view_layer.objects.active=next(o for o in items if o.name.startswith('C01'))
bpy.ops.object.join()
extras=C.view_layer.objects.active
for o,n in [(body,'Portrait'),(cloth,'Dress'),(extras,'Finishing')]:
 o.name=o.data.name=n;o.select_set(True)
 print(n,len(o.data.vertices),len(o.data.loop_triangles),[m.name for m in o.data.materials],o.find_armature())
rig.select_set(True)
C.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Models/PinkAtelier.fbx'),use_selection=True,
 object_types={'ARMATURE','MESH'},use_mesh_modifiers=False,mesh_smooth_type='FACE',
 add_leaf_bones=False,armature_nodetype='NULL',primary_bone_axis='Y',secondary_bone_axis='X',
 bake_anim=False,colors_type='SRGB',apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y')
