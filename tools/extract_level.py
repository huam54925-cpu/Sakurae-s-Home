"""Extract the supplied static Level 4 environment in glTF coordinates.
One record per retained primitive. The Unity side converts handedness and UVs.
"""
import json, struct, sys
from pathlib import Path
import numpy as np

root = Path(__file__).resolve().parents[1]
src = Path(sys.argv[1]) if len(sys.argv)>1 else Path.home()/"Downloads/level-4-miside.zip"
out = root / "Source/Level"
texdir = root / "Assets/Level"
out.mkdir(parents=True,exist_ok=True)
texdir.mkdir(parents=True,exist_ok=True)
original = src.suffix.lower()=='.zip'
if original:
    import io, zipfile
    from urllib.parse import unquote
    with zipfile.ZipFile(src) as z:
        sub=zipfile.ZipFile(io.BytesIO(z.read("source/level 4 by ghost73.zip")))
    doc=json.loads(sub.read("level 4.gltf"))
    buf=memoryview(sub.read("level 4.bin"))
    imgs=out/"textures"
    imgs.mkdir(exist_ok=True)
    for i,im in enumerate(doc['images']):
        assert im['mimeType']=="image/png"
        bits=sub.read(unquote(im['uri']))
        path=imgs/f'orig_{i:03d}.png'
        if not path.exists() or path.read_bytes()!=bits:path.write_bytes(bits)
    sub.close()
else:
    raw = src.read_bytes()
    magic, version, size, length, kind = struct.unpack_from('<4sIII4s',raw)
    assert (magic,version,size,kind)==(b'glTF',2,len(raw),b'JSON')
    doc = json.loads(raw[20:20+length])
    nbytes,kind = struct.unpack_from('<I4s',raw,20+length)
    assert kind==b'BIN\x00'
    buf = memoryview(raw)[28+length:28+length+nbytes]
nodes = doc['nodes']

def get(i):
    a=doc['accessors'][i]
    assert 'sparse' not in a and not a.get('normalized')
    v=doc['bufferViews'][a['bufferView']]
    dtype=np.dtype({5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']])
    width={'VEC3':3,'VEC2':2,'SCALAR':1,'VEC4':4,'MAT4':16}[a['type']]
    stride=v.get("byteStride",width*dtype.itemsize)
    offset=v.get('byteOffset',0)+a.get('byteOffset',0)
    return np.ndarray((a['count'],width),dtype,buf,offset,(stride,dtype.itemsize))

def local(n):
    if 'matrix' in n:
        return np.array(n['matrix']).reshape(4,4).T
    q=np.array(n.get('rotation',[0.,0.,0.,1.]))
    x,y,z,w=q/np.linalg.norm(q)
    a=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],
                [2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],
                [2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
    mat=np.eye(4)
    mat[:3,:3]=a*np.asarray(n.get('scale',[1.,1.,1.]))
    mat[:3,3]=n.get('translation',[0.,0.,0.])
    return mat

world={}
parents={}
def visit(i,parent):
    parents[i]=parent
    world[i] = (np.eye(4) if parent is None else world[parent]) @ local(nodes[i])
    for k in nodes[i].get('children',[]):visit(k,i)
for i in doc['scenes'][doc.get('scene',0)]['nodes']:visit(i,None)
skins=[]
for skin in doc.get("skins",[]):
    inv=get(skin["inverseBindMatrices"]).reshape(-1,4,4).transpose(0,2,1)
    skins.append(np.array([world[j] for j in skin["joints"]]) @ inv)

def label(i):
    # Sketchfab stores adjacent empty name markers for the skinned primitives.
    n=nodes[i]
    if original:return n['name']
    j=parents[i]
    if 'skin' in n or nodes[j]['name']=='GLTF_created_0':
        j=i-1
        while j>=0 and 'mesh' in nodes[j]:j-=1
    return nodes[j]['name']

def texture(ref):
    if ref is None:return ""
    assert ref.get("texCoord",0)==0
    imgid=doc['textures'][ref['index']]['source']
    if original:return f'Assets/Level/orig_{imgid:03d}.png'
    img=doc["images"][imgid]
    ext={"image/png":"png","image/jpeg":"jpg"}[img["mimeType"]]
    name=texdir/f"tex_{imgid:03d}.{ext}"
    v=doc["bufferViews"][img['bufferView']]
    offset=v.get("byteOffset",0)
    b=buf[offset:offset+v['byteLength']]
    if not name.exists() or name.read_bytes()!=b:name.write_bytes(b)
    return name.relative_to(root).as_posix()

materials=[]
for mat in doc['materials']:
    pbr=mat.get("pbrMetallicRoughness",{})
    materials.append(dict(name=mat["name"],color=pbr.get('baseColorFactor',[1,1,1,1]),
                          texture=texture(pbr.get("baseColorTexture")),alphaMode=mat.get("alphaMode","OPAQUE"),
                          alphaCutoff=mat.get("alphaCutoff",0.5),doubleSided=mat.get('doubleSided',False),
                          emissive=mat.get("emissiveFactor",[0,0,0]),emissiveTexture=texture(mat.get("emissiveTexture"))))
items=[]
omitted=[]
with (out/'level.bin').open("wb") as f:
    f.write(struct.pack("<i",0))
    for i,n in enumerate(nodes):
        if i not in world or "mesh" not in n:continue
        name=label(i)
        if name.lower().startswith(('chibianita','secretmita')):
            omitted.append(dict(node=i,name=name))
            continue
        for p in doc['meshes'][n['mesh']]['primitives']:
            assert p.get('mode',4)==4
            att=p['attributes']
            xyz=get(att['POSITION'])
            normal=get(att['NORMAL'])
            uv=get(att['TEXCOORD_0'])
            inds=get(p['indices']).astype('<i4').reshape(-1)
            assert len(inds)%3==0 and inds.min()>=0 and inds.max()<len(xyz)
            if 'skin' in n:
                joints=get(att['JOINTS_0'])
                weights=get(att['WEIGHTS_0']).astype(float)
                assert np.all(weights.sum(1)>0)
                weights/=weights.sum(1,keepdims=True)
                matrices=skins[n["skin"]]
                mat=np.einsum("vj,vjkl->vkl",weights,matrices[joints])
                rot=mat[:,:3,:3]
                xyz=np.einsum("vij,vj->vi",rot,xyz)+mat[:,:3,3]
                normal=np.einsum("vji,vj->vi",np.linalg.inv(rot),normal)
            else:
                m=world[i]
                xyz=xyz@m[:3,:3].T+m[:3,3]
                normal=normal@np.linalg.inv(m[:3,:3])
            normal/=np.maximum(np.linalg.norm(normal,axis=1,keepdims=True),1.e-12)
            packed=np.column_stack((xyz,normal,uv)).astype('<f4')
            assert np.isfinite(packed).all()
            items.append(dict(name=name,node=i,material=p['material'],min=packed[:,:3].min(0).tolist(),
                              max=packed[:,:3].max(0).tolist(),vertices=len(xyz),indices=len(inds)))
            f.write(struct.pack("<4i",len(xyz),len(inds),p["material"],i))
            f.write(packed.tobytes())
            f.write(inds.tobytes())
    f.seek(0)
    f.write(struct.pack("<i",len(items)))
info=dict(meshes=items,materials=materials,source=doc['asset'].get('extras',{}),omitted=omitted)
(out/"info.json").write_text(json.dumps(info,ensure_ascii=False,indent=2),encoding="utf8")
print("Extracted",len(items),"records,",sum(x['vertices'] for x in items),"vertices,",sum(x['indices'] for x in items)//3,"triangles,",len(materials),"materials.")
print("Excluded",omitted)

if original:
    textures=set()
    for rec in items:
        a,b=rec['min'],rec['max']
        # Actual apartment, both adjoining doorways, and original exterior window cards
        if (a[0] < 4.34 and b[0] > -10.7 and a[2] < 6.3 and b[2] > -4.7):
            mat=materials[rec['material']]
            for key in ('texture','emissiveTexture'):
                if mat[key]:textures.add(Path(mat[key]).name)
    for img in sorted(textures):
        data=(imgs/img).read_bytes()
        dst=texdir/img
        if not dst.exists() or dst.read_bytes()!=data:dst.write_bytes(data)
    print("Copied textures for hall and kitchen",len(textures))
