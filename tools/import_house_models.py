"""Copy the four complete VRMs and their embedded PNGs for Unity texture import."""
import json
from pathlib import Path
import struct
import shutil
import sys

source = Path(sys.argv[1])
root = Path(__file__).resolve().parents[1] / 'Assets' / 'Models' / 'House'
root.mkdir(parents=True, exist_ok=True)
models = [('Blush', 'YingHui Outfit 01pink_newdress.vrm'), ('Petal','YingHui_Outfit01.vrm'),
          ('Chengyin','YingHui Outfit 01blue_change.vrm'),('Yayi','YingHui Outfit 01green_change.vrm')]
for key,filename in models:
    src = source / filename
    shutil.copyfile(src, root / filename)
    with src.open('rb') as f:
        f.seek(12)
        n, kind = struct.unpack('<I4s', f.read(8))
        assert kind == b'JSON'
        data = json.loads(f.read(n))
        f.read(8)
        base = f.tell()
        for index in (0,1,2,3,4,5,7,11):
            view = data['bufferViews'][data['images'][index]['bufferView']]
            f.seek(base + view.get('byteOffset',0))
            png = f.read(view['byteLength'])
            assert png[:4] == b'\x89PNG'
            if key == 'Petal' and index in (0,1,2,7):
                assert png == (root / f'Blush_{index}.png').read_bytes()
            elif key != 'Blush' and index in (1,2):
                assert png == (root / f'Blush_{index}.png').read_bytes()
            else:
                (root / f'{key}_{index}.png').write_bytes(png)
        print(key,filename, len(data['extensions']['VRMC_springBone']['springs']))
