"""Blender 4.2: bake the room from all sides for mobile orbit view.
Run with blender -b --factory-startup -P tools/export_room.py.
"""
import bpy, bmesh, numpy as np, math
from pathlib import Path
from mathutils import Vector
root = Path(__file__).resolve().parents[1]
bpy.ops.wm.open_mainfile(filepath=str(root/'Source/Home.blend'),load_ui=False)
s=bpy.context.scene
# Reuse the room builder's object factories and palette without regenerating its scene.
source=(root/'tools/build_room.py').read_text(encoding='utf8')
M={m.name:m for m in bpy.data.materials}
from math import pi, sin, cos, radians
exec(source[source.index('def col('):source.index('# Floor,')])
# Finish all four walls of the existing set. Floor planks extend under the original camera.
box('Underfloor',(0,-1.4,-.082),(6.22,7.95,.12),'A57055')
for j in range(16,25):
 for k in range(4):
  box('Maple',(k*1.76-2.99+(j%2)*.87,2.23-j*.313,-.031),(1.758,.311,.06),['E5BA93','EEC5A0','E7B98F'][(j*3+k)%3],.003)
box('Ceiling',(0,-1.4,3.43),(6.2,7.9,.1),'FFEDDC')
for side in [-1,0,1]:
 # Local coordinates along the wall, inward from the wall plane.
 def panel(name,x,y,z,w,d,h,color,r=0):
  p=(side*(2.94-y),-1.42+side*x,z) if side else (-x,-5.17+y,z)
  return box(name,p,(w,d,h),color,r,(0,0,side*90 if side else 0))
 w=7.75 if side else 5.95
 panel('Wall',0,0,1.7,w,.12,3.46,'F7DFBF')
 panel('Wainscot',0,.074,.35,w,.04,.70,'91B6AC')
 for j in range(-int(w/.4),int(w/.4)+1):
  panel('Picket',j*.2,.101,.36,.019,.024,.688,'B8CFB9',.004)
  panel('Wallpaper',j*.2,.061,1.993,.047,.003,2.55,'F6D7B3')
 for z,h in [(.06,.12),(.701,.072),(3.27,.12)]:panel('Molding',0,.104,z,w,.063,h,'F0DAB1',.008)
 for j in range(3):
  x=(j-1)*.90+(.65*side)
  z=1.69+(.12 if j==1 else 0)
  panel('Frame',x,.10,z,.635,.072,.86,oak,.014)
  panel('Mat board',x,.142,z,.589,.017,.82,ivory)
  panel('Paper',x,.158,z,.497,.019,.72,['F5C698','A6C6BF','E9A9A0'][j])
  for k in range(3):
   panel('Print',x-.122+k*.122,.173,z-.135+k*.071,.077,.019,.31+.067*k, [ivory,'D88263','638778'][(j+k)%3],.009)
 panel('Ledge',0,.20,1.075,2.95,.30,.055,'D69B67',.014)
 for k in range(8):
  h=.205+.055*math.sin(k*2)
  panel('Books',-.68+k*.067,.223,1.102+h*.5,.064,.164,h,[sage,rose,ivory,brass][k%4],.005)
# Soft bounce compensates for closing the previously open set.
light('AREA',(0,-1.4,3.28),212,'FFF0E5',4,(0,.1,.65))
light('AREA',(0,-3.24,2.9),132,'FFEAD5',3,(0,-4.5,.8))
bpy.ops.object.select_all(action='DESELECT')
pool=[o for o in s.objects if o.type in ('MESH','CURVE')]
# Normalize dimensions before refining the broad surfaces.
for o in pool:o.select_set(True)
bpy.context.view_layer.objects.active=pool[0]
bpy.ops.object.convert(target='MESH')
for o in list(bpy.context.selected_objects):
 if max(o.dimensions)<.45 or o.name.startswith(('Maple','Molding','Picket','Batten','Wallpaper','Linen stripe','Woven')) or o.name.startswith(('Gathered','Sky','Cloud','Tree outside','String')):continue
 me=o.data; bm=bmesh.new();bm.from_mesh(me)
 scale=o.matrix_world.to_3x3()
 # Split long axes independently to avoid dense strips at beveled edges.
 for step in [.98,.47,.21]:
  edges=[e for e in bm.edges if (scale@(e.verts[0].co-e.verts[1].co)).length>step]
  if edges:bmesh.ops.subdivide_edges(bm,edges=edges,cuts=1,use_grid_fill=True)
 bm.to_mesh(me);bm.free();me.update()
bpy.ops.object.join()
o=bpy.context.object
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
me=o.data; o.name=me.name='Sunroom360'
print('Bake mesh',len(me.vertices),len(me.loop_triangles),flush=True)
# Flat large surfaces should not average their normals with the wall behind them.
lay=me.color_attributes.new(name='Daylight',type='FLOAT_COLOR',domain='CORNER')
me.color_attributes.active_color=lay
me.color_attributes.render_color_index=0
# Bound ambient occlusion to avoid black edges where the plaster and planks meet.
from mathutils.bvhtree import BVHTree
tree=BVHTree.FromObject(o,bpy.context.evaluated_depsgraph_get())
cols=np.array([m.diffuse_color[:] for m in me.materials])
em=np.array([float(':' in m.name) for m in me.materials])
mat=np.repeat([p.material_index for p in me.polygons],[p.loop_total for p in me.polygons])
a=cols[mat].copy()
idx=np.array([l.vertex_index for l in me.loops])
v=np.array([v.co[:] for v in me.vertices])
n=np.array([v.normal[:] for v in me.vertices])
p=v+n*.004
ao=np.zeros(len(p))
# Deterministic hemisphere samples in world coordinates.
for j in range(28):
 z=(j+.5)/14-1
 u=math.sqrt(1-z*z)
 ray=np.array([u*math.cos(j*2.39996),u*math.sin(j*2.39996),z])
 w=n@ray
 for k in np.flatnonzero(w>.05):
  dist=tree.ray_cast(p[k],ray,.47)[3]
  if dist is not None:ao[k]+=w[k]*(1-dist/.47)**1.5
occlusion=np.clip(1-.078*ao,.56,1.)
a[:,:3]*=occlusion[idx,None]
a[:,3]=em[mat]
lay.data.foreach_set('color',a.astype('f').ravel())
me.materials.clear()
for p in me.polygons:p.material_index=0
while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Room/Sunroom360.fbx'),use_selection=True,object_types={'MESH'},colors_type='SRGB',bake_anim=False,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y')
