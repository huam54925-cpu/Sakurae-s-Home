"""Copy embedded PNGs verbatim. Run from project root when the Rose source changes."""
import json, struct
from pathlib import Path
out = Path("Assets/Models/House")
with next(Path("Assets/Models/VRoidRebuild2").glob("*.vrm")).open("rb") as f:
    f.seek(12)
    n, tag = struct.unpack("<II", f.read(8))
    gltf = json.loads(f.read(n))
    f.read(8)
    data = f.read()
for i in [0, 1, 2, 3, 4, 5, 7, 11]:
    desc = gltf["images"][gltf["textures"][i]["source"]]
    info = gltf["bufferViews"][desc["bufferView"]]
    at = info.get("byteOffset", 0)
    png = data[at:at+info["byteLength"]]
    assert png.startswith(b"\x89PNG")
    if i in [0, 1, 2, 4, 7]:
        assert png == (out / f"Blush_{i}.png").read_bytes(), f"shared atlas {i} changed"
    else:
        (out / f"Rose_{i}.png").write_bytes(png)
