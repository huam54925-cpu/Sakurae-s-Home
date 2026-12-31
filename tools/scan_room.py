from pathlib import Path
import struct,json,collections,zipfile
import numpy as np
from scipy.spatial.transform import Rotation
p=Path('Source/Bedroom.glb')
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
  m[:3,:3]=Rotation.from_quat(node.get('rotation',[0,0,0,1])).as_matrix()@np.diag(node.get('scale',[1]*3))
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
for j,a in enumerate(g['materials']):
 base=a['pbrMetallicRoughness'];idx=base.get('baseColorTexture',{}).get('index',-1)
 sz=struct.unpack_from('>II',image_bytes(idx),16) if idx>=0 else '-'
 print(j,a['name'],idx,sz,a.get('alphaMode',''),a.get('alphaCutoff',''),base.get('baseColorFactor',''),a.get('emissiveFactor',''),a.get('emissiveTexture',''))
for name,m,x,normals,uv,ind in parts: print(name,m,x.min(0).round(2),x.max(0).round(2),len(ind),uv.min().round(2),uv.max().round(2))
