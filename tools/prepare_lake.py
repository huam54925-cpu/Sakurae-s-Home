"""Bake EdwinRC's supplied Low Poly Lake Scene glTF to compact vertex-colour batches.
Usage: python tools/prepare_lake.py [file.glb]  (numpy and Pillow required).
All coordinates after conversion are in Unity's world basis.
"""
from pathlib import Path
import json, struct, sys
from io import BytesIO
import numpy as np
from PIL import Image

root=Path(__file__).resolve().parents[1]
source=Path(sys.argv[1]) if len(sys.argv)>1 else Path.home()/"Downloads/low_poly_lake_scene.glb"
output=root/"Source/Lake"
output.mkdir(exist_ok=True,parents=True)
a=source.read_bytes()
end=20+struct.unpack("<I",a[12:16])[0]
g=json.loads(a[20:end])
b=memoryview(a)[end+8:]
credits=g["asset"]["extras"]
assert credits["title"]=="Low Poly Lake Scene" and len(g["meshes"])==51
v=g['bufferViews'][g['images'][0]['bufferView']]
image=np.asarray(Image.open(BytesIO(b[v['byteOffset']:v['byteOffset']+v['byteLength']])).convert("RGB"))

def acc(i):
    t=g["accessors"][i]
    o=g['bufferViews'][t['bufferView']]
    width={'VEC2':2,'VEC3':3,'SCALAR':1}[t['type']]
    assert o.get('byteStride',width*4)==width*4
    return np.frombuffer(b,dtype='<f4' if t['componentType']==5126 else '<u4',count=t['count']*width,offset=t.get('byteOffset',0)+o.get('byteOffset',0)).reshape(t['count'],-1)

def rgb(s):return list(bytes.fromhex(s))
palette={
    '000000':'745462','151515':'513347','21618c':'d35f8b','2c3e50':'704762','424242':'674356',
    '4e342e':'84545e','5d4037':'98625e','616161':'886a6e','689f38':'7eb39c','6d4c41':'92595a',
    '6e2c00':'a06255','757575':'a48a8e','78281f':'a74362','795548':'b0796c','7e5109':'9c515c',
    '8d6e63':'c08978','9e9e9e':'b89193','a1887f':'d59c86','b9770e':'cf6c81','bcaaa4':'e8b79d',
    'd35400':'ec82a9','dc7633':'ffb2c9','e0e0e0':'f9dad5','e59866':'f9b7a3','edbb99':'f8cda8',
    'eeeeee':'fff2dc','f57c00':'f697ac','fafafa':'fff2e5','fbc02d':'acc8a4','ffca28':'ffb34a',
    'ffcc80':'f1c89a','ffeb3b':'ffef97'
}
batches={key:[] for key in ['Porch','Orchard','Slope','Pier','Ducklings','Hills','Lake','Sky']}
def emit(key,p,n,t,c):
    used,indices=np.unique(t.reshape(-1),return_inverse=True)
    if len(used)==0:return
    columns=np.zeros(len(used),dtype=[("xyz","<f4",3),("normal","<f4",3),("color","u1",4)])
    columns["xyz"]=p[used]
    columns["normal"]=n[used]
    columns["color"][:,:3]=np.clip(np.broadcast_to(c,p.shape)[used],0,255)
    columns["color"][:,3]=255
    batches[key].append((columns,indices.reshape(-1)))

def visit(ix,T):
    obj=g['nodes'][ix]
    assert not any(k in obj for k in ['rotation','scale','translation'])
    T=T@np.array(obj.get("matrix",np.eye(4))).reshape(4,4).T
    for child in obj.get('children',[]):visit(child,T)
    if 'mesh' not in obj:return
    i=obj['mesh']
    # The opaque water replaces the underwater cutaway, seagrass and fish.
    if 6<=i<=14 or i in (16,19,47):return
    primitive=g['meshes'][i]['primitives'][0]
    attrs=primitive['attributes']
    p=acc(attrs['POSITION'])@T[:3,:3].T+T[:3,3]
    n=acc(attrs['NORMAL'])@np.linalg.inv(T[:3,:3])
    t=acc(primitive['indices']).reshape(-1,3)[:,[0,2,1]]
    if 'TEXCOORD_0' in attrs:
        u,v=(np.mod(acc(attrs['TEXCOORD_0']),1)*image.shape[1::-1]).astype(int).T
        values,indices=np.unique(image[v,u],axis=0,return_inverse=True)
        swatches=palette.copy()
        if i in (3,22,25,31):swatches.update({'dc7633':'a5d1b3','d35400':'83bba5'})
        if i in (23,28,30):swatches.update({'dc7633':'ffd0c6','d35400':'ffb3b8'})
        c=np.array([rgb(swatches[bytes(color).hex()]) for color in values])[indices.ravel()]
    else:
        c=np.tile(rgb('85ac8b' if i==15 else '554457' if i<36 else 'a58390'),(len(p),1))
    x,y,z=p.T
    section='Orchard' if i in (0,3,4,5,15,41,42,43,44,46,48) or 20<=i<=31 else 'Porch'
    if i in (3,21,22,23,25,26,27):section='Slope'
    if i==50:
        section='Pier'
        # Raise the lower boardwalk flush with the porch. The four original stair
        # treads stay underneath an inset connecting run, out of the play surface.
        y+=(2.55-1.977)*np.clip((z+.17)/.16,0,1)
        select=(z>-.96)&(z<-.04)&(x>-1.86)&(x<.58)
        y[select]=np.minimum(y[select],2.485)
        # Subtle variation between the sun-bleached planks.
        c=c*(1+.022*np.sin(x[:,None]*19))
    if i==39:
        y+=.573
        z+=.31
    if i==36:
        section="Ducklings"
        x+=3.66
        z-=.5
    # Widen the dry part of the deck, leaving the cabin, plants and seating rigid.
    stretch=(z<-1.44)&(z>-3.58)
    z-=2.56*np.clip((-1.44-z)/2.14,0,1)
    n[stretch,2]/=1+2.56/2.14
    p[:,0]+=.6
    p[:,1]-=2.55
    p[:,2]=-z-3.74
    n[:,2]*=-1
    n/=np.maximum(1e-7,np.linalg.norm(n,axis=1)[:,None])
    t=t[p[t,1].max(axis=1)>-1.74]
    if i==50:
        # Keep the working part of the original pier level within a millimetre.
        y[(abs(y)<.014)&(np.abs(x)<3.2)]=0
        lip=(y>.005)&(y<.055)&(abs(x)<2.90)&(z<2.38)
        y[lip]=.003
    emit(section,p,n,t,c)

visit(0,np.eye(4))

def plank(x0,x1,z0,z1,y0,y1,color):
    corners=np.array([[x,y,z] for x in (x0,x1) for y in (y0,y1) for z in (z0,z1)])
    for face,normal in [([2,3,7,6],[0,1,0]),([0,2,6,4],[0,0,-1]),([1,5,7,3],[0,0,1]),([0,1,3,2],[-1,0,0]),([4,6,7,5],[1,0,0])]:
        emit('Pier',corners[face],np.tile(normal,(4,1)),np.array([[0,1,2],[2,3,0]]),rgb(color))
for i in range(5):
    start=-3.83+.226*i
    plank(-1.127,1.036,start,start+.223,-.096,.001,'e4af94' if i%2 else 'd39e86')
# A narrow inset backs the old planks so gaps still read as dark seams.
plank(-1.06,.99,-7.53,-2.42,-.136,-.007,'ad7667')
plank(-3.35,3.2,-2.52,2.87,-.100,-.007,'b67e6e')

# Distant layers of low-poly hills conceal the edge of the original diorama.
rng=np.random.default_rng(2207)
for radius,height,paint in [(19,1.45,'94b7ad'),(26,2.1,'aaa9bd'),(33,3.6,'c9b2ce')]:
    count=96
    theta=np.arange(count)*2*np.pi/count
    ridge=height+.53*np.cos(theta*9+radius)+.42*np.sin(theta*5)+rng.uniform(-.34,.34,count)
    def ring(r,h):
        return np.column_stack((r*np.cos(theta),np.broadcast_to(h,count),r*np.sin(theta)))
    v=np.concatenate([ring(radius-2.65,-1.70),ring(radius-.86,ridge*.52-.43),ring(radius,ridge)])
    for j in range(2*count):
        k=(j+1)%count+(j//count)*count
        for face in ([k,j,j+count],[k,j+count,k+count]):
            p=v[face]
            normal=np.cross(p[1]-p[0],p[2]-p[0])
            if normal[1]<0:normal*=-1
            emit("Hills",p,np.tile(normal/np.linalg.norm(normal),(3,1)),np.array([[0,1,2]]),rgb(paint))
# One continuous, rippled lake with a faceted surface.
grid=59
xx,zz=np.meshgrid(np.linspace(-32,32,grid),np.linspace(-32,32,grid))
p=np.column_stack([xx.ravel(),np.full(grid*grid,-1.568),zz.ravel()])
p[:,(0,2)]+=rng.uniform(-.25,.25,(len(p),2))
t=[]
for j in range(grid-1):
    for k in range(grid-1):
        a=j*grid+k
        t.extend([[a,a+grid,a+1],[a+1,a+grid,a+grid+1]])
emit('Lake',p,np.tile([0,1,0],(len(p),1)),np.array(t),rgb('80bcc6'))
corners=np.array([[x,y,z] for x in (-1,1) for y in (-1,1) for z in (-1,1)])
faces=[[2,3,7,6],[0,2,6,4],[1,5,7,3],[0,1,3,2],[4,6,7,5],[0,1,5,4]]
emit('Sky',corners*18,corners/np.sqrt(3),np.array(faces)[:,[0,1,2,2,3,0]],rgb('ffffff'))

with (output/'Shore.bin').open("wb") as f:
    f.write(struct.pack("<I",len(batches)))
    for key,parts in batches.items():
        v=np.concatenate([s for s,t in parts])
        count=0
        indices=[]
        for s,t in parts:
            indices.append(t+count)
            count+=len(s)
        assert count<65536 and np.isfinite(v["xyz"]).all()
        index=np.concatenate(indices).astype("<u2")
        print(key,len(v),len(index)//3)
        f.write(struct.pack('<B',len(key))+key.encode('ascii'))
        f.write(struct.pack('<II',len(v),len(index)))
        f.write(v.tobytes()+index.tobytes())
attribution=(
    "{title}\nAuthor: {author}\nSource: {source}\nLicense: {license}\n\n".format(**credits)+
    "For PinkCompanion the original GLB landscape, cabin, wooden pier, wildlife and boat were adapted "
    "to a pastel palette. The shore deck was widened and leveled, underwater geometry was omitted, "
    "and the water, sky, lighting and distant hills were replaced or added.\n")
notice=root/'Assets/StreamingAssets/LakeCredits.txt'
if not notice.exists() or notice.read_text(encoding='utf8')!=attribution:
    notice.write_text(attribution,encoding='utf8')

