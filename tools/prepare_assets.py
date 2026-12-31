from pathlib import Path
import json, struct
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont
root=Path(__file__).resolve().parents[1]
glb=Path(r'Private\character_work\outfit_pink\wendingban14_pink_nurse.glb').read_bytes()
n=struct.unpack_from('<I',glb,12)[0]
g=json.loads(glb[20:20+n])
for im in g['images']:
 v=g['bufferViews'][im['bufferView']]
 a=28+n+v.get('byteOffset',0)
 (root/'Assets'/'Textures'/(im['name'].replace(' | ','_')+'.png')).write_bytes(glb[a:a+v['byteLength']])
print([(m['name'],m.get('pbrMetallicRoughness',{}).get('baseColorFactor'))for m in g['materials']])
font=TTFont(Path.home()/'AppData/Local/Microsoft/Windows/Fonts/NotoSansSC-VariableFont_wght.ttf')
print([font['name'].getDebugName(i) for i in [0,13,14]])
instantiateVariableFont(font,{'wght':550},inplace=True)
font.save(root/'Assets'/'Fonts'/'NotoSansSC.ttf')