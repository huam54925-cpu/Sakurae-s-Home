"""Import the original VRoid summer and winter outfits for the house.

Run python tools/import_seasonal.py [VRM_directory] before recreating the scene.
The VRMs retain the original rig, expression clips, colliders and spring chains.
Only the distinct PNGs that are needed in the Android player are extracted.
"""
import hashlib
import json
from pathlib import Path
import struct
import sys

SOURCE = Path(r"Private\character_work\SakuraVRM\dist")
TARGET = Path(__file__).resolve().parents[1] / "Assets" / "Models" / "House"
MODELS = {
    "Summer": ("YingHui VRoid Rebuildsexysummer.vrm", 16, 6),
    "Winter": ("YingHui VRoid_wintersweater.vrm", 22, 5),
}


def require(valid, message):
    if not valid:
        raise ValueError(message)


def collect(folder, key):
    filename, spring_count, body_count = MODELS[key]
    vrm = (folder / filename).read_bytes()
    magic, version, size, length, mark = struct.unpack_from("<4sIII4s", vrm)
    require((magic, version, size, mark) == (b"glTF", 2, len(vrm), b"JSON"), filename)
    gltf = json.loads(vrm[20:20 + length])
    chunk, mark = struct.unpack_from("<I4s", vrm, 20 + length)
    data = memoryview(vrm)[28 + length:]
    require(mark == b"BIN\0" and chunk == len(data), "Invalid binary chunk")
    ext = gltf["extensions"]
    require(len(ext["VRMC_vrm"]["humanoid"]["humanBones"]) == 54, "Humanoid rig")
    require(len(ext["VRMC_springBone"]["springs"]) == spring_count, "Spring rig")
    meshes = gltf["meshes"]
    require([len(m["primitives"]) for m in meshes] == [8, body_count, 1], "Material count")
    require(len(meshes[0]["extras"]["targetNames"]) == 57, "Expression count")
    mats = gltf["materials"]
    require([p["material"] for m in meshes for p in m["primitives"]] == list(range(len(mats))),
            "Face, clothing or hair order changed")
    expected = [0, 3, 4, 5, 7, 8, 9, 10, 11, *range(13, 13 + body_count)]
    require([m["pbrMetallicRoughness"]["baseColorTexture"]["index"] for m in mats] == expected,
            "Color atlas layout changed")
    require([mats[i]["normalTexture"]["index"] for i in (3, 8, -1)] == [6, 12, expected[-1] + 2],
            "Normal map layout changed")
    result = {TARGET / filename: vrm}
    for slot in [*expected, 6, 12, expected[-1] + 2]:
        image = gltf["images"][gltf["textures"][slot]["source"]]
        view = gltf["bufferViews"][image["bufferView"]]
        offset = view.get("byteOffset", 0)
        blob = data[offset:offset + view["byteLength"]]
        require(blob[:8] == b"\x89PNG\r\n\x1a\n", "Expected PNG")
        # The winter body has one fewer material, shifting the hair and normal slots.
        if slot <= 10 or slot == 12 or slot >= expected[-1]:
            common = slot if slot <= 12 else 18 + slot - expected[-1]
            ref = TARGET / f"Common02_{common}.png"
            require(ref.read_bytes() == blob, f"Shared atlas mismatch: {ref}")
        else:
            # Necklace and skirt are the same exports in both models.
            prefix = "Summer" if slot in (15, 16) else key
            result[TARGET / f"{prefix}_{slot}.png"] = blob
    print(key, "sha256", hashlib.sha256(vrm).hexdigest(), "springs", spring_count)
    return result


if __name__ == "__main__":
    directory = Path(sys.argv[1]) if len(sys.argv) > 1 else SOURCE
    files = {}
    for outfit in MODELS:
        for destination, content in collect(directory, outfit).items():
            require(files.setdefault(destination, content) == content, "Shared clothing changed")
    for destination, content in files.items():
        if not destination.exists() or destination.read_bytes() != content:
            destination.write_bytes(content)
        require(destination.read_bytes() == content, f"Copy failed: {destination}")
    print("Verified", len(files), "VRMs and unique atlases")
