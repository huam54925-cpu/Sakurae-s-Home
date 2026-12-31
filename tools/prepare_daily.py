"""Stage the user's item library and VRM. Incoming and the VRM source are read-only."""
from pathlib import Path
import shutil, struct, json, hashlib, sys
project = Path(__file__).resolve().parents[1]
source = project/'Source/Incoming'
house = project/'Assets/Models/House'
dest = project/'Assets/Daily'
model = Path(sys.argv[1]) if len(sys.argv)>1 else Path(r'Private\character_work\SakuraVRM\dist\YingHui Outfit 03take_a_bathe.vrm')
d = model.read_bytes()
length,kind = struct.unpack_from('<I4s',d,12)
assert kind==b'JSON'
g = json.loads(d[20:20+length])
assert [m['pbrMetallicRoughness']['baseColorTexture']['index'] for m in g['materials']]==[0,3,4,5,7,8,9,10,11,13]
def write(path,data):
    path.parent.mkdir(parents=True,exist_ok=True)
    if not path.exists() or path.read_bytes()!=data: path.write_bytes(data)
for index,common in [(0,0),(3,3),(4,4),(5,5),(6,6),(7,7),(8,8),(9,9),(10,10),(11,None),(12,12),(13,18),(15,20)]:
    view = g['bufferViews'][g['images'][g['textures'][index]['source']]['bufferView']]
    start = 28+length+view.get('byteOffset',0)
    data = d[start:start+view['byteLength']]
    if common is not None: assert data==(house/f"Common02_{common}.png").read_bytes()
    else: write(house/'Lake03_11.png',data)
write(house/model.name,d)
rows=[]
for path in sorted(source.glob('*/*/*')):
    if path.suffix.lower() not in ('.fbx','.mp4','.png'):continue
    raw=path.read_bytes()
    write(dest/path.relative_to(source),raw)
    rows.append(f"{hashlib.sha256(raw).hexdigest()}  {path.relative_to(source).as_posix()}")
write(project/'Audit/DailyInputs.sha256',('\n'.join(rows)+'\n').encode())
print('03 VRM plus',len(rows),'library files staged')