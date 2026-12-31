from pathlib import Path
import struct,json,collections,zipfile
import numpy as np
from mathutils import Quaternion
from mathutils.bvhtree import BVHTree
import bpy
root=Path(__file__).resolve().parents[1]
p=root/'Source/Bedroom.glb'
b=p.read_bytes()
n=struct.unpack_from('<I',b,12)[0]
g=json.loads(b[20:20+n]);buf=memoryview(b)[28+n:]
def get(i):
 a=g['accessors'][i];v=g['bufferViews'][a['bufferView']];d={5123:'<u2',5125:'<u4',5126:'<f4',5121:'u1'}[a['componentType']]
 k={'VEC3':3,'VEC2':2,'SCALAR':1,'VEC4':4}[a['type']]
 return np.ndarray((a['count'],k),d,buf,offset=a.get('byteOffset',0)+v.get('byteOffset',0),strides=(v.get('byteStride',k*np.dtype(d).itemsize),np.dtype(d).itemsize))
parts=[]
def traverse(j,parent):
 node=g['nodes'][j]
 if 'matrix' in node:m=np.array(node['matrix']).reshape(4,4).T
 else:
  m=np.eye(4);m[:3,3]=node.get('translation',[0,0,0])
  m[:3,:3]=np.array(Quaternion(np.roll(node.get('rotation',[0,0,0,1]),1)).to_matrix())@np.diag(node.get('scale',[1]*3))
 w=parent@m
 if 'mesh' in node:
  for prim in g['meshes'][node['mesh']]['primitives']:
   att=prim['attributes']
   x=get(att['POSITION'])@w[:3,:3].T+w[:3,3]
   normals=get(att['NORMAL'])@np.linalg.inv(w[:3,:3])
   normals/=np.maximum(1.e-8,np.linalg.norm(normals,axis=1,keepdims=True))
   uv=get(att['TEXCOORD_0']) if 'TEXCOORD_0'in att else np.zeros((len(x),2))
   ind=get(prim['indices']).reshape(-1,3).astype('i')
   if np.linalg.det(w[:3,:3])<0:ind=ind[:,::-1]
   name=node['name'].split('_')[0]
   parts.append((name,prim['material'],x,normals,uv,ind))
 for child in node.get('children',[]):traverse(child,w)
for i in g['scenes'][0]['nodes']:traverse(i,np.eye(4))
def image_bytes(i):
 v=g['bufferViews'][g['images'][i]['bufferView']]
 return bytes(buf[v.get('byteOffset',0):v.get('byteOffset',0)+v['byteLength']])
# Convert the bundled GLB to a Unity mesh with per-vertex occlusion.
# The original room faces +X. Frame the bed on the right of the vanity.
dest=root/'Assets/Bedroom'
dest.mkdir(exist_ok=True)
for i in range(len(g['images'])):(dest/('%02d.png'%i)).write_bytes(image_bytes(i))
A=np.sqrt(1-.475**2)
R=np.array([[.475,0,-A],[0,1,0],[-A,0,-.475]])
groups={}
chunks=[];faces=[];count=0
for name,m,x,normals,uv,ind in parts:
 if m in (21,40):continue # view-dependent glints originally painted on planes over glass
 xyz=(x-[-1.9,0,1.5])@R.T*.255
 tex=np.column_stack((uv[:,0],1-uv[:,1]))
 nm=normals@R.T
 groups.setdefault(m,[]).append((xyz,nm,tex,ind))
 if m not in (8,10,24,26,31,39):
  chunks.append(xyz);faces.append(ind+count);count+=len(xyz)
bvh=BVHTree.FromPolygons(np.concatenate(chunks),np.concatenate(faces),all_triangles=True)
# Build low-frequency contact shading once. The movable light remains real-time.
rng=np.random.default_rng(904)
rays=rng.normal(size=(18,3));rays/=np.linalg.norm(rays,axis=1,keepdims=True)
def bake(x,n):
 ao=np.zeros(len(x))
 start=x+n*.0035
 for ray in rays:
  w=n@ray
  for k in np.flatnonzero(w>.04):
   d=bvh.ray_cast(start[k],ray,.60)[3]
   if d is not None:ao[k]+=w[k]*(1-d/.60)
 return np.maximum(.51,1-.113*ao)
with (root/'Source/BedroomMesh.bin').open('wb') as f:
 f.write(struct.pack('<i',len(groups)))
 for m,arr in sorted(groups.items()):
  mat=g['materials'][m];pbr=mat['pbrMetallicRoughness']
  idx=pbr.get('baseColorTexture',{}).get('index',-1)
  if idx>=0:idx=g['textures'][idx]['source']
  sections=[];indices=[];count=0
  for x,norm,uv,ind in arr:
   # Subdivide broad panels for soft contact light across the floor and walls.
   if m in (61,67,68,28,29,37,3,41):
    for j in range(5):
     lengths=np.linalg.norm(x[ind]-x[np.roll(ind,-1,axis=1)],axis=2)
     mask=np.max(lengths,axis=1)>.38
     if not np.any(mask):break
     a,b0,c=ind[mask].T
     edges=np.vstack((np.stack([a,b0],1),np.stack([b0,c],1),np.stack([a,c],1)))
     unique,ids=np.unique(np.sort(edges,axis=1),axis=0,return_inverse=True)
     ab,bc,ac=np.split(ids.ravel()+len(x),3)
     x,norm,uv=[np.concatenate([q,q[unique].mean(axis=1)]) for q in (x,norm,uv)]
     ind=np.concatenate([ind[~mask]]+[np.stack(u,axis=1) for u in [(a,ab,ac),(ab,b0,bc),(ac,bc,c),(ab,bc,ac)]])
   shade=bake(x,norm)
   sections.append(np.column_stack([x,norm,uv,shade]));indices.append(ind+count);count+=len(x)
  pts=np.concatenate(sections);tri=np.concatenate(indices)
  f.write(struct.pack('<5i',m,idx,int(mat.get('alphaMode')=='BLEND'),len(pts),tri.size))
  f.write(pts.astype('<f4').tobytes());f.write(tri.astype('<i4').tobytes())
  print('Bedroom',m,mat['name'],idx,len(pts),len(tri),flush=True)
print('Exported bedroom materials',len(groups))
