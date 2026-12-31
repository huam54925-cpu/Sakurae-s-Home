"""Six-step stroll with fixed stance feet. Bake on the same Blender armature and
write relative world-space rotations in Unity coordinates for mobile playback."""
import bpy, math, json
from mathutils import Vector,Quaternion
from pathlib import Path
from math import sin,cos,pi,sqrt
root=Path(__file__).resolve().parents[1]
source=r'Private\character_work\outfit_pink\wendingban14_pink_nurse.blend'
bpy.ops.wm.open_mainfile(filepath=source,load_ui=False,use_scripts=False)
s=bpy.context.scene
rig=bpy.data.objects['wendingban14_arm'];bones=rig.data.bones
rig.animation_data_clear()
for p in rig.pose.bones:
 for c in p.constraints:c.mute=True
 p.matrix_basis.identity()
s.frame_start=1;s.frame_end=121;s.render.fps=40
distance=math.hypot(.64,1.40);stride=distance/5
def as_unity(q):
 return dict(x=q.x,y=-q.z,z=q.y,w=q.w)
def smooth(t):return t*t*(3-2*t)
frames=[]
maxerr=0
for frame in range(121):
 t=frame/20;step=min(5,int(t));u=t-step
 advance=t*t*.5 if t<1 else (5-(6-t)**2*.5 if t>5 else t-.5)
 env=smooth(min(1,t*3.2,(6-t)*3.2))
 sway=.027*sin(t*pi)*env
 drop=(.022+.008*cos(2*t*pi))*env
 delta=Vector((sway,0,-drop))
 hip=rig.pose.bones['腰']
 hip.location=bones['腰'].matrix_local.to_quaternion().inverted()@delta
 hip.keyframe_insert('location',frame=frame+1)
 f=dict(d=advance/5,side=-sway,down=drop,swing=-cos(pi*t)*env)
 for k,side in enumerate(['.R','.L']):
  start=0 if step==0 else (step-1 if step%2==k else step)
  swing=step%2==k
  end=min(5,step+1) if swing else start
  foot=(start+(end-start)*smooth(u)-advance)*stride
  lift=.071*sin(pi*u)**2 if swing else 0
  names=[a+side for a in ['足','ひざ','足首']]
  a,b,c=[bones[n].head_local.copy() for n in names]
  p=a+delta; q=c+Vector((0,-foot,lift))
  direction=(q-p).normalized();d=(q-p).length
  l,m=(b-a).length,(c-b).length
  pole=Vector((0,-1,0))
  pole=(pole-pole.dot(direction)*direction).normalized()
  along=(l*l-m*m+d*d)/(2*d)
  knee=p+along*direction+sqrt(max(0,l*l-along**2))*pole
  rot=[(b-a).rotation_difference(knee-p),(c-b).rotation_difference(q-knee),Quaternion((1,0,0),.18*sin(2*pi*u)*sin(pi*u) if swing else 0)]
  if env<1:rot=[Quaternion().slerp(r,env) for r in rot]
  prev=Quaternion()
  for i,(n,r) in enumerate(zip(names,rot)):
   base=bones[n].matrix_local.to_quaternion()
   pb=rig.pose.bones[n];pb.rotation_mode='QUATERNION'
   pb.rotation_quaternion=base.inverted()@prev.inverted()@r@base
   pb.keyframe_insert('rotation_quaternion',frame=frame+1)
   f['rl'[k]+str(i)]=as_unity(r);prev=r
  if not swing:maxerr=max(maxerr,abs(min(0,l+m-d)))
 frames.append(f)
rig.animation_data.action.name='Walk_Window_6steps'
s.frame_set(1)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Source/Walk.blend'))
(root/'Assets/Data/Walk.json').write_text(json.dumps({'frames':frames},ensure_ascii=False,separators=(',',':')),encoding='utf-8')
print('Walk frames',len(frames),'stride',stride,'max planted reach error',maxerr)
