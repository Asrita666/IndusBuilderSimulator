import bpy
import bmesh
import math
import os
import random
from mathutils import Vector, Matrix
CHAR_PATH = r"C:\IndusBuilderSimulator\Assets\Art\Character\survivor_character.glb"
TEX_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Character\Textures"
ICON_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Icons"
PREVIEW_PNG = r"C:\IndusBuilderSimulator\Temp\character_b1_preview.png"
def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def set_mat(obj, mat):
    if obj.data.materials:
        obj.data.materials[0] = mat
    else:
        obj.data.materials.append(mat)
def make_woven_texture(name, c1, c2, freq_x=18.0, freq_y=18.0, size=256):
    os.makedirs(TEX_DIR, exist_ok=True)
    path = os.path.join(TEX_DIR, name + ".png")
    img = bpy.data.images.new(name, width=size, height=size, alpha=False)
    rng = random.Random(hash(name) & 0xFFFF)
    pixels = [0.0] * (size * size * 4)
    for y in range(size):
        fy = y / float(size)
        for x in range(size):
            fx = x / float(size)
            wx = 0.5 + 0.5 * math.sin(fx * freq_x * math.pi * 2.0)
            wy = 0.5 + 0.5 * math.sin(fy * freq_y * math.pi * 2.0)
            checker = 1.0 if ((int(fx * freq_x) + int(fy * freq_y)) % 2 == 0) else 0.0
            weave = (wx * 0.65 + wy * 0.35) if checker > 0.5 else (wy * 0.65 + wx * 0.35)
            grain = rng.uniform(-0.04, 0.04)
            t = max(0.0, min(1.0, weave * 0.72 + 0.14 + grain))
            idx = (y * size + x) * 4
            pixels[idx] = max(0.0, min(1.0, c1[0] + (c2[0] - c1[0]) * t))
            pixels[idx + 1] = max(0.0, min(1.0, c1[1] + (c2[1] - c1[1]) * t))
            pixels[idx + 2] = max(0.0, min(1.0, c1[2] + (c2[2] - c1[2]) * t))
            pixels[idx + 3] = 1.0
    img.pixels.foreach_set(pixels)
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()
    return path
def make_skin_texture(name, size=256):
    os.makedirs(TEX_DIR, exist_ok=True)
    path = os.path.join(TEX_DIR, name + ".png")
    img = bpy.data.images.new(name, width=size, height=size, alpha=False)
    rng = random.Random(42)
    pixels = [0.0] * (size * size * 4)
    base = (0.60, 0.39, 0.27)
    for y in range(size):
        fy = y / float(size)
        for x in range(size):
            g = rng.uniform(-0.012, 0.012)
            tone = 0.96 + 0.06 * math.sin(fy * math.pi)
            idx = (y * size + x) * 4
            pixels[idx] = max(0.0, min(1.0, base[0] * tone + g))
            pixels[idx + 1] = max(0.0, min(1.0, base[1] * tone + g * 0.7))
            pixels[idx + 2] = max(0.0, min(1.0, base[2] * tone + g * 0.5))
            pixels[idx + 3] = 1.0
    img.pixels.foreach_set(pixels)
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()
    return path
def make_tex_mat(name, img_path, rough=0.68):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = rough
    tex = nt.nodes.new("ShaderNodeTexImage")
    img = bpy.data.images.load(img_path, check_existing=True)
    img.pack()
    tex.image = img
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat
def make_color_mat(name, rgba, rough=0.62):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = rough
    return mat
def apply_box_uvs(obj, scale=2.0):
    me = obj.data
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for l in f.loops:
            co = l.vert.co
            if az >= ax and az >= ay:
                l[uv].uv = (co.x * scale + 0.5, co.y * scale + 0.5)
            elif ax >= ay:
                l[uv].uv = (co.y * scale + 0.5, co.z * scale)
            else:
                l[uv].uv = (co.x * scale + 0.5, co.z * scale)
    bm.to_mesh(me)
    bm.free()
def set_smooth(obj):
    for p in obj.data.polygons:
        p.use_smooth = True
def add_sculpt_part(bm, center, radii, rot_euler=(0.0, 0.0, 0.0), subdiv=3):
    rot = Matrix.Identity(4)
    if rot_euler != (0.0, 0.0, 0.0):
        from mathutils import Euler
        rot = Euler(rot_euler, 'XYZ').to_matrix().to_4x4()
    m = Matrix.Translation(center) @ rot @ Matrix.Diagonal((radii[0], radii[1], radii[2], 1.0))
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0, matrix=m)
def build_sculpted_body(skin_mat):
    verts = [
        (0.0, 0.005, 0.90),
        (0.0, 0.008, 1.08),
        (0.0, 0.004, 1.24),
        (0.0, 0.004, 1.38),
        (0.0, 0.002, 1.49),
        (-0.102, 0.006, 0.89),
        (-0.112, -0.006, 0.68),
        (-0.108, -0.012, 0.47),
        (-0.108, 0.016, 0.29),
        (-0.108, 0.008, 0.08),
        (-0.108, -0.098, 0.036),
        (-0.190, 0.008, 1.36),
        (-0.242, 0.014, 1.20),
        (-0.272, 0.018, 1.06),
        (-0.300, -0.018, 0.91),
        (-0.312, -0.035, 0.81),
        (0.102, 0.006, 0.89),
        (0.112, -0.006, 0.68),
        (0.108, -0.012, 0.47),
        (0.108, 0.016, 0.29),
        (0.108, 0.008, 0.08),
        (0.108, -0.098, 0.036),
        (0.190, 0.008, 1.36),
        (0.242, 0.014, 1.20),
        (0.272, 0.018, 1.06),
        (0.300, -0.018, 0.91),
        (0.312, -0.035, 0.81),
    ]
    edges = [
        (0, 1), (1, 2), (2, 3), (3, 4),
        (0, 5), (5, 6), (6, 7), (7, 8), (8, 9), (9, 10),
        (3, 11), (11, 12), (12, 13), (13, 14), (14, 15),
        (0, 16), (16, 17), (17, 18), (18, 19), (19, 20), (20, 21),
        (3, 22), (22, 23), (23, 24), (24, 25), (25, 26),
    ]
    radii = [
        (0.138, 0.102),
        (0.128, 0.096),
        (0.148, 0.106),
        (0.170, 0.112),
        (0.064, 0.064),
        (0.088, 0.090),
        (0.076, 0.078),
        (0.055, 0.058),
        (0.058, 0.062),
        (0.038, 0.044),
        (0.050, 0.032),
        (0.066, 0.064),
        (0.050, 0.050),
        (0.042, 0.042),
        (0.036, 0.035),
        (0.034, 0.044),
        (0.088, 0.090),
        (0.076, 0.078),
        (0.055, 0.058),
        (0.058, 0.062),
        (0.038, 0.044),
        (0.050, 0.032),
        (0.066, 0.064),
        (0.050, 0.050),
        (0.042, 0.042),
        (0.036, 0.035),
        (0.034, 0.044),
    ]
    me = bpy.data.meshes.new("Survivor_Body")
    me.from_pydata(verts, edges, [])
    me.update()
    body = bpy.data.objects.new("Survivor_Body", me)
    bpy.context.collection.objects.link(body)
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    skin_mod = body.modifiers.new("Skin", 'SKIN')
    skin_mod.use_smooth_shade = True
    sd = body.data.skin_vertices[0].data
    for i, (rx, ry) in enumerate(radii):
        sd[i].radius = (rx, ry)
    sd[0].use_root = True
    bpy.ops.object.modifier_apply(modifier="Skin")
    sub_mod = body.modifiers.new("Sub", 'SUBSURF')
    sub_mod.levels = 1
    sub_mod.render_levels = 1
    bpy.ops.object.modifier_apply(modifier="Sub")
    bm_h = bmesh.new()
    add_sculpt_part(bm_h, (0.0, 0.006, 1.635), (0.096, 0.112, 0.114), (0.0, 0.0, 0.0), 3)
    add_sculpt_part(bm_h, (0.0, -0.018, 1.560), (0.078, 0.090, 0.088), (0.12, 0.0, 0.0), 3)
    add_sculpt_part(bm_h, (0.0, -0.048, 1.505), (0.052, 0.056, 0.046), (0.0, 0.0, 0.0), 2)
    add_sculpt_part(bm_h, (0.0, -0.106, 1.592), (0.014, 0.028, 0.024), (-0.28, 0.0, 0.0), 2)
    add_sculpt_part(bm_h, (0.0, -0.096, 1.542), (0.026, 0.014, 0.011), (0.0, 0.0, 0.0), 2)
    for side in (-1.0, 1.0):
        add_sculpt_part(bm_h, (side * 0.096, 0.002, 1.608), (0.014, 0.020, 0.030), (0.0, side * 0.15, 0.0), 2)
        add_sculpt_part(bm_h, (side * 0.036, -0.074, 1.644), (0.030, 0.022, 0.014), (0.0, 0.0, side * -0.12), 2)
        add_sculpt_part(bm_h, (side * 0.056, -0.062, 1.572), (0.028, 0.030, 0.024), (0.0, 0.0, 0.0), 2)
        add_sculpt_part(bm_h, (side * 0.312, -0.038, 0.785), (0.026, 0.034, 0.052), (0.0, side * 0.12, 0.0), 2)
        add_sculpt_part(bm_h, (side * 0.300, -0.066, 0.805), (0.016, 0.020, 0.028), (-0.4, 0.0, 0.0), 2)
        add_sculpt_part(bm_h, (side * 0.108, -0.125, 0.030), (0.054, 0.062, 0.028), (0.0, 0.0, 0.0), 2)
    me_h = bpy.data.meshes.new("HeadDetail")
    bm_h.to_mesh(me_h)
    bm_h.free()
    head_obj = bpy.data.objects.new("HeadDetail", me_h)
    bpy.context.collection.objects.link(head_obj)
    bpy.ops.object.select_all(action='DESELECT')
    body.select_set(True)
    head_obj.select_set(True)
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.join()
    rem = body.modifiers.new("Remesh", 'REMESH')
    rem.mode = 'VOXEL'
    rem.voxel_size = 0.0095
    rem.use_smooth_shade = True
    bpy.ops.object.modifier_apply(modifier="Remesh")
    sm = body.modifiers.new("Smooth", 'SMOOTH')
    sm.factor = 0.48
    sm.iterations = 5
    bpy.ops.object.modifier_apply(modifier="Smooth")
    for v in body.data.vertices:
        p = v.co
        if p.z < 0.006:
            p.z = 0.006
        if 0.018 < abs(p.x) < 0.054 and 1.608 < p.z < 1.638 and p.y < -0.065:
            dx = (abs(p.x) - 0.036) / 0.018
            dz = (p.z - 1.623) / 0.015
            d2 = dx * dx + dz * dz
            if d2 < 1.0:
                p.y += 0.014 * (1.0 - d2)
        if 1.18 < p.z < 1.38 and p.y < 0.0 and abs(p.x) < 0.145:
            chest_f = math.sin(((p.z - 1.18) / 0.20) * math.pi) * (1.0 - (abs(p.x) / 0.145) ** 2)
            p.y -= 0.015 * chest_f
    dec = body.modifiers.new("Decimate", 'DECIMATE')
    dec.ratio = min(1.0, 9200.0 / max(1, len(body.data.polygons) * 2))
    bpy.ops.object.modifier_apply(modifier="Decimate")
    set_smooth(body)
    apply_box_uvs(body, 1.8)
    set_mat(body, skin_mat)
    return body
def duplicate_body_shell(body_obj, name, filter_fn, offset_dist, thickness, mat, smooth_iters=6):
    bm_src = bmesh.new()
    bm_src.from_mesh(body_obj.data)
    bm_src.verts.ensure_lookup_table()
    bm_src.faces.ensure_lookup_table()
    keep_faces = [f for f in bm_src.faces if filter_fn(f.calc_center_median())]
    del_faces = [f for f in bm_src.faces if f not in keep_faces]
    bmesh.ops.delete(bm_src, geom=del_faces, context='FACES')
    loose_verts = [v for v in bm_src.verts if not v.link_faces]
    if loose_verts:
        bmesh.ops.delete(bm_src, geom=loose_verts, context='VERTS')
    bm_src.normal_update()
    for v in bm_src.verts:
        v.co += v.normal * offset_dist
    me = bpy.data.meshes.new(name)
    bm_src.to_mesh(me)
    bm_src.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    if smooth_iters > 0:
        sm = obj.modifiers.new("Smooth", 'SMOOTH')
        sm.factor = 0.55
        sm.iterations = smooth_iters
        bpy.ops.object.modifier_apply(modifier="Smooth")
    if thickness > 0.0:
        sol = obj.modifiers.new("Solidify", 'SOLIDIFY')
        sol.thickness = thickness
        sol.offset = 1.0
        sol.use_even_offset = True
        bpy.ops.object.modifier_apply(modifier="Solidify")
    sub = obj.modifiers.new("Sub", 'SUBSURF')
    sub.levels = 1
    sub.render_levels = 1
    bpy.ops.object.modifier_apply(modifier="Sub")
    set_smooth(obj)
    apply_box_uvs(obj, 3.0)
    set_mat(obj, mat)
    return obj
def build_eyes_and_brows(eye_mat, sclera_mat, hair_mat):
    bm_w = bmesh.new()
    bm_i = bmesh.new()
    bm_b = bmesh.new()
    for side in (-1.0, 1.0):
        m_w = Matrix.Translation((side * 0.036, -0.093, 1.622)) @ Matrix.Diagonal((0.013, 0.011, 0.0085, 1.0))
        bmesh.ops.create_icosphere(bm_w, subdivisions=2, radius=1.0, matrix=m_w)
        m_i = Matrix.Translation((side * 0.036, -0.101, 1.622)) @ Matrix.Diagonal((0.0068, 0.0042, 0.0068, 1.0))
        bmesh.ops.create_icosphere(bm_i, subdivisions=2, radius=1.0, matrix=m_i)
        m_b = Matrix.Translation((side * 0.037, -0.098, 1.644)) @ Matrix.Diagonal((0.021, 0.006, 0.0045, 1.0))
        bmesh.ops.create_icosphere(bm_b, subdivisions=2, radius=1.0, matrix=m_b)
    objs = []
    for nm, bm, mt in (("Survivor_Sclera", bm_w, sclera_mat), ("Survivor_Eyes", bm_i, eye_mat), ("Survivor_Brows", bm_b, hair_mat)):
        me = bpy.data.meshes.new(nm)
        bm.to_mesh(me)
        bm.free()
        o = bpy.data.objects.new(nm, me)
        bpy.context.collection.objects.link(o)
        set_smooth(o)
        set_mat(o, mt)
        objs.append(o)
    return objs
def build_hair(body_obj, hair_mat):
    def hair_filter(c):
        return (c.z > 1.662) or (c.z > 1.568 and c.y > 0.012) or (c.z > 1.635 and abs(c.x) > 0.072 and c.y > -0.025)
    hair = duplicate_body_shell(body_obj, "Survivor_Hair", hair_filter, 0.004, 0.015, hair_mat, 6)
    return hair
def build_leaf_hat(hat_mat):
    bm = bmesh.new()
    segs = 32
    rings = [
        (0.00, 1.852),
        (0.080, 1.828),
        (0.155, 1.782),
        (0.225, 1.738),
        (0.285, 1.704),
        (0.320, 1.690),
    ]
    rv = []
    for ir, (rad, z) in enumerate(rings):
        ring = []
        for s in range(segs):
            a = (s / float(segs)) * math.pi * 2.0
            rim_wave = math.sin(a * 6.0) * (0.006 if ir >= 4 else 0.001)
            ring.append(bm.verts.new((math.cos(a) * rad, math.sin(a) * rad + 0.008, z + rim_wave)))
        rv.append(ring)
    for ir in range(len(rv) - 1):
        for s in range(segs):
            ns = (s + 1) % segs
            bm.faces.new((rv[ir][s], rv[ir][ns], rv[ir + 1][ns], rv[ir + 1][s]))
    me = bpy.data.meshes.new("Cloth_Head_LeafHat")
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new("Cloth_Head_LeafHat", me)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    sol = obj.modifiers.new("Solidify", 'SOLIDIFY')
    sol.thickness = 0.012
    sol.offset = 0.0
    bpy.ops.object.modifier_apply(modifier="Solidify")
    sub = obj.modifiers.new("Sub", 'SUBSURF')
    sub.levels = 1
    sub.render_levels = 1
    bpy.ops.object.modifier_apply(modifier="Sub")
    set_smooth(obj)
    apply_box_uvs(obj, 3.0)
    set_mat(obj, hat_mat)
    return obj
def build_backpack(pack_mat):
    bm = bmesh.new()
    m_main = Matrix.Translation((0.0, 0.175, 1.20)) @ Matrix.Diagonal((0.155, 0.105, 0.21, 1.0))
    bmesh.ops.create_cube(bm, size=2.0, matrix=m_main)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.045, segments=3, affect='EDGES', clamp_overlap=True)
    for z in (1.07, 1.20, 1.33):
        m_band = Matrix.Translation((0.0, 0.18, z)) @ Matrix.Diagonal((0.165, 0.115, 0.016, 1.0))
        bmesh.ops.create_cube(bm, size=2.0, matrix=m_band)
    for side in (-1.0, 1.0):
        pts = [
            Vector((side * 0.115, 0.145, 1.38)),
            Vector((side * 0.118, 0.040, 1.445)),
            Vector((side * 0.115, -0.075, 1.395)),
            Vector((side * 0.118, -0.125, 1.24)),
            Vector((side * 0.122, -0.105, 1.07)),
            Vector((side * 0.130, 0.115, 1.04)),
        ]
        for i in range(len(pts) - 1):
            p0 = pts[i]
            p1 = pts[i + 1]
            mid = (p0 + p1) * 0.5
            d = p1 - p0
            rot = d.to_track_quat('Z', 'X').to_matrix().to_4x4()
            m_seg = Matrix.Translation(mid) @ rot @ Matrix.Diagonal((0.020, 0.008, d.length * 0.54, 1.0))
            bmesh.ops.create_cube(bm, size=2.0, matrix=m_seg)
    me = bpy.data.meshes.new("Cloth_Back_BambooPack")
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new("Cloth_Back_BambooPack", me)
    bpy.context.collection.objects.link(obj)
    set_smooth(obj)
    apply_box_uvs(obj, 3.0)
    set_mat(obj, pack_mat)
    return obj
def build_character_objects():
    skin_tex = make_skin_texture("skin_albedo")
    loin_tex = make_woven_texture("loin_albedo", (0.20, 0.15, 0.10), (0.31, 0.24, 0.16), 24.0, 24.0)
    hat_tex = make_woven_texture("hat_albedo", (0.17, 0.25, 0.08), (0.35, 0.38, 0.14), 16.0, 28.0)
    vest_tex = make_woven_texture("vest_albedo", (0.28, 0.20, 0.11), (0.44, 0.32, 0.18), 22.0, 14.0)
    wraps_tex = make_woven_texture("wraps_albedo", (0.23, 0.19, 0.14), (0.36, 0.30, 0.22), 18.0, 26.0)
    sandal_tex = make_woven_texture("sandal_albedo", (0.18, 0.11, 0.06), (0.31, 0.20, 0.11), 20.0, 20.0)
    pack_tex = make_woven_texture("pack_albedo", (0.33, 0.26, 0.12), (0.50, 0.40, 0.19), 26.0, 10.0)
    skin_mat = make_tex_mat("SkinMat", skin_tex, 0.62)
    hair_mat = make_color_mat("HairMat", (0.045, 0.032, 0.024, 1.0), 0.80)
    eye_mat = make_color_mat("EyeMat", (0.05, 0.03, 0.02, 1.0), 0.14)
    sclera_mat = make_color_mat("ScleraMat", (0.86, 0.84, 0.80, 1.0), 0.25)
    loin_mat = make_tex_mat("BaseLoinMat", loin_tex, 0.86)
    hat_mat = make_tex_mat("LeafHatMat", hat_tex, 0.72)
    vest_mat = make_tex_mat("FiberVestMat", vest_tex, 0.82)
    wraps_mat = make_tex_mat("ClothWrapsMat", wraps_tex, 0.86)
    sandal_mat = make_tex_mat("SandalsMat", sandal_tex, 0.74)
    pack_mat = make_tex_mat("BambooPackMat", pack_tex, 0.64)
    body = build_sculpted_body(skin_mat)
    eyes = build_eyes_and_brows(eye_mat, sclera_mat, hair_mat)
    hair = build_hair(body, hair_mat)
    loin = duplicate_body_shell(body, "Survivor_BaseLoincloth", lambda c: 0.74 < c.z < 0.99 and abs(c.x) < 0.195, 0.008, 0.011, loin_mat, 8)
    hat = build_leaf_hat(hat_mat)
    vest = duplicate_body_shell(body, "Cloth_Torso_FiberVest", lambda c: 0.98 < c.z < 1.43 and abs(c.x) < 0.190, 0.013, 0.014, vest_mat, 8)
    wraps = duplicate_body_shell(body, "Cloth_Legs_ClothWraps", lambda c: 0.44 < c.z < 0.99 and abs(c.x) < 0.21, 0.017, 0.012, wraps_mat, 8)
    sandals = duplicate_body_shell(body, "Cloth_Feet_Sandals", lambda c: c.z < 0.095, 0.008, 0.012, sandal_mat, 5)
    pack = build_backpack(pack_mat)
    return {
        "body": body,
        "eyes": eyes,
        "hair": hair,
        "loin": loin,
        "hat": hat,
        "vest": vest,
        "wraps": wraps,
        "sandals": sandals,
        "pack": pack,
    }
def export_character_glb():
    clear_scene()
    build_character_objects()
    os.makedirs(os.path.dirname(CHAR_PATH), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=CHAR_PATH, export_format='GLB', export_materials='EXPORT', export_yup=True)
def render_clothing_icons():
    os.makedirs(ICON_DIR, exist_ok=True)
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
            if isinstance(o, list):
                for sub in o:
                    if sub != keep:
                        bpy.data.objects.remove(sub, do_unlink=True)
            elif o != keep:
                bpy.data.objects.remove(o, do_unlink=True)
        bpy.context.view_layer.update()
        min_v = [1e9, 1e9, 1e9]
        max_v = [-1e9, -1e9, -1e9]
        for corner in keep.bound_box:
            wc = keep.matrix_world @ Vector(corner)
            for idx in range(3):
                min_v[idx] = min(min_v[idx], wc[idx])
                max_v[idx] = max(max_v[idx], wc[idx])
        cx, cy, cz = (min_v[0] + max_v[0]) * 0.5, (min_v[1] + max_v[1]) * 0.5, (min_v[2] + max_v[2]) * 0.5
        span = max(max_v[0] - min_v[0], max_v[1] - min_v[1], max_v[2] - min_v[2], 0.12)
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
        cam_d = bpy.data.cameras.new("ICam")
        cam_d.type = 'ORTHO'
        cam_d.ortho_scale = span * 1.32
        cam_o = bpy.data.objects.new("ICam", cam_d)
        bpy.context.collection.objects.link(cam_o)
        cam_o.location = (cx + span * 1.1, cy - span * 2.0, cz + span * 0.9)
        cam_o.rotation_euler = (Vector((cx, cy, cz)) - cam_o.location).to_track_quat('-Z', 'Y').to_euler()
        scene.camera = cam_o
        world = bpy.data.worlds.new("IW")
        world.use_nodes = True
        world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.78, 0.80, 0.82, 1.0)
        world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.85
        scene.world = world
        key_l = bpy.data.lights.new("Key", type='SUN')
        key_l.energy = 3.0
        key_o = bpy.data.objects.new("Key", key_l)
        bpy.context.collection.objects.link(key_o)
        key_o.rotation_euler = (math.radians(38), math.radians(-20), math.radians(24))
        scene.render.filepath = os.path.join(ICON_DIR, iname)
        bpy.ops.render.render(write_still=True)
def render_preview():
    clear_scene()
    os.makedirs(os.path.dirname(PREVIEW_PNG), exist_ok=True)
    left = build_character_objects()
    for k in ("hat", "vest", "wraps", "sandals", "pack"):
        bpy.data.objects.remove(left[k], do_unlink=True)
    for k, o in left.items():
        if k in ("hat", "vest", "wraps", "sandals", "pack"):
            continue
        if isinstance(o, list):
            for sub in o:
                sub.location.x -= 0.72
        else:
            o.location.x -= 0.72
    right = build_character_objects()
    for k, o in right.items():
        if isinstance(o, list):
            for sub in o:
                sub.location.x += 0.72
        else:
            o.location.x += 0.72
            o.rotation_euler.z = math.radians(-24.0)
    floor_m = make_color_mat("Floor", (0.14, 0.14, 0.13, 1.0), 0.9)
    bm_f = bmesh.new()
    bmesh.ops.create_grid(bm_f, x_segments=1, y_segments=1, size=4.0)
    me_f = bpy.data.meshes.new("Floor")
    bm_f.to_mesh(me_f)
    bm_f.free()
    f_obj = bpy.data.objects.new("Floor", me_f)
    bpy.context.collection.objects.link(f_obj)
    set_mat(f_obj, floor_m)
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 20
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    cam_d = bpy.data.cameras.new("PCam")
    cam_d.lens = 45
    cam_o = bpy.data.objects.new("PCam", cam_d)
    bpy.context.collection.objects.link(cam_o)
    cam_o.location = (0.0, -4.65, 1.02)
    cam_o.rotation_euler = (Vector((0.0, 0.0, 0.94)) - cam_o.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_o
    world = bpy.data.worlds.new("PW")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.18, 0.20, 0.22, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.75
    scene.world = world
    sun_d = bpy.data.lights.new("Sun", type='SUN')
    sun_d.energy = 3.0
    sun_o = bpy.data.objects.new("Sun", sun_d)
    bpy.context.collection.objects.link(sun_o)
    sun_o.rotation_euler = (math.radians(48), math.radians(-22), math.radians(24))
    rim_d = bpy.data.lights.new("Rim", type='AREA')
    rim_d.energy = 150.0
    rim_d.size = 2.0
    rim_o = bpy.data.objects.new("Rim", rim_d)
    bpy.context.collection.objects.link(rim_o)
    rim_o.location = (0.0, 2.5, 2.2)
    rim_o.rotation_euler = (Vector((0.0, 0.0, 1.0)) - rim_o.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = PREVIEW_PNG
    bpy.ops.render.render(write_still=True)
def main():
    export_character_glb()
    render_clothing_icons()
    render_preview()
    print("CHARACTER_SCULPTED_V2_COMPLETE")
if __name__ == "__main__":
    main()
