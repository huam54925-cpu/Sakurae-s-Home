"""Blender 4.2: blender -b --disable-autoexec Torii_Seasons_Scene.blend -P tools/bake_lake_gate.py
Extract just the beams, uprights, braided cord, hanging bell and paper lanterns.
The source file is never saved. LakeImport reads the baked vertex colours.
"""
from pathlib import Path
import math
import struct
import bpy
from mathutils import Matrix

out = Path(__file__).resolve().parents[1] / "Source" / "Lake" / "Gate.bin"
palette = {"Mat_Torii_Pink":"e87886", "Mat_Torii_Cap":"632d4a", "Mat_Rose_Gold":"f6ba68",
           "Mat_Rope_Cream":"efd49e", "Mat_Berry":"98435a", "Mat_Cream":"fff2dd",
           "Mat_Sakura_Silk":"ffa8be", "Mat_Stone":"96869a"}
# The lake's vertex palette is expressed in the same space as the other shore meshes.
colors = set()
vertices, indices, seen = [], [], {}
deps = bpy.context.evaluated_depsgraph_get()
transform = (Matrix.Translation((3.45, -1.75, -11.35)) @ Matrix.Rotation(math.radians(-24), 4, 'Y')
             @ Matrix.Rotation(math.radians(-90), 4, 'X'))
for source in sorted(bpy.context.scene.objects, key=lambda obj:obj.name):
    if not source.name.startswith(("Torii_", "Chochin_")) or source.type not in ("MESH","CURVE"):
        continue
    obj = source.evaluated_get(deps)
    mesh = obj.to_mesh()
    matrix = transform @ obj.matrix_world
    normal_matrix = matrix.to_3x3().inverted().transposed()
    mesh.calc_loop_triangles()
    names = [mat.name.split(".")[0] if mat else "" for mat in mesh.materials]
    for tri in mesh.loop_triangles:
        name = names[tri.material_index] if names else ""
        colors.add(name)
        lit = source.name.startswith("Chochin_Body")
        color = bytes.fromhex("ffd49a00" if lit else palette.get(name, "d4918a")+"ff")
        for index in reversed(tri.loops):
            loop = mesh.loops[index]
            position = matrix @ mesh.vertices[loop.vertex_index].co
            normal = (normal_matrix @ loop.normal).normalized()
            vertex = struct.pack("<6f", *position, *normal) + color
            if vertex not in seen:
                seen[vertex] = len(vertices)
                vertices.append(vertex)
            indices.append(seen[vertex])
    obj.to_mesh_clear()
assert 0<len(vertices)<65536 and len(indices)>1500, (len(vertices),len(indices))
with out.open("wb") as stream:
    stream.write(struct.pack("<i",1)+b"\x09PetalGate"+struct.pack("<ii",len(vertices),len(indices)))
    stream.writelines(vertices)
    stream.write(struct.pack("<%dH"%len(indices),*indices))
print("LAKE GATE",len(vertices),len(indices)//3,sorted(colors))
