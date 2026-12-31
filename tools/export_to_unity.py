"""
Export wendingban14_pink_nurse.blend and 心跳云台_独立场景.blend to Unity-ready FBX files,
and dump exact bone hierarchy, rest transforms, and world-space local axis directions
for key bones so procedural C# animation in Unity uses the exact right axes.

Usage:
  blender.exe -b -noaudio --python-exit-code 1 -P export_to_unity.py -- <out_dir>
"""
import json
import os
import sys
import bpy
from mathutils import Vector

argv = sys.argv
if "--" in argv:
    out_dir = argv[argv.index("--") + 1]
else:
    out_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Models")

os.makedirs(out_dir, exist_ok=True)

CHAR_BLEND = r"Private\character_work\outfit_pink\wendingban14_pink_nurse.blend"
STAGE_BLEND = r"Private\character_work\outfit_pink\心跳云台_独立场景.blend"

KEY_BONES = [
    "全ての親", "センター", "グルーブ", "腰",
    "上半身", "上半身2", "上半身3", "首", "頭",
    "目.L", "目.R",
    "肩.L", "腕.L", "腕捩.L", "ひじ.L", "手捩.L", "手首.L",
    "肩.R", "腕.R", "腕捩.R", "ひじ.R", "手捩.R", "手首.R",
    "足.L", "ひざ.L", "足首.L",
    "足.R", "ひざ.R", "足首.R",
]

def vec_round(v):
    return [round(float(v.x), 4), round(float(v.y), 4), round(float(v.z), 4)]

def export_character():
    print(f"[EXPORT] Opening character: {CHAR_BLEND}")
    bpy.ops.wm.open_mainfile(filepath=CHAR_BLEND)

    armatures = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    print(f"[INFO] Armatures: {[a.name for a in armatures]}")
    print(f"[INFO] Meshes: {[m.name for m in meshes]}")

    bone_report = {
        "source_blend": CHAR_BLEND,
        "blender_version": bpy.app.version_string,
        "armature_name": armatures[0].name if armatures else None,
        "shape_keys": [],
        "key_bones": {},
        "all_bones": [],
    }

    if meshes:
        for m in meshes:
            if m.data.shape_keys and m.data.shape_keys.key_blocks:
                bone_report["shape_keys"].append({
                    "mesh": m.name,
                    "keys": [kb.name for kb in m.data.shape_keys.key_blocks if kb.name != "Basis"],
                })

    if armatures:
        arm = armatures[0]
        mat_world = arm.matrix_world
        rot_world = mat_world.to_3x3()
        for b in arm.data.bones:
            bone_report["all_bones"].append({
                "name": b.name,
                "parent": b.parent.name if b.parent else None,
            })
            if b.name in KEY_BONES:
                # Bone local axes in Blender world space (X=right, Y=forward(negated in front view), Z=up)
                b_rot = (rot_world @ b.matrix_local.to_3x3()).normalized()
                x_axis = b_rot @ Vector((1, 0, 0))
                y_axis = b_rot @ Vector((0, 1, 0))
                z_axis = b_rot @ Vector((0, 0, 1))
                head_w = mat_world @ b.head_local
                tail_w = mat_world @ b.tail_local
                bone_report["key_bones"][b.name] = {
                    "parent": b.parent.name if b.parent else None,
                    "head_world": vec_round(head_w),
                    "tail_world": vec_round(tail_w),
                    "local_X_in_blender_world": vec_round(x_axis),
                    "local_Y_in_blender_world": vec_round(y_axis),
                    "local_Z_in_blender_world": vec_round(z_axis),
                }

    report_path = os.path.join(out_dir, "bone_axes_report.json")
    with open(report_path, "w", encoding="utf-8") as f:
        json.dump(bone_report, f, ensure_ascii=False, indent=2)
    print(f"[INFO] Wrote bone report: {report_path}")

    # Select only Armature and Mesh objects (exclude cameras, lights, empties)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in armatures + meshes:
        obj.hide_viewport = False
        obj.hide_set(False)
        obj.select_set(True)
    if armatures:
        bpy.context.view_layer.objects.active = armatures[0]

    char_fbx = os.path.join(out_dir, "PinkNurseCharacter.fbx")
    bpy.ops.export_scene.fbx(
        filepath=char_fbx,
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        use_mesh_modifiers=False,      # keep Shape Keys intact!
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        armature_nodetype="NULL",
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        bake_anim=False,
        path_mode="COPY",
        embed_textures=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
    )
    print(f"[EXPORT] Saved character FBX: {char_fbx}")

def export_stage():
    if not os.path.exists(STAGE_BLEND):
        print(f"[WARN] Stage blend not found: {STAGE_BLEND}")
        return
    print(f"[EXPORT] Opening stage: {STAGE_BLEND}")
    bpy.ops.wm.open_mainfile(filepath=STAGE_BLEND)

    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    print(f"[INFO] Stage meshes count: {len(meshes)}")
    if not meshes:
        print("[WARN] No mesh objects in stage blend.")
        return

    bpy.ops.object.select_all(action="DESELECT")
    for obj in meshes:
        obj.hide_viewport = False
        obj.hide_set(False)
        obj.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]

    stage_fbx = os.path.join(out_dir, "HeartStage.fbx")
    bpy.ops.export_scene.fbx(
        filepath=stage_fbx,
        use_selection=True,
        object_types={"MESH"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        bake_anim=False,
        path_mode="COPY",
        embed_textures=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
    )
    print(f"[EXPORT] Saved stage FBX: {stage_fbx}")

if __name__ == "__main__":
    export_character()
    export_stage()
    print("[DONE] Export complete.")
