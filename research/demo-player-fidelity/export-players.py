"""Build local player GLBs with Blender and Plumber. Run with --background."""
import argparse
import types
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Quaternion, Vector

args = argparse.ArgumentParser()
args.add_argument("game", type=Path)
args.add_argument("--plumber", type=Path, default=Path(".tools/plumber"))
args.add_argument("--output", type=Path, default=Path("assets"))
args.add_argument("--sourceio", type=Path)
args.add_argument("--only-gear", action="store_true")
options = args.parse_args(sys.argv[sys.argv.index("--") + 1:])
sys.path.insert(0, str(options.plumber.resolve().parent))
from plumber.api import GameFileSystem, import_mdl


def mount(root):
    paths = []
    for name in ("cstrike", "hl2"):
        folder = root / name
        if folder.is_dir():
            paths.append(("DIR", str(folder)))
            paths.extend(("VPK", str(f)) for f in folder.glob("*_dir.vpk")
                         if "sound" not in f.name)
    return GameFileSystem.from_search_paths("CS:S", paths)



def shared_library(fs):
    # Load just the pinned SourceIO library, without registering a Blender UI add-on.
    folder = options.sourceio or next(Path(".tools").glob("SourceIO-*"), None)
    if not folder or not (folder / "library").is_dir():
        raise FileNotFoundError("Extract SourceIO under .tools/SourceIO-<commit> or pass --sourceio.")
    package = types.ModuleType("SourceIO")
    package.__path__ = [str(folder.resolve())]
    sys.modules["SourceIO"] = package
    # Import the newer version first to satisfy SourceIO's circular v44/v49 imports.
    from SourceIO.library.models.mdl.v49.mdl_file import MdlV49
    from SourceIO.library.models.mdl.v44.mdl_file import MdlV44
    from SourceIO.library.utils import MemoryBuffer

    contents = fs.read_file_bytes("models/player/cs_player_shared.mdl")
    library = MdlV44.from_buffer(MemoryBuffer(bytes(contents)))
    return {desc.name.lower(): (desc, frames)
            for desc, frames in zip(library.anim_descs, library.animations) if frames}


def actions(rig, clips):
    # Shared clips already face Source +X. Keep the rig origin fixed and preserve
    # authored local bone transforms without adding a second root trajectory.
    sequences = {
        "idle": "@idle_lower", "crouch": "@crouch_idle_lower",
        "jump": "@jump", "death": "@death1",
        "fire": "stand_shoot_rifle_layer", "fire_small": "stand_shoot_pistol_layer",
        "fire_low": "crouch_shoot_rifle_layer",
        "fire_knife": "stand_shoot_knifeidle_layer",
        "throw": "stand_shoot_gren_layer2", "throw_low": "crouch_shoot_gren_layer2",
    }
    for move, original in [("walk", "a_walk"), ("run", "a_run"), ("duck", "a_crouch_walk")]:
        for suffix, direction in [("", "n"), ("_back", "s"), ("_left", "w"), ("_right", "e")]:
            sequences[move + suffix] = original + direction
    for profile in ("pistol", "m4", "mp5", "awp", "m3s90", "knife", "gren", "c4", "elites",
                    "famas", "aug", "scout", "sg550", "galil", "sg552", "g3", "p90", "tmp", "ump45", "mac10", "xm1014", "m249"):
        neutral = "idle_" + profile + "_aim_neutral"
        sequences["hold_" + profile] = neutral if neutral in clips else "@idle_upper_" + profile
        for stance in ("crouch", "run", "walk"):
            name = stance + "_" + profile + "_aim_neutral"
            if name in clips:
                sequences["hold_" + profile + "_" + stance] = name

    rig.animation_data_clear()
    for old in list(bpy.data.actions):
        bpy.data.actions.remove(old)
    bind = {}
    for joint in rig.pose.bones:
        matrix = joint.bone.matrix_local
        if joint.parent:
            matrix = joint.parent.bone.matrix_local.inverted() @ matrix
        bind[joint.name] = matrix.copy()
        joint.rotation_mode = "QUATERNION"

    for label, key in sequences.items():
        if key not in clips:
            print("Unavailable sequence:", key)
            continue
        desc, samples = clips[key]
        action = bpy.data.actions.new(label)
        rig.animation_data_create().action = action
        action.use_fake_user = True
        additive = label.startswith(("fire", "throw"))
        previous = {}
        # A representative upper-body pose is enough for each carried-object class.
        hold = label.startswith("hold_")
        hands = clips.get("@idle_handpos_" + label[5:].split("_")[0]) if hold else None
        frames = [0, 1] if hold else range(desc.frame_count)
        for frame in frames:
            index = desc.frame_count // 2 if hold else frame
            for joint in rig.pose.bones:
                rest = bind[joint.name]
                # Aim-neutral clips carry the arms, but their fingers are the
                # reference pose. Source layers a separate per-weapon hand grip.
                grip = hands[1].get(joint.name) if hands else None
                data = grip if grip is not None else samples.get(joint.name)
                transform = rest
                if data is not None:
                    sample_index = 0 if grip is not None else index
                    p, q = data["pos"][sample_index], data["rot"][sample_index]
                    rotation = Quaternion((q[3], *q[:3])).normalized()
                    location = Vector(p)
                    if additive:
                        rotation = rotation @ rest.to_quaternion()
                        location += rest.translation
                    transform = Matrix.LocRotScale(location, rotation, None)
                joint.matrix_basis = rest.inverted() @ transform
                rot = joint.rotation_quaternion
                if joint.name in previous and previous[joint.name].dot(rot) < 0:
                    rot.negate()
                previous[joint.name] = rot.copy()
                for prop in ("location", "rotation_quaternion"):
                    joint.keyframe_insert(data_path=prop, frame=1 + frame * 30 / desc.fps)
        rig.animation_data.action = None
    print("Baked shared motions:", len(bpy.data.actions), sorted(a.name for a in bpy.data.actions))


def export(fs, team, skins, clips):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    path = next((f"models/player/{skin}.mdl" for skin in skins
                 if fs.file_exists(f"models/player/{skin}.mdl")), None)
    if not path:
        raise FileNotFoundError(f"Missing player model for {team} in {options.game}")
    import_mdl(fs, path, material_simple_materials=True, mdl_import_animations=False)
    bpy.context.view_layer.update()
    rig = next(obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE")
    if not any(obj.type == "MESH" for obj in bpy.context.scene.objects):
        raise RuntimeError(f"No meshes imported from {path}")
    if not bpy.data.images:
        raise RuntimeError(f"No materials resolved for {path}")
    actions(rig, clips)
    options.output.mkdir(parents=True, exist_ok=True)
    dest = options.output.resolve() / (team + ".glb")
    bpy.context.scene.render.fps = 30
    result = bpy.ops.export_scene.gltf(
        filepath=str(dest), export_format="GLB", export_yup=True,
        export_animations=True, export_animation_mode="ACTIONS",
        export_anim_single_armature=True, export_force_sampling=True, export_optimize_animation_size=True,
        export_frame_range=False, export_skins=True, export_image_format="AUTO")
    if "FINISHED" not in result:
        raise RuntimeError(f"Could not export {dest}")
    print(f"Built {dest} from {path} ({len(bpy.data.images)} images, {len(rig.data.bones)} bones)")



def props(fs):
    """Import third-person art, keeping Blender socket coordinates and embedded textures."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    directory = "models/weapons"
    profiles = {"pist": "pistol", "rif": "m4", "snip": "awp", "mach": "m4",
                "smg": "mp5", "shot": "m3s90", "eq": "gren", "knife": "knife", "c4": "c4"}
    aliases = {"glock18": "glock", "m3super90": "m3", "m249para": "m249",
               "sg552": "sg552", "fraggrenade": "hegrenade", "elite_single": "elite"}
    names = []
    for entry in fs.browse_directory(directory):
        if not entry.name.startswith("w_") or not entry.name.endswith(".mdl"):
            continue
        model = Path(entry.name).stem
        family, _, skin = model[2:].partition("_")
        if family not in profiles or skin.endswith(("_thrown", "_dropped", "_silencer")):
            continue
        if family == "eq" and not skin.endswith("grenade") and skin != "flashbang":
            continue
        if family == "c4" and skin or skin == "elite_single":
            continue
        key = model[2:] if family == "knife" else aliases.get(skin, skin or family)
        if key in names:
            continue
        path = f"{directory}/{entry.name}"
        if not fs.file_exists(path[:-4] + ".vvd"):
            continue
        old = set(bpy.data.objects)
        import_mdl(fs, path, material_simple_materials=True, mdl_import_animations=False)
        bpy.context.view_layer.update()
        added = set(bpy.data.objects) - old
        arm = next((o for o in added if o.type == "ARMATURE"), None)
        parts = [o for o in added if o.type == "MESH"]
        # CS:S world models use shared ValveBiped bone names for bone merging.
        joint = next((b for b in arm.data.bones if b.name.lower().endswith(
            ("weapon_bone", "r_hand"))), None) if arm else None
        if not joint or not parts:
            print("Skipping unbound art:", path)
            for obj in added:
                bpy.data.objects.remove(obj, do_unlink=True)
            continue
        anchor = bpy.data.objects.new("css_" + key, None)
        bpy.context.scene.collection.objects.link(anchor)
        anchor["asset"] = key
        anchor["socket"] = joint.name
        anchor["profile"] = {"elite": "elites", "m4a1": "m4", "ak47": "m4", "m3": "m3s90",
                             "g3sg1": "g3", "famas": "famas", "aug": "aug", "scout": "scout",
                             "sg550": "sg550", "galil": "galil", "sg552": "sg552", "p90": "p90",
                             "tmp": "tmp", "ump45": "ump45", "mac10": "mac10", "xm1014": "xm1014",
                             "m249": "m249"}.get(key, profiles[family])
        space = (arm.matrix_world @ joint.matrix_local).inverted()
        world_transforms = {part: part.matrix_world.copy() for part in parts}
        for part in parts:
            transform = space @ world_transforms[part]
            part.modifiers.clear()
            part.parent = anchor
            part.matrix_basis = transform
        # Keep each pistol in the authored frame of its corresponding hand.
        if key == "elite":
            import bmesh
            left_joint = arm.data.bones.get("ValveBiped.Bip01_L_Hand")
            left_anchor = bpy.data.objects.new("css_elite_left", None)
            bpy.context.scene.collection.objects.link(left_anchor)
            left_anchor["asset"] = "elite_left"
            left_anchor["socket"] = left_joint.name
            left_anchor["profile"] = "elites"
            left_space = (arm.matrix_world @ left_joint.matrix_local).inverted()
            for part in parts:
                original = part.data.copy()
                for left in (False, True):
                    obj = part.copy()
                    obj.data = original.copy()
                    bpy.context.scene.collection.objects.link(obj)
                    groups = {g.index for g in obj.vertex_groups if "L_Hand" in g.name or "flash_L" in g.name}
                    bm = bmesh.new(); bm.from_mesh(obj.data)
                    deform = bm.verts.layers.deform.active
                    if deform is None: raise RuntimeError("Elites model has no skin weights")
                    reject = [v for v in bm.verts if (sum(w for g,w in v[deform].items() if g in groups) > .5) != left]
                    bmesh.ops.delete(bm, geom=reject, context="VERTS")
                    bm.to_mesh(obj.data); bm.free()
                    obj.parent = left_anchor if left else anchor
                    obj.matrix_basis = (left_space if left else space) @ world_transforms[part]
                added.discard(part)
                bpy.data.objects.remove(part, do_unlink=True)
            anchors = [(anchor, space, "R"), (left_anchor, left_space, "L")]
        else:
            anchors = [(anchor, space, "")]
        for target, local, hand in anchors:
            suffix = ".flash_" + hand if hand else ".flash"
            effect = next((b for b in arm.data.bones if b.name.lower().endswith(suffix.lower())), None)
            if effect:
                point = bpy.data.objects.new("fx_" + key + hand, None)
                bpy.context.scene.collection.objects.link(point)
                point.parent = target
                point.location = local @ arm.matrix_world @ effect.head_local
                point["cosmeticFlash"] = True
                point["hand"] = hand.lower() or "r"
        for obj in added:
            if obj.name in bpy.data.objects and obj.type != "MESH":
                bpy.data.objects.remove(obj, do_unlink=True)
        names.append(key)
    if not names:
        raise RuntimeError("No compatible world models in the selected CS:S folder")
    planted_bomb(fs)
    views(fs)
    dest = options.output.resolve() / "gear.glb"
    result = bpy.ops.export_scene.gltf(
        filepath=str(dest), export_format="GLB", export_yup=True, export_extras=True,
        export_animations=True, export_animation_mode="ACTIONS", export_anim_single_armature=True,
        export_force_sampling=True, export_optimize_animation_size=True, export_frame_range=False,
        export_skins=True, export_image_format="AUTO")
    if "FINISHED" not in result:
        raise RuntimeError(f"Could not export {dest}")
    print("Exported GLB props:", len(names), sorted(names))


def planted_bomb(fs):
    """Keep the planted C4 model in its authored ground frame, not a hand socket."""
    path = "models/weapons/w_c4_planted.mdl"
    if not fs.file_exists(path):
        print("Planted C4 model unavailable:", path)
        return
    old = set(bpy.data.objects)
    import_mdl(fs, path, material_simple_materials=True, mdl_import_animations=False)
    bpy.context.view_layer.update()
    added = set(bpy.data.objects) - old
    anchor = bpy.data.objects.new("css_planted_c4", None)
    bpy.context.scene.collection.objects.link(anchor)
    anchor["asset"] = "planted_c4"
    depsgraph = bpy.context.evaluated_depsgraph_get()
    for obj in added:
        if obj.type != "MESH":
            continue
        mesh = bpy.data.meshes.new_from_object(obj.evaluated_get(depsgraph), depsgraph=depsgraph)
        baked = bpy.data.objects.new("planted_c4_mesh", mesh)
        bpy.context.scene.collection.objects.link(baked)
        baked.parent = anchor
        baked.matrix_basis = obj.matrix_world.copy()
    for obj in added:
        bpy.data.objects.remove(obj, do_unlink=True)


def views(fs):
    """Bake original first-person hands/weapons at their authored idle pose."""
    from SourceIO.library.models.mdl.v44.mdl_file import MdlV44
    from SourceIO.library.utils import MemoryBuffer

    families = {"pist", "rif", "snip", "mach", "smg", "shot", "eq"}
    aliases = {"glock18": "glock", "m3super90": "m3", "m249para": "m249",
               "fraggrenade": "hegrenade"}
    names = []
    for entry in fs.browse_directory("models/weapons"):
        if not entry.name.startswith("v_") or not entry.name.endswith(".mdl"):
            continue
        stem = Path(entry.name).stem[2:]
        family, _, skin = stem.partition("_")
        if family not in families and stem != "c4":
            continue
        key = aliases.get(skin, skin) if family in families else stem
        path = "models/weapons/" + entry.name
        old = set(bpy.data.objects)
        import_mdl(fs, path, material_simple_materials=True, mdl_import_animations=True)
        added = set(bpy.data.objects) - old
        rig = next((o for o in added if o.type == "ARMATURE"), None)
        idle = next((a for a in bpy.data.actions if "idle" in a.name.lower()), None)
        if not rig or not idle:
            raise RuntimeError(f"No first-person idle pose in {path}")
        rig.animation_data_create().action = idle
        bpy.context.scene.frame_set(int(idle.frame_range[0]))
        bpy.context.view_layer.update()
        anchor = bpy.data.objects.new("css_view_" + key, None)
        bpy.context.scene.collection.objects.link(anchor)
        anchor["asset"] = key
        anchor["firstPerson"] = True
        # Bake skinning so the private pack stays small. Recoil is a seekable
        # visual response to recorded shots, not reconstructed client animation.
        depsgraph = bpy.context.evaluated_depsgraph_get()
        for obj in added:
            if obj.type != "MESH":
                continue
            mesh = bpy.data.meshes.new_from_object(obj.evaluated_get(depsgraph), depsgraph=depsgraph)
            sides = (False, True) if key == "elite" else (False,)
            for left in sides:
                output = mesh.copy() if key == "elite" else mesh
                if key == "elite":
                    import bmesh
                    left_groups = set()
                    for group in obj.vertex_groups:
                        bone = rig.data.bones.get(group.name)
                        while bone:
                            if "left" in bone.name.lower():
                                left_groups.add(group.index); break
                            bone = bone.parent
                    bm = bmesh.new(); bm.from_mesh(output)
                    deform = bm.verts.layers.deform.active
                    if deform is None: raise RuntimeError("View Elites model has no skin weights")
                    reject = [v for v in bm.verts if (sum(w for g,w in v[deform].items() if g in left_groups) > .5) != left]
                    bmesh.ops.delete(bm, geom=reject, context="VERTS")
                    bm.to_mesh(output); bm.free()
                baked = bpy.data.objects.new("view_" + key + ("_left" if left else "_right"), output)
                bpy.context.scene.collection.objects.link(baked)
                baked.parent = anchor
                baked.matrix_basis = obj.matrix_world.copy()
                if key == "elite": baked["viewHand"] = "l" if left else "r"
        mdl = MdlV44.from_buffer(MemoryBuffer(bytes(fs.read_file_bytes(path))))
        # CS:S view MDLs use numbered attachments: 1 is the muzzle, 2 the ejection point.
        muzzles = [a for a in mdl.attachments if a.name.lower() in ("1", "muzzle", "muzzle_flash")
                   or key == "elite" and a.name == "2"]
        for muzzle in muzzles:
            bone = rig.pose.bones.get(mdl.bones[muzzle.parent_bone].name)
            if bone:
                point = bpy.data.objects.new("view_muzzle_" + key + "_" + muzzle.name, None)
                bpy.context.scene.collection.objects.link(point)
                point.parent = anchor
                point.location = rig.matrix_world @ bone.matrix @ Vector(muzzle.pos)
                # Imported Source bones use Blender's bone basis. Derive the
                # barrel axis from its muzzle and ejection attachments rather
                # than assuming an attachment's local X is Blender forward.
                eject_name = ("4" if muzzle.name == "2" else "3") if key == "elite" else "2"
                eject = next((a for a in mdl.attachments if a.name == eject_name), None)
                direction = Vector((1, 0, 0))
                if eject:
                    eject_bone = rig.pose.bones.get(mdl.bones[eject.parent_bone].name)
                    if eject_bone:
                        origin = rig.matrix_world @ eject_bone.matrix @ Vector(eject.pos)
                        direction = point.location - origin
                point.rotation_mode = "QUATERNION"
                point.rotation_quaternion = direction.normalized().to_track_quat("X", "Z")
                point["cosmeticFlash"] = True
                point["hand"] = "l" if key == "elite" and muzzle.name == "2" else "r"
                point["attachmentDirection"] = True
        for obj in added:
            bpy.data.objects.remove(obj, do_unlink=True)
        for action in list(bpy.data.actions):
            bpy.data.actions.remove(action)
        names.append(key)
    print("Exported first-person models:", len(names), sorted(names))
    knife_view(fs)


def knife_view(fs):
    """Keep the original knife hands rig and its slash/stab animations."""
    old = set(bpy.data.objects)
    import_mdl(fs, "models/weapons/v_knife_t.mdl", material_simple_materials=True, mdl_import_animations=True)
    added = set(bpy.data.objects) - old
    rig = next((obj for obj in added if obj.type == "ARMATURE"), None)
    if not rig:
        raise RuntimeError("The knife view model has no armature")
    names = {"@idle": "knife_idle", "@midslash1": "knife_slash_1", "@midslash2": "knife_slash_2",
             "@stab": "knife_stab", "@stab_miss": "knife_stab_miss"}
    retained = {}
    for action in list(bpy.data.actions):
        key = action.name.rsplit("/", 1)[-1]
        if key in names:
            action.name = names[key]
            action.use_fake_user = True
            retained[action.name] = action
        else:
            bpy.data.actions.remove(action)
    if len(retained) != len(names):
        raise RuntimeError(f"Missing authored knife actions: {set(names.values()) - set(retained)}")
    rig.animation_data_create().action = retained["knife_idle"]
    bpy.context.scene.frame_set(int(retained["knife_idle"].frame_range[0]))
    anchor = bpy.data.objects.new("css_view_knife_t", None)
    bpy.context.scene.collection.objects.link(anchor)
    anchor["asset"] = "knife_t"
    anchor["firstPerson"] = True
    anchor["animatedKnife"] = True
    for obj in added:
        if obj.parent not in added:
            obj.parent = anchor
    print("Exported authored knife view animations:", sorted(retained))


game = mount(options.game.resolve())
library = shared_library(game)
if not options.only_gear:
    export(game, "t", ["t_phoenix", "t_leet", "t_arctic"], library)
    export(game, "ct", ["ct_urban", "ct_sas", "ct_gign"], library)
props(game)
