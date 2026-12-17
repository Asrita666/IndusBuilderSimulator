import bpy
import bmesh
import math
import random
import os
CHAR_PATH = r"C:\IndusBuilderSimulator\Assets\Art\Character\survivor_character.glb"
PICKUP_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Pickups"
TOOL_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Tools"
ICON_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Icons"
def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def set_mat(obj, mat):
    if obj.data.materials:
        obj.data.materials[0] = mat
    else:
        obj.data.materials.append(mat)
def make_pbr_mat(name, col_a, col_b, scale, rough_min, rough_max, bump_str):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = (
        (col_a[0] + col_b[0]) * 0.5,
        (col_a[1] + col_b[1]) * 0.5,
        (col_a[2] + col_b[2]) * 0.5,
        1.0
    )
    bsdf.inputs["Roughness"].default_value = (rough_min + rough_max) * 0.5
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat
def add_capsule_limb(bm, p0, p1, r0, r1, segs=12):
    dx = p1[0] - p0[0]
    dy = p1[1] - p0[1]
    dz = p1[2] - p0[2]
    ln = math.sqrt(dx * dx + dy * dy + dz * dz)
    if ln < 1e-5:
        return
    ux, uy, uz = dx / ln, dy / ln, dz / ln
    if abs(uz) < 0.9:
        rx, ry, rz = -uy, ux, 0.0
    else:
        rx, ry, rz = 1.0, 0.0, 0.0
    rl = math.sqrt(rx * rx + ry * ry + rz * rz)
    rx, ry, rz = rx / rl, ry / rl, rz / rl
    fx = uy * rz - uz * ry
    fy = uz * rx - ux * rz
    fz = ux * ry - uy * rx
    rings = 4
    ring_verts = []
    for ir in range(rings + 1):
        t = ir / rings
        cx = p0[0] + dx * t
        cy = p0[1] + dy * t
        cz = p0[2] + dz * t
        rad = r0 + (r1 - r0) * t
        rv = []
        for s in range(segs):
            a = (s / segs) * 2.0 * math.pi
            ca = math.cos(a)
            sa = math.sin(a)
            vx = cx + (rx * ca + fx * sa) * rad
            vy = cy + (ry * ca + fy * sa) * rad
            vz = cz + (rz * ca + fz * sa) * rad
            rv.append(bm.verts.new((vx, vy, vz)))
        ring_verts.append(rv)
    for ir in range(rings):
        for s in range(segs):
            ns = (s + 1) % segs
            bm.faces.new((ring_verts[ir][s], ring_verts[ir][ns], ring_verts[ir + 1][ns], ring_verts[ir + 1][s]))
    bm.faces.new(ring_verts[0][::-1])
    bm.faces.new(ring_verts[-1])
def add_ellipsoid(bm, center, radii, subdiv=2):
    m = bmesh.new()
    bmesh.ops.create_icosphere(m, subdivisions=subdiv, radius=1.0)
    verts = []
    for v in m.verts:
        verts.append(bm.verts.new((center[0] + v.co.x * radii[0], center[1] + v.co.y * radii[1], center[2] + v.co.z * radii[2])))
    for f in m.faces:
        bm.faces.new([verts[v.index] for v in f.verts])
    m.free()
def create_obj_from_bm(name, bm, mat, smooth=True):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = smooth
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    set_mat(obj, mat)
    return obj
def build_character_objects():
    skin_mat = make_pbr_mat("SkinMat", (0.28, 0.16, 0.10, 1.0), (0.37, 0.22, 0.14, 1.0), 14.0, 0.55, 0.72, 0.15)
    hair_mat = make_pbr_mat("HairMat", (0.04, 0.03, 0.025, 1.0), (0.09, 0.07, 0.05, 1.0), 28.0, 0.78, 0.92, 0.4)
    base_cloth_mat = make_pbr_mat("BaseLoinMat", (0.18, 0.14, 0.09, 1.0), (0.26, 0.20, 0.13, 1.0), 22.0, 0.80, 0.95, 0.5)
    eye_mat = make_pbr_mat("EyeMat", (0.02, 0.02, 0.02, 1.0), (0.05, 0.04, 0.04, 1.0), 10.0, 0.15, 0.25, 0.05)
    hat_mat = make_pbr_mat("LeafHatMat", (0.16, 0.24, 0.08, 1.0), (0.34, 0.38, 0.14, 1.0), 24.0, 0.68, 0.90, 0.65)
    vest_mat = make_pbr_mat("FiberVestMat", (0.29, 0.21, 0.11, 1.0), (0.45, 0.33, 0.17, 1.0), 30.0, 0.72, 0.92, 0.70)
    wraps_mat = make_pbr_mat("ClothWrapsMat", (0.20, 0.17, 0.13, 1.0), (0.34, 0.28, 0.21, 1.0), 26.0, 0.78, 0.95, 0.55)
    sandal_mat = make_pbr_mat("SandalsMat", (0.19, 0.12, 0.06, 1.0), (0.31, 0.20, 0.10, 1.0), 24.0, 0.70, 0.88, 0.55)
    pack_mat = make_pbr_mat("BambooPackMat", (0.32, 0.27, 0.12, 1.0), (0.48, 0.40, 0.18, 1.0), 26.0, 0.55, 0.78, 0.60)
    bm_body = bmesh.new()
    add_capsule_limb(bm_body, (0.0, 0.0, 0.86), (0.0, 0.0, 1.12), 0.145, 0.132, 16)
    add_capsule_limb(bm_body, (0.0, 0.0, 1.12), (0.0, 0.0, 1.41), 0.132, 0.170, 16)
    add_ellipsoid(bm_body, (0.0, -0.015, 1.28), (0.18, 0.115, 0.14), 2)
    add_capsule_limb(bm_body, (0.0, 0.0, 1.41), (0.0, 0.0, 1.52), 0.060, 0.054, 12)
    add_ellipsoid(bm_body, (0.0, -0.01, 1.63), (0.105, 0.118, 0.125), 2)
    add_ellipsoid(bm_body, (0.0, -0.125, 1.615), (0.018, 0.028, 0.022), 1)
    for side in (-1.0, 1.0):
        add_capsule_limb(bm_body, (side * 0.105, 0.0, 0.88), (side * 0.115, -0.01, 0.48), 0.088, 0.062, 12)
        add_capsule_limb(bm_body, (side * 0.115, -0.01, 0.48), (side * 0.115, 0.01, 0.08), 0.060, 0.044, 12)
        add_ellipsoid(bm_body, (side * 0.115, -0.05, 0.042), (0.052, 0.115, 0.042), 2)
        add_capsule_limb(bm_body, (side * 0.19, 0.0, 1.37), (side * 0.25, 0.01, 1.11), 0.054, 0.043, 10)
        add_capsule_limb(bm_body, (side * 0.25, 0.01, 1.11), (side * 0.28, -0.03, 0.84), 0.042, 0.033, 10)
        add_ellipsoid(bm_body, (side * 0.285, -0.035, 0.79), (0.034, 0.040, 0.060), 1)
    body_obj = create_obj_from_bm("Survivor_Body", bm_body, skin_mat)
    bm_hair = bmesh.new()
    add_ellipsoid(bm_hair, (0.0, 0.02, 1.675), (0.112, 0.122, 0.105), 2)
    add_ellipsoid(bm_hair, (0.0, 0.06, 1.595), (0.098, 0.085, 0.075), 2)
    hair_obj = create_obj_from_bm("Survivor_Hair", bm_hair, hair_mat)
    bm_eyes = bmesh.new()
    for side in (-1.0, 1.0):
        add_ellipsoid(bm_eyes, (side * 0.038, -0.114, 1.648), (0.014, 0.012, 0.010), 1)
    eyes_obj = create_obj_from_bm("Survivor_Eyes", bm_eyes, eye_mat)
    bm_loin = bmesh.new()
    add_capsule_limb(bm_loin, (0.0, 0.0, 0.76), (0.0, 0.0, 0.96), 0.158, 0.152, 16)
    loin_obj = create_obj_from_bm("Survivor_BaseLoincloth", bm_loin, base_cloth_mat)
    bm_hat = bmesh.new()
    bmesh.ops.create_cone(bm_hat, cap_ends=True, cap_tris=False, segments=20, radius1=0.25, radius2=0.04, depth=0.17, matrix=bpy.context.scene.cursor.matrix)
    for v in bm_hat.verts:
        v.co.z += 1.77
    add_capsule_limb(bm_hat, (0.0, 0.0, 1.69), (0.0, 0.0, 1.73), 0.128, 0.125, 18)
    hat_obj = create_obj_from_bm("Cloth_Head_LeafHat", bm_hat, hat_mat)
    bm_vest = bmesh.new()
    add_capsule_limb(bm_vest, (-0.11, 0.0, 0.99), (-0.11, 0.0, 1.44), 0.095, 0.115, 12)
    add_capsule_limb(bm_vest, (0.11, 0.0, 0.99), (0.11, 0.0, 1.44), 0.095, 0.115, 12)
    add_ellipsoid(bm_vest, (0.0, 0.055, 1.21), (0.185, 0.085, 0.21), 2)
    add_capsule_limb(bm_vest, (-0.14, -0.02, 0.98), (0.14, -0.02, 0.98), 0.115, 0.115, 12)
    vest_obj = create_obj_from_bm("Cloth_Torso_FiberVest", bm_vest, vest_mat)
    bm_wraps = bmesh.new()
    add_capsule_limb(bm_wraps, (0.0, 0.0, 0.80), (0.0, 0.0, 1.00), 0.168, 0.164, 16)
    for side in (-1.0, 1.0):
        add_capsule_limb(bm_wraps, (side * 0.105, 0.0, 0.90), (side * 0.115, -0.01, 0.44), 0.102, 0.075, 12)
    wraps_obj = create_obj_from_bm("Cloth_Legs_ClothWraps", bm_wraps, wraps_mat)
    bm_sandals = bmesh.new()
    for side in (-1.0, 1.0):
        add_ellipsoid(bm_sandals, (side * 0.115, -0.055, 0.016), (0.062, 0.128, 0.018), 1)
        add_capsule_limb(bm_sandals, (side * 0.115, -0.07, 0.03), (side * 0.115, -0.02, 0.095), 0.056, 0.052, 10)
    sandals_obj = create_obj_from_bm("Cloth_Feet_Sandals", bm_sandals, sandal_mat)
    bm_pack = bmesh.new()
    add_capsule_limb(bm_pack, (0.0, 0.20, 1.00), (0.0, 0.21, 1.44), 0.145, 0.165, 14)
    for side in (-1.0, 1.0):
        add_capsule_limb(bm_pack, (side * 0.13, 0.15, 1.43), (side * 0.13, -0.07, 1.38), 0.024, 0.022, 8)
        add_capsule_limb(bm_pack, (side * 0.13, -0.07, 1.38), (side * 0.14, 0.14, 1.04), 0.022, 0.022, 8)
    pack_obj = create_obj_from_bm("Cloth_Back_BambooPack", bm_pack, pack_mat)
    return {
        "body": body_obj,
        "hair": hair_obj,
        "eyes": eyes_obj,
        "loin": loin_obj,
        "hat": hat_obj,
        "vest": vest_obj,
        "wraps": wraps_obj,
        "sandals": sandals_obj,
        "pack": pack_obj,
    }
def export_character_glb():
    clear_scene()
    build_character_objects()
    os.makedirs(os.path.dirname(CHAR_PATH), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=CHAR_PATH, export_format='GLB', export_materials='EXPORT')
def build_clump_mesh(name, mat, radii, seed):
    rng = random.Random(seed)
    bm = bmesh.new()
    m = bmesh.new()
    bmesh.ops.create_icosphere(m, subdivisions=2, radius=1.0)
    verts = []
    for v in m.verts:
        jitter = 1.0 + rng.uniform(-0.22, 0.22)
        verts.append(bm.verts.new((v.co.x * radii[0] * jitter, v.co.y * radii[1] * jitter, (v.co.z * radii[2] + radii[2]) * jitter * 0.65)))
    for f in m.faces:
        bm.faces.new([verts[v.index] for v in f.verts])
    m.free()
    return create_obj_from_bm(name, bm, mat)
def build_bamboo_log(mat):
    bm = bmesh.new()
    for off in ((-0.04, 0.0, 0.03), (0.04, 0.0, 0.03), (0.0, 0.05, 0.08)):
        add_capsule_limb(bm, (off[0], off[1] - 0.26, off[2]), (off[0], off[1] + 0.26, off[2]), 0.034, 0.032, 10)
    return create_obj_from_bm("BambooLog", bm, mat)
def build_stone_axe(wood_mat, stone_mat, rope_mat):
    bm_h = bmesh.new()
    add_capsule_limb(bm_h, (0.0, 0.0, -0.05), (0.0, 0.0, 0.68), 0.022, 0.028, 12)
    h_obj = create_obj_from_bm("AxeHandle", bm_h, wood_mat)
    bm_s = bmesh.new()
    add_ellipsoid(bm_s, (0.0, -0.08, 0.60), (0.026, 0.115, 0.058), 2)
    s_obj = create_obj_from_bm("AxeHead", bm_s, stone_mat, smooth=False)
    bm_r = bmesh.new()
    add_capsule_limb(bm_r, (0.0, 0.0, 0.56), (0.0, 0.0, 0.65), 0.036, 0.036, 12)
    r_obj = create_obj_from_bm("AxeWrap", bm_r, rope_mat)
    return [h_obj, s_obj, r_obj]
def export_pickups_and_axe():
    os.makedirs(PICKUP_DIR, exist_ok=True)
    os.makedirs(TOOL_DIR, exist_ok=True)
    specs = [
        (os.path.join(PICKUP_DIR, "dirt_clod.glb"), "DirtClod", (0.09, 0.06, 0.035, 1.0), (0.18, 0.12, 0.065, 1.0), (0.13, 0.11, 0.08), 11),
        (os.path.join(PICKUP_DIR, "clay_chunk.glb"), "ClayChunk", (0.28, 0.11, 0.05, 1.0), (0.48, 0.21, 0.10, 1.0), (0.14, 0.12, 0.09), 22),
        (os.path.join(PICKUP_DIR, "sand_pile.glb"), "SandPile", (0.50, 0.40, 0.24, 1.0), (0.68, 0.57, 0.36, 1.0), (0.16, 0.16, 0.07), 33),
        (os.path.join(PICKUP_DIR, "stone_chunk.glb"), "StoneChunk", (0.18, 0.19, 0.19, 1.0), (0.35, 0.36, 0.35, 1.0), (0.13, 0.11, 0.10), 44),
    ]
    for path, nm, ca, cb, rad, sd in specs:
        clear_scene()
        mat = make_pbr_mat(nm + "Mat", ca, cb, 22.0, 0.55, 0.90, 0.75)
        build_clump_mesh(nm, mat, rad, sd)
        bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', export_materials='EXPORT')
    clear_scene()
    bmat = make_pbr_mat("BambooLogMat", (0.28, 0.34, 0.12, 1.0), (0.46, 0.48, 0.20, 1.0), 18.0, 0.52, 0.74, 0.45)
    build_bamboo_log(bmat)
    bpy.ops.export_scene.gltf(filepath=os.path.join(PICKUP_DIR, "bamboo_log.glb"), export_format='GLB', export_materials='EXPORT')
    clear_scene()
    wmat = make_pbr_mat("AxeWoodMat", (0.20, 0.12, 0.06, 1.0), (0.34, 0.21, 0.11, 1.0), 20.0, 0.65, 0.85, 0.5)
    smat = make_pbr_mat("AxeStoneMat", (0.19, 0.20, 0.20, 1.0), (0.36, 0.37, 0.36, 1.0), 25.0, 0.52, 0.82, 0.7)
    rmat = make_pbr_mat("AxeRopeMat", (0.36, 0.28, 0.14, 1.0), (0.50, 0.40, 0.22, 1.0), 32.0, 0.78, 0.94, 0.6)
    build_stone_axe(wmat, smat, rmat)
    bpy.ops.export_scene.gltf(filepath=os.path.join(TOOL_DIR, "stone_axe.glb"), export_format='GLB', export_materials='EXPORT')
def frame_and_render_icon(icon_name):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 16
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 128
    scene.render.resolution_y = 128
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    mesh_objs = [o for o in scene.objects if o.type == 'MESH']
    min_v = [1e9, 1e9, 1e9]
    max_v = [-1e9, -1e9, -1e9]
    from mathutils import Vector
    for o in mesh_objs:
        for corner in o.bound_box:
            wc = o.matrix_world @ Vector(corner)
            for k in range(3):
                if wc[k] < min_v[k]:
                    min_v[k] = wc[k]
                if wc[k] > max_v[k]:
                    max_v[k] = wc[k]
    cx = (min_v[0] + max_v[0]) * 0.5
    cy = (min_v[1] + max_v[1]) * 0.5
    cz = (min_v[2] + max_v[2]) * 0.5
    span = max(max_v[0] - min_v[0], max_v[1] - min_v[1], max_v[2] - min_v[2], 0.08)
    cam_data = bpy.data.cameras.new("IconCam")
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = span * 1.35
    cam_obj = bpy.data.objects.new("IconCam", cam_data)
    bpy.context.collection.objects.link(cam_obj)
    cam_obj.location = (cx + span * 1.6, cy - span * 1.9, cz + span * 1.35)
    direction = (cx - cam_obj.location[0], cy - cam_obj.location[1], cz - cam_obj.location[2])
    from mathutils import Vector
    cam_obj.rotation_euler = Vector(direction).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_obj
    world = bpy.data.worlds.new("IconWorld")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.75, 0.78, 0.80, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.75
    scene.world = world
    key = bpy.data.lights.new("KeyLight", type='SUN')
    key.energy = 3.2
    key_obj = bpy.data.objects.new("KeyLight", key)
    bpy.context.collection.objects.link(key_obj)
    key_obj.rotation_euler = (math.radians(40.0), math.radians(-20.0), math.radians(30.0))
    scene.render.filepath = os.path.join(ICON_DIR, icon_name)
    bpy.ops.render.render(write_still=True)
def render_glb_icon(glb_path, icon_name):
    clear_scene()
    bpy.ops.import_scene.gltf(filepath=glb_path)
    frame_and_render_icon(icon_name)
def render_all_icons():
    os.makedirs(ICON_DIR, exist_ok=True)
    from mathutils import Vector
    pairs = [
        (os.path.join(TOOL_DIR, "digging_stick.glb"), "icon_stick.png"),
        (os.path.join(TOOL_DIR, "bamboo_shovel.glb"), "icon_shovel.png"),
        (os.path.join(TOOL_DIR, "stone_axe.glb"), "icon_axe.png"),
        (os.path.join(TOOL_DIR, "clay_basket.glb"), "icon_basket.png"),
        (os.path.join(TOOL_DIR, "clay_jug.glb"), "icon_jug.png"),
        (os.path.join(TOOL_DIR, "resin_torch.glb"), "icon_torch.png"),
        (r"C:\IndusBuilderSimulator\Assets\Art\Building\bamboo_trough.glb", "icon_trough.png"),
        (r"C:\IndusBuilderSimulator\Assets\Art\Building\clay_lump.glb", "icon_plaster.png"),
        (os.path.join(PICKUP_DIR, "dirt_clod.glb"), "icon_dirt.png"),
        (os.path.join(PICKUP_DIR, "clay_chunk.glb"), "icon_clay.png"),
        (os.path.join(PICKUP_DIR, "sand_pile.glb"), "icon_sand.png"),
        (os.path.join(PICKUP_DIR, "bamboo_log.glb"), "icon_bamboo.png"),
        (os.path.join(PICKUP_DIR, "stone_chunk.glb"), "icon_stone.png"),
    ]
    for gpath, iname in pairs:
        if os.path.exists(gpath):
            render_glb_icon(gpath, iname)
    cloth_keys = [
        ("hat", "icon_hat.png"),
        ("vest", "icon_vest.png"),
        ("wraps", "icon_wraps.png"),
        ("sandals", "icon_sandals.png"),
        ("pack", "icon_pack.png"),
    ]
    for key, iname in cloth_keys:
        clear_scene()
        objs = build_character_objects()
        keep = objs[key]
        for k, o in objs.items():
            if o != keep:
                bpy.data.objects.remove(o, do_unlink=True)
        frame_and_render_icon(iname)
def main():
    export_character_glb()
    export_pickups_and_axe()
    render_all_icons()
    print("CHARACTER_PICKUPS_ICONS_COMPLETE")
main()
