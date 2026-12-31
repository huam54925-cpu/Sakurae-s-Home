"""Import Yoga 03 and Soft 02, preserving the Unity asset GUIDs and original PNGs."""
from pathlib import Path
import argparse, json, struct, shutil
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument("folder",type=Path)
parser.add_argument("--yoga-only",action="store_true")
args=parser.parse_args()
dst=Path(__file__).resolve().parents[1]/"Assets/Models/House"
for key,model in [("Yoga","03yoga_change"),("Soft","02softshirt")]:
    yoga=key=="Yoga"
    if args.yoga_only and not yoga:
        continue
    src=args.folder/("YingHui Outfit "+model+".vrm")
    target=dst/("YingHui Outfit 02pinkyoga.vrm" if yoga else src.name)
    with src.open('rb') as f:
        f.seek(12)
        size,tag=struct.unpack("<I4s",f.read(8))
        assert tag==b"JSON"
        g=json.loads(f.read(size))
        f.read(8)
        data=f.read()
    # Two more clothing maps in Yoga 03 shift hair from 18/20 to 20/22.
    hair=20 if yoga else 18
    expected=[0,3,4,5,7,8,9,10,11,*range(13,hair+1)]
    colors=[mat["pbrMetallicRoughness"]["baseColorTexture"]["index"] for mat in g["materials"]]
    if colors!=expected or g["materials"][-1]["normalTexture"]["index"]!=hair+2:
        raise ValueError(f"Unexpected {key} material layout in {src}")
    if yoga:
        names=["Body","Shoes","Tops","Onepiece","Onepiece","Bottoms","Shoes","Onepiece","Hair"]
        if any(k not in m["name"] for k,m in zip(names,g["materials"][8:])):
            raise ValueError(f"Unexpected Yoga 03 garment order in {src}")
    writes={}
    for i in (*expected,6,12,hair+2):
        source=g["textures"][i]["source"]
        v=g["bufferViews"][g["images"][source]["bufferView"]]
        n=v.get("byteOffset",0)
        blob=data[n:n+v["byteLength"]]
        assert blob.startswith(b"\x89PNG")
        common=i<=10 or i in (12,hair,hair+2)
        slot={hair:18,hair+2:20}.get(i,i)
        path=dst/(("Common02" if common else key)+"_"+str(slot)+".png")
        if common and (path.exists() or args.yoga_only):
            if not path.exists() or path.read_bytes()!=blob:
                raise ValueError(f"Shared texture mismatch at {path} for {src}")
        else:
            writes[path]=blob
    for path,blob in writes.items():
        if not path.exists() or path.read_bytes()!=blob:
            path.write_bytes(blob)
    if not target.exists() or target.read_bytes()!=src.read_bytes():
        shutil.copyfile(src,target)
    print(key,src.name,"->",target.name,len(g["extensions"]["VRMC_springBone"]["springs"]),"springs")
