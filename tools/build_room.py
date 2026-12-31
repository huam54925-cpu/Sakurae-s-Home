# Blender 4.2. An editable diorama and a perspective-baked mesh for a fixed camera.
import bpy, math, random, sys
from math import pi, sin, cos, radians, atan, tan
from mathutils import Vector
from pathlib import Path
root=Path(__file__).resolve().parents[1]
random.seed(47)
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
M={}
def col(code):
 return tuple(((int(code[i:i+2],16)/255+.055)/1.055)**2.4 for i in (0,2,4))+(1,)
def mat(c):
 if c in M:return M[c]
 m=bpy.data.materials.new(c); M[c]=m;m.use_nodes=True
 b=m.node_tree.nodes.get('Principled BSDF')
 rgb=col(c[:6])
 m.diffuse_color=rgb
 b.inputs['Base Color'].default_value=rgb
 b.inputs['Roughness'].default_value=.68
 if ':' in c:
  b.inputs['Emission Color'].default_value=rgb;b.inputs['Emission Strength'].default_value=float(c.split(':')[1])
 return m
def finish(o,c,name,rot=None):
 o.name=name;o.data.materials.append(mat(c))
 if rot:o.rotation_euler=[radians(x) for x in rot]
 return o
def box(name,p,d,c,r=0,rot=None):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object
 for v in o.data.vertices:v.co.x*=d[0];v.co.y*=d[1];v.co.z*=d[2]
 if r:
  b=o.modifiers.new('Rounded edges','BEVEL');b.width=r;b.segments=4;b.harden_normals=True
  o.modifiers.new('Normals','WEIGHTED_NORMAL')
 return finish(o,c,name,rot)
def oval(name,p,d,c,rot=None,seg=16):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=max(int(seg*.6),6),radius=1,location=p)
 o=bpy.context.object;o.scale=d
 for f in o.data.polygons:f.use_smooth=True
 return finish(o,c,name,rot)
def pot(name,p,r,h,c,r2=None,rot=None,n=28):
 bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=r if r2 is None else r2,depth=h,location=p)
 o=bpy.context.object
 for f in o.data.polygons:f.use_smooth=len(f.vertices)==4
 return finish(o,c,name,rot)
def line(name,pts,r,c,smooth=False):
 d=bpy.data.curves.new(name,'CURVE');d.dimensions='3D';d.bevel_depth=r;d.bevel_resolution=2;d.resolution_u=4
 sp=d.splines.new('BEZIER' if smooth else 'POLY')
 if smooth:
  sp.bezier_points.add(len(pts)-1)
  for a,p in zip(sp.bezier_points,pts):a.co=p;a.handle_left_type=a.handle_right_type='AUTO'
 else:
  sp.points.add(len(pts)-1)
  for a,p in zip(sp.points,pts):a.co=(*p,1)
 ob=bpy.data.objects.new(name,d);s.collection.objects.link(ob);return finish(ob,c,name)
def light(typ,p,power,color,sz,target=None):
 d=bpy.data.lights.new(typ,typ);d.energy=power;d.color=col(color)[:3]
 if typ=='AREA':d.shape='DISK';d.size=sz
 else:d.shadow_soft_size=sz
 o=bpy.data.objects.new(typ,d);s.collection.objects.link(o);o.location=p
 if target:o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
 return o
cream='FFF1D8'; ivory='FFFAE8'; oak='BB794C'; brass='C69053'; rose='DD797B';sage='89AB90';tea='A36046'
# Floor, wainscot, wallpaper and window opening
for i in range(16):
 for j in range(4):
  box('Maple',(j*1.76-2.99+(i%2)*.87,2.23-i*.313,-.031),(1.758,.311,.06),random.choice(['E5BA93','E5B68F','EABF99','EEC5A0','E7B98F']),.003)
for l,r,b,t in [(-3,.28,0,3.8),(1.76,3,0,3.8),(.28,1.76,0,.78),(.28,1.76,2.42,3.8)]:
 box('Plaster',((l+r)/2,2.42,(t+b)/2),(r-l,.14,t-b),'F7DFBF')
for i in range(-18,18):
 x=i*.15
 if x<.27 or x>1.76:box('Linen stripe',(x,2.348,1.98),(.043,.003,2.55),'F6D7B3')
box('Panel', (0,2.316,.356),(5.9,.05,.712),'91B6AC')
for i in range(-14,15):box('Batten',(i*.195,2.28,.36),(.018,.032,.69),'B8CFB9',.006)
for z,h in [(.06,.12),(.678,.063),(.726,.036)]:
 box('Trim',(0,2.268,z),(5.8,.083,h),'F0DAB1',.01)
for x in [.28,1.76,1.02]:
 box('Window jamb',(x,2.312,1.6),(.085 if x!=1.02 else .044,.16,1.74),ivory,.008)
for z in [.78,1.62,2.42]:
 box('Window bar',(1.02,2.32,z),(1.61,.14,.04 if z==1.62 else .09),ivory,.009)
box('Window sill',(1.02,2.23,.766),(1.78,.38,.075),'FFE1AF',.024)
box('Sky',(1.1,5.35,2.12),(6,.08,5),'91D5F6:1.15')
for x,z in [(1.25,2.3),(.55,1.64),(2.45,1.91)]:
 for i in range(4):oval('Cloud',(x+.15*i,5.1,z+.08*sin(i)),(.24,.08,.086+.07*sin(i)), 'FFF9ED:1.2')
for i in range(10):
 x=random.uniform(.12,2.5);z=random.uniform(.43,1.15)
 oval('Tree outside',(x,3.4+random.random(),z),(.46,.36,.5),random.choice(['8DB886:0.65','BDD47F:0.7','90C9AB:0.6']))
for x in [.24,1.805]:
 sign=1 if x<1 else -1
 for i in range(10):
  dx=i/9
  pts=[]
  for j in range(12):
   t=j/11
   w=.13+.34*(1-t)**2+.145*t**5
   pts.append((x+sign*(dx*w-.135),2.09+.036*sin(dx*4*pi)-.059*sin(t*pi),2.58-1.82*t+.026*cos(i*1.5)*t))
  line('Gathered linen',pts,.046,'E99A80' if i%3 else 'F7B09A',True)
 box('Curtain tie',(x+.01*sign,1.982,1.35),(.294,.07,.083),'F5CD77',.032)
pot('Curtain rod',(1.03,2.09,2.6),.022,2.18,brass,rot=(0,90,0))
# Furniture on left
for x in [-1.83,-.42]:
 for y in [1.26,1.87]:pot('Taper foot',(x,y,.124),.04,.23,tea,.055)
box('Settee plinth',(-1.126,1.55,.245),(1.79,.84,.166),'B4614F',.065)
box('Settee back',(-1.125,1.92,.659),(1.815,.316,.83),'D87866',.15,(-8,0,0))
for x in [-1.535,-.715]:
 box('Seat cushion',(x,1.48,.388),(.803,.786,.23),'F8A385',.107)
 box('Back cushion',(x,1.808,.743),(.79,.253,.634),'F59D81',.122,(-10,0,0))
for x in [-1.966,-.284]:
 box('Arm rest',(x,1.539,.512),(.205,.918,.576),'EB9077',.097)
for x,z,ang,c in [(-1.62,.792,12,'FDE1B0'),(-.691,.755,-16,'B6D4C2')]:
 box('Linen cushion',(x,1.56,z),(.466,.244,.46),c,.115,(-14,ang,0))
 oval('Button',(x,1.436,z),(.031,.014,.032),'F8CA83')
for i in range(7):
 a=i*2*pi/7;oval('Daisy pillow',(-1.16+.141*sin(a),1.33,.692+.14*cos(a)),(.091,.081,.107),ivory,(0,a*180/pi,0))
oval('Daisy heart',(-1.16,1.284,.692),(.112,.082,.108),'FFB444')
# Gallery and books
def frame(x,z,w,h):
 box('Oak frame',(x,2.285,z),(w,.065,h),oak,.018)
 box('Passepartout',(x,2.245,z),(w-.044,.021,h-.044),ivory,.006)
 box('Print',(x,2.232,z),(w-.117,.008,h-.117),'FFD4A6')
 oval('Sun',(x-w*.115,2.221,z+h*.15),(w*.14,.01,w*.14),'ED8053')
 for i in range(3):
  a=(i-1)*.65
  line('Wildflower',[(x,2.21,z-h*.32),(x+.15*w*sin(a),2.21,z-h*.11),(x+w*.37*sin(a),2.21,z+h*(.13 if i==2 else .01))],.007,'538E78',True)
  oval('Leaf',(x+.17*w*sin(a),2.204,z-.1*h),(.055,.009,.11 if i==2 else .076),['6AAA85','508874','357975'][i],(0,a*72,0))
frame(-1.14,1.725,.628,.797)
frame(-.512,1.637,.39,.49)
box('Floating shelf',(-.945,2.184,2.286),(1.55,.326,.071),'D69B67',.016)
for i in range(6):
 h=random.uniform(.22,.335)
 box('Books',(-1.36+.073*i,2.15,2.32+h*.5),(.069,.18,h),[sage,cream,rose,'80A4B6','E7B365','84B9A3'][i],.007)
 box('Book stripe',(-1.36+.073*i,2.056,2.385),(.067,.008,.012),ivory)
def plant(x,y,z,k):
 pot('Ceramic pot',(x,y,z+.126*k),.119*k,.252*k,'EDA478',.16*k)
 pot('Lip',(x,y,z+.237*k),.17*k,.049*k,'FFD1A2')
 pot('Soil',(x,y,z+.264*k),.146*k,.012*k,'764939')
 for i in range(13):
  a=i*2.4;d=random.uniform(.12,.33)*k;h=random.uniform(.118,.535)*k
  end=(x+d*cos(a),y+d*sin(a),z+.24*k+h)
  line('Stem',[(x,y,z+.233*k),(x+d*.38*cos(a),y+d*.38*sin(a),z+.24*k+h*.8),end],.007*k,'58886A',True)
  oval('Leaf',end,(.076*k,.034*k,.147*k),['619D76','92BD79','477E65','487E59'][i%4],(0,53,a*180/pi),12)
plant(-.592,2.115,2.323,.59)
plant(1.217,.346,0,1.35)
# Lamp and side table
for x,y in [(1.316,1.14),(1.132,1.616),(1.608,1.58)]:pot('Table legs',(x,y,.284),.033,.568,oak,.049)
pot('Side table',(1.361,1.413,.592),.432,.076,'C27E50')
pot('Top',(1.361,1.413,.636),.435,.026,'EFBC89')
for i,c in enumerate([sage,rose,cream]):
 box('Novels',(1.175,1.255,.675+i*.052),(.277,.202,.052),c,.009,(0,0,6-8*i))
oval('Lamp base',(1.495,1.49,.819),(.139,.139,.174),'E18860')
pot('Lamp neck',(1.495,1.49,1.003),.027,.25,brass)
pot('Lamp shade',(1.495,1.49,1.18),.229,.29,'FFCF82:1.2',.143,n=44)
light('POINT',(1.495,1.46,1.006),18,'FFA34D',.184)
for i in range(3):
 x=.723+.117*i
 pot('Tulip bulbs',(x,2.102,.896),.04,.177,['F6D28C','C68363','FFF3D1'][i],.049)
 line('Stalk',[(x,2.102,.933),(x+.03*i,2.102,1.106+.036*i)],.007,'5A9767')
 oval('Tulip',(x+.03*i,2.102,1.126+i*.036),(.047,.047,.066),['FC8F80','FFC34C','EA6368'][i])
# Tufted oval rug with scalloped woven edging
for i in range(52):
 t=i*2*pi/52
 oval('Scallop',(.99*cos(t),.06+.797*sin(t),.003),(.074,.077,.011),'F0C6A2',seg=12)
for i,(a,b,c) in enumerate([(1.01,.817,'FFEAC6'),(.975,.778,'C98065'),(.955,.765,'FFE9C1'),(.91,.72,'F2B696'),(.875,.685,'FFDBB3'),(.866,.676,'F8D5B4')]):
 o=pot('Woven rug',(0,.06,.0032+i*.0015),1,.005,c,n=96);o.scale.x=a;o.scale.y=b
for i in range(30):
 a=i*2*pi/30
 oval('Woven dash',(.922*cos(a),.06+.733*sin(a),.011),(.017,.017,.004),'A75646',seg=10)
# Little brass string lights
pts=[]
for i in range(61):
 x=-2.22+i*.072;z=2.783-.32*abs(sin(pi*(i+6)/35))
 pts.append((x,1.988,z))
 if i%3==0:
  line('Pendant',[(x,1.988,z),(x,1.988,z-.072)],.005,brass)
  oval('String lights',(x,1.988,z-.087),(.037,.037,.04),'FFE59B:4')
line('String',pts,.005,brass)
# Sunlight and room bounce
s.world=bpy.data.worlds.new('Skylight');s.world.use_nodes=True
s.world.node_tree.nodes['Background'].inputs[0].default_value=col('FFE6D0')
s.world.node_tree.nodes['Background'].inputs[1].default_value=.46
light('AREA',(1.046,2.235,1.78),68,'FFEFCE',1.3,(0,0,0))
light('AREA',(-1.37,-1.72,3.207),135,'FFF3EB',4,(0,1,0))
light('AREA',(2.9,-.5,2),75,'FFE1C4',2.4,(-1,1,1))
sun=light('SUN',(3,4,4),2.6,'FFDB9C',.05,(-.9,-1.6,0));sun.data.angle=.072
for o in s.objects:
 if o.name.startswith(('Sky','Cloud','Tree outside')):o.visible_shadow=False
bpy.ops.object.camera_add(location=(0,-4.4,1.36))
cam=bpy.context.object;cam.name='Home Camera';s.camera=cam
cam.rotation_euler=(Vector((0,0,.57))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.sensor_fit='VERTICAL';cam.data.sensor_height=32;cam.data.lens=32/.72
s.render.engine='CYCLES';s.cycles.samples=32;s.cycles.max_bounces=4;s.cycles.use_denoising=True
s.render.resolution_x=1568;s.render.resolution_y=2240;s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG';s.render.image_settings.color_mode='RGB'
s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast';s.view_settings.exposure=0
try:
 prefs=bpy.context.preferences.addons['cycles'].preferences;prefs.compute_device_type='OPTIX';prefs.get_devices()
 for dev in prefs.devices:dev.use=dev.type=='OPTIX'
 if any(dev.use for dev in prefs.devices):s.cycles.device='GPU'
except Exception as e:print(e)
s.render.filepath=str(root/'Assets/Room/Daylight.png')
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Source/Home.blend'))
bpy.ops.render.render(write_still=True)
# Combine geometry for one opaque draw. The light projection shader only needs positions.
bpy.ops.object.select_all(action='DESELECT')
pool=[o for o in s.objects if o.type in ('MESH','CURVE')]
for o in pool:o.select_set(True)
bpy.context.view_layer.objects.active=pool[0]
bpy.ops.object.convert(target='MESH')
bpy.ops.object.join();o=bpy.context.object
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
o.data.materials.clear();o.name='LittleHouse';o.data.name='LittleHouse'
for p in o.data.polygons:p.material_index=0
print('room triangles',len(o.data.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Room/House.fbx'),use_selection=True,object_types={'MESH'},use_mesh_modifiers=True,bake_anim=False,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y')
