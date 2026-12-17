# Headless Blender 3.3 script: makes a Quaternius GLB importable by Unity as Humanoid and trims it.
# Quaternius rigs parent Foot.L/Foot.R (IK targets) to the root, so Unity's Humanoid mapper rejects them.
# This re-parents each foot under its lower leg (keeping its rest transform), drops the foot/IK-pole
# keys from every clip (the feet then ride the legs), keeps only the named clips, renames them to their
# short names, optionally decimates the meshes, and exports FBX. "-" keeps no clips, "*" keeps them all.
#
#   blender -b -P Tools/fix_quaternius_feet.py -- <in.glb> <out.fbx> [Idle,Walk,Wave|-|*] [decimate ratio]
import sys
import bpy

args = sys.argv[sys.argv.index("--") + 1:]
src, dst = args[0], args[1]
keep = None if len(args) < 3 or args[2] == "*" else set(args[2].split(","))
ratio = float(args[3]) if len(args) > 3 and args[3] else 1.0

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)


ARMATURES = [o for o in bpy.data.objects if o.type == "ARMATURE"]
for arm in ARMATURES:
    if arm.animation_data:
        arm.animation_data.action = None
        for track in list(arm.animation_data.nla_tracks):
            arm.animation_data.nla_tracks.remove(track)


def short(name):
    name = name.split("|")[-1]
    for arm in ARMATURES:
        if name.endswith("_" + arm.name):
            return name[:-len(arm.name) - 1]
    return name


for action in list(bpy.data.actions):
    name = short(action.name)
    if (keep is not None and name not in keep) or name in bpy.data.actions:
        bpy.data.actions.remove(action)
    else:
        action.name = name

LOOSE = ("Foot.L", "Foot.R", "PT.L", "PT.R", "PoleTarget.L", "PoleTarget.R")
for arm in ARMATURES:
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    bones = arm.data.edit_bones
    moved = []
    for side in ("L", "R"):
        foot, leg = bones.get("Foot." + side), bones.get("LowerLeg." + side)
        if foot and leg and foot.parent != leg:
            foot.use_connect = False
            foot.parent = leg
            moved.append(foot.name)
    bpy.ops.object.mode_set(mode="OBJECT")
    for action in bpy.data.actions:
        for fc in list(action.fcurves):
            if any('pose.bones["%s"]' % b in fc.data_path for b in LOOSE):
                action.fcurves.remove(fc)
    print("[fix_quaternius_feet] %s: re-parented %s; clips %s" % (arm.name, moved, [a.name for a in bpy.data.actions]))

if ratio < 1.0:
    for mesh in [o for o in bpy.data.objects if o.type == "MESH"]:
        bpy.context.view_layer.objects.active = mesh
        mod = mesh.modifiers.new("Decimate", "DECIMATE")
        mod.ratio = ratio
        bpy.ops.object.modifier_move_to_index(modifier=mod.name, index=0)
        bpy.ops.object.modifier_apply(modifier=mod.name)

bpy.ops.export_scene.fbx(
    filepath=dst,
    object_types={"ARMATURE", "MESH"},
    add_leaf_bones=False,
    bake_anim=True,
    bake_anim_use_all_actions=True,
    bake_anim_use_nla_strips=False,
    bake_anim_simplify_factor=1.0,
    path_mode="AUTO",
)
