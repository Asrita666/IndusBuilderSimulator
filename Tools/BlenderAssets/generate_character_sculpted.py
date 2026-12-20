import bpy
import bmesh
import math
import os
import random
from mathutils import Vector, Matrix, Euler
CHAR_PATH = r"C:\IndusBuilderSimulator\Assets\Art\Character\survivor_character.glb"
TEX_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Character\Textures"
ICON_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Icons"
PREVIEW_PNG = r"C:\IndusBuilderSimulator\Temp\character_b1_preview.png"
import sys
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
def make_fur_texture(name, c1, c2, size=256):
    os.makedirs(TEX_DIR, exist_ok=True)
    path = os.path.join(TEX_DIR, name + ".png")
    img = bpy.data.images.new(name, width=size, height=size, alpha=False)
    rng = random.Random((hash(name) ^ 0x1357) & 0xFFFF)
    pixels = [0.0] * (size * size * 4)
    for y in range(size):
        fy = y / float(size)
        for x in range(size):
            fx = x / float(size)
            streak = 0.5 + 0.5 * math.sin((fx * 42.0 + math.sin(fy * 12.0) * 1.4) * math.pi)
            tuft = 0.5 + 0.5 * math.cos(fy * 26.0 * math.pi + fx * 8.0)
            g = rng.uniform(-0.07, 0.07)
            t = max(0.0, min(1.0, streak * 0.55 + tuft * 0.35 + 0.05 + g))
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
def make_iron_texture(name, c1, c2, size=256):
    os.makedirs(TEX_DIR, exist_ok=True)
    path = os.path.join(TEX_DIR, name + ".png")
    img = bpy.data.images.new(name, width=size, height=size, alpha=False)
    rng = random.Random((hash(name) ^ 0x99AB) & 0xFFFF)
    pixels = [0.0] * (size * size * 4)
    for y in range(size):
        fy = y / float(size)
        for x in range(size):
            fx = x / float(size)
            brush = 0.5 + 0.5 * math.sin(fy * 64.0 * math.pi + math.sin(fx * 9.0) * 0.6)
            hammer = 0.5 + 0.5 * math.sin(fx * 14.0 * math.pi) * math.cos(fy * 14.0 * math.pi)
            g = rng.uniform(-0.04, 0.04)
            t = max(0.0, min(1.0, brush * 0.42 + hammer * 0.38 + 0.1 + g))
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
    base = (0.86, 0.78, 0.72)
    for y in range(size):
        fy = y / float(size)
        for x in range(size):
            g = rng.uniform(-0.012, 0.012)
            tone = 0.96 + 0.04 * math.sin(fy * math.pi)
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
def make_tex_mat(name, img_path, rough=0.68, metallic=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = rough
    if "Metallic" in bsdf.inputs:
        bsdf.inputs["Metallic"].default_value = metallic
    tex = nt.nodes.new("ShaderNodeTexImage")
    img = bpy.data.images.load(img_path, check_existing=True)
    img.pack()
    tex.image = img
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat
def make_color_mat(name, rgba, rough=0.62, metallic=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = rough
    if "Metallic" in bsdf.inputs:
        bsdf.inputs["Metallic"].default_value = metallic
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
    rot = Euler(rot_euler, 'XYZ').to_matrix().to_4x4() if rot_euler != (0.0, 0.0, 0.0) else Matrix.Identity(4)
    m = Matrix.Translation(center) @ rot @ Matrix.Diagonal((radii[0], radii[1], radii[2], 1.0))
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0, matrix=m)
def finalize_bm_obj(name, bm, mat, uv_scale=3.0, smooth=True):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    if smooth:
        set_smooth(obj)
    apply_box_uvs(obj, uv_scale)
    set_mat(obj, mat)
    return obj
def join_objects(name, objs, mat, uv_scale=3.0):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    res = objs[0]
    res.name = name
    res.data.name = name
    set_smooth(res)
    apply_box_uvs(res, uv_scale)
    set_mat(res, mat)
    return res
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
        (0.138, 0.102), (0.128, 0.096), (0.148, 0.106), (0.170, 0.112), (0.064, 0.064),
        (0.088, 0.090), (0.076, 0.078), (0.055, 0.058), (0.058, 0.062), (0.038, 0.044), (0.050, 0.032),
        (0.066, 0.064), (0.050, 0.050), (0.042, 0.042), (0.036, 0.035), (0.034, 0.044),
        (0.088, 0.090), (0.076, 0.078), (0.055, 0.058), (0.058, 0.062), (0.038, 0.044), (0.050, 0.032),
        (0.066, 0.064), (0.050, 0.050), (0.042, 0.042), (0.036, 0.035), (0.034, 0.044),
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
    head_obj = finalize_bm_obj("HeadDetail", bm_h, skin_mat, 1.8)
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
    return [
        finalize_bm_obj("Survivor_Sclera", bm_w, sclera_mat, 1.0),
        finalize_bm_obj("Survivor_Eyes", bm_i, eye_mat, 1.0),
        finalize_bm_obj("Survivor_Brows", bm_b, hair_mat, 1.0),
    ]
def build_hair_variants(body_obj, hair_mat):
    def short_filter(c):
        return (c.z > 1.662) or (c.z > 1.568 and c.y > 0.012) or (c.z > 1.635 and abs(c.x) > 0.072 and c.y > -0.025)
    h_short = duplicate_body_shell(body_obj, "Survivor_Hair_Short", short_filter, 0.004, 0.015, hair_mat, 6)
    bm_long = bmesh.new()
    add_sculpt_part(bm_long, (0.0, 0.032, 1.668), (0.108, 0.118, 0.095), (0.0, 0.0, 0.0), 3)
    add_sculpt_part(bm_long, (0.0, 0.078, 1.545), (0.104, 0.068, 0.145), (0.16, 0.0, 0.0), 3)
    add_sculpt_part(bm_long, (0.0, 0.096, 1.445), (0.112, 0.056, 0.088), (0.10, 0.0, 0.0), 2)
    for side in (-1.0, 1.0):
        add_sculpt_part(bm_long, (side * 0.096, 0.020, 1.540), (0.034, 0.068, 0.128), (0.08, side * 0.12, 0.0), 2)
    h_long = finalize_bm_obj("Survivor_Hair_Long", bm_long, hair_mat, 2.0)
    bm_mohawk = bmesh.new()
    for i in range(6):
        t = i / 5.0
        ang = -0.35 + t * 1.55
        py = -0.028 + math.sin(ang) * 0.122
        pz = 1.648 + math.cos(ang) * 0.118
        add_sculpt_part(bm_mohawk, (0.0, py, pz), (0.026, 0.036, 0.052 + 0.014 * math.sin(t * math.pi)), (ang, 0.0, 0.0), 2)
    h_mohawk = finalize_bm_obj("Survivor_Hair_Mohawk", bm_mohawk, hair_mat, 2.0)
    h_bun_base = duplicate_body_shell(body_obj, "BunBase", short_filter, 0.004, 0.014, hair_mat, 6)
    bm_bun = bmesh.new()
    add_sculpt_part(bm_bun, (0.0, 0.132, 1.662), (0.048, 0.046, 0.048), (0.0, 0.0, 0.0), 2)
    add_sculpt_part(bm_bun, (0.0, 0.114, 1.660), (0.034, 0.020, 0.034), (0.0, 0.0, 0.0), 2)
    bun_knob = finalize_bm_obj("BunKnob", bm_bun, hair_mat, 2.0)
    h_bun = join_objects("Survivor_Hair_Bun", [h_bun_base, bun_knob], hair_mat, 2.0)
    return {"hair_short": h_short, "hair_long": h_long, "hair_mohawk": h_mohawk, "hair_bun": h_bun}
def build_beard_variants(hair_mat):
    bm_stubble = bmesh.new()
    add_sculpt_part(bm_stubble, (0.0, -0.056, 1.522), (0.068, 0.054, 0.036), (0.12, 0.0, 0.0), 2)
    add_sculpt_part(bm_stubble, (0.0, -0.088, 1.558), (0.036, 0.018, 0.010), (0.0, 0.0, 0.0), 2)
    for side in (-1.0, 1.0):
        add_sculpt_part(bm_stubble, (side * 0.066, -0.032, 1.556), (0.022, 0.038, 0.044), (0.0, 0.0, side * 0.18), 2)
    b_stubble = finalize_bm_obj("Survivor_Beard_Stubble", bm_stubble, hair_mat, 2.0)
    bm_full = bmesh.new()
    add_sculpt_part(bm_full, (0.0, -0.064, 1.498), (0.072, 0.064, 0.068), (0.10, 0.0, 0.0), 3)
    add_sculpt_part(bm_full, (0.0, -0.092, 1.452), (0.052, 0.042, 0.048), (0.18, 0.0, 0.0), 2)
    add_sculpt_part(bm_full, (0.0, -0.098, 1.564), (0.044, 0.020, 0.014), (0.0, 0.0, 0.0), 2)
    for side in (-1.0, 1.0):
        add_sculpt_part(bm_full, (side * 0.068, -0.034, 1.552), (0.026, 0.044, 0.054), (0.0, 0.0, side * 0.15), 2)
    b_full = finalize_bm_obj("Survivor_Beard_Full", bm_full, hair_mat, 2.0)
    bm_must = bmesh.new()
    for side in (-1.0, 1.0):
        add_sculpt_part(bm_must, (side * 0.024, -0.102, 1.564), (0.028, 0.016, 0.011), (0.0, side * 0.24, side * -0.18), 2)
    b_must = finalize_bm_obj("Survivor_Beard_Mustache", bm_must, hair_mat, 2.0)
    return {"beard_stubble": b_stubble, "beard_full": b_full, "beard_mustache": b_must}
def build_leaf_hat(hat_mat):
    bm = bmesh.new()
    segs = 32
    rings = [(0.00, 1.852), (0.080, 1.828), (0.155, 1.782), (0.225, 1.738), (0.285, 1.704), (0.320, 1.690)]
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
    obj = finalize_bm_obj("Cloth_Head_LeafHat", bm, hat_mat, 3.0)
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
def build_desert_turban(mat):
    bm = bmesh.new()
    for i in range(4):
        z = 1.678 + i * 0.032
        rad_x = 0.132 - i * 0.008
        rad_y = 0.146 - i * 0.008
        tilt = (0.14 if i % 2 == 0 else -0.10)
        add_sculpt_part(bm, (0.0, 0.008, z), (rad_x, rad_y, 0.034), (tilt, 0.0, 0.0), 3)
    add_sculpt_part(bm, (0.0, 0.092, 1.565), (0.102, 0.038, 0.115), (0.20, 0.0, 0.0), 2)
    add_sculpt_part(bm, (0.0, 0.088, 1.445), (0.128, 0.042, 0.068), (0.18, 0.0, 0.0), 2)
    add_sculpt_part(bm, (0.0, -0.025, 1.498), (0.096, 0.098, 0.034), (0.08, 0.0, 0.0), 2)
    return finalize_bm_obj("Cloth_Head_DesertTurban", bm, mat, 3.5)
def build_fur_hood(mat):
    bm = bmesh.new()
    add_sculpt_part(bm, (0.0, 0.024, 1.648), (0.128, 0.144, 0.138), (0.06, 0.0, 0.0), 3)
    add_sculpt_part(bm, (0.0, -0.056, 1.645), (0.112, 0.048, 0.108), (0.0, 0.0, 0.0), 2)
    add_sculpt_part(bm, (0.0, 0.032, 1.462), (0.172, 0.136, 0.064), (0.0, 0.0, 0.0), 3)
    for side in (-1.0, 1.0):
        add_sculpt_part(bm, (side * 0.108, -0.046, 1.588), (0.034, 0.054, 0.092), (0.0, 0.0, 0.0), 2)
    return finalize_bm_obj("Cloth_Head_FurHood", bm, mat, 3.0)
def build_iron_helm(mat):
    bm = bmesh.new()
    add_sculpt_part(bm, (0.0, 0.008, 1.672), (0.118, 0.134, 0.112), (0.0, 0.0, 0.0), 3)
    m_rim = Matrix.Translation((0.0, 0.008, 1.642)) @ Matrix.Diagonal((0.124, 0.140, 0.020, 1.0))
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=24, radius1=1.0, radius2=0.96, depth=2.0, matrix=m_rim)
    m_nose = Matrix.Translation((0.0, -0.124, 1.608)) @ Matrix.Diagonal((0.011, 0.014, 0.046, 1.0))
    bmesh.ops.create_cube(bm, size=2.0, matrix=m_nose)
    for side in (-1.0, 1.0):
        m_cheek = Matrix.Translation((side * 0.108, -0.010, 1.585)) @ Matrix.Diagonal((0.016, 0.044, 0.054, 1.0))
        bmesh.ops.create_cube(bm, size=2.0, matrix=m_cheek)
    m_crest = Matrix.Translation((0.0, 0.008, 1.762)) @ Matrix.Diagonal((0.014, 0.108, 0.026, 1.0))
    bmesh.ops.create_cube(bm, size=2.0, matrix=m_crest)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.004, segments=1, affect='EDGES', clamp_overlap=True)
    return finalize_bm_obj("Cloth_Head_IronHelm", bm, mat, 3.0)
def build_hide_coat(body_obj, mat):
    base = duplicate_body_shell(body_obj, "HideCoatBase", lambda c: 0.88 < c.z < 1.45 and abs(c.x) < 0.25, 0.020, 0.022, mat, 7)
    bm_trim = bmesh.new()
    add_sculpt_part(bm_trim, (0.0, 0.008, 1.452), (0.148, 0.118, 0.042), (0.0, 0.0, 0.0), 3)
    add_sculpt_part(bm_trim, (0.0, 0.006, 0.905), (0.168, 0.132, 0.040), (0.0, 0.0, 0.0), 3)
    for side in (-1.0, 1.0):
        add_sculpt_part(bm_trim, (side * 0.195, 0.006, 1.375), (0.088, 0.084, 0.064), (0.0, side * 0.25, 0.0), 2)
    trim = finalize_bm_obj("HideCoatTrim", bm_trim, mat, 2.5)
    return join_objects("Cloth_Torso_HideCoat", [base, trim], mat, 2.6)
def build_bamboo_armor(mat):
    bm = bmesh.new()
    for z in (1.02, 1.11, 1.20, 1.29, 1.37):
        w = 0.156 if z < 1.18 else 0.174
        d = 0.116 if z < 1.18 else 0.126
        m_band = Matrix.Translation((0.0, 0.004, z)) @ Matrix.Diagonal((w, d, 0.036, 1.0))
        bmesh.ops.create_cube(bm, size=2.0, matrix=m_band)
    for side in (-1.0, 1.0):
        m_sh = Matrix.Translation((side * 0.188, 0.006, 1.378)) @ Euler((0.0, side * 0.30, 0.0)).to_matrix().to_4x4() @ Matrix.Diagonal((0.072, 0.086, 0.028, 1.0))
        bmesh.ops.create_cube(bm, size=2.0, matrix=m_sh)
        m_str = Matrix.Translation((side * 0.105, 0.004, 1.430)) @ Matrix.Diagonal((0.026, 0.110, 0.018, 1.0))
        bmesh.ops.create_cube(bm, size=2.0, matrix=m_str)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.012, segments=2, affect='EDGES', clamp_overlap=True)
    return finalize_bm_obj("Cloth_Torso_BambooArmor", bm, mat, 3.2)
def build_iron_cuirass(mat):
    bm = bmesh.new()
    add_sculpt_part(bm, (0.0, -0.026, 1.245), (0.168, 0.118, 0.215), (0.0, 0.0, 0.0), 3)
    add_sculpt_part(bm, (0.0, 0.030, 1.245), (0.164, 0.112, 0.210), (0.0, 0.0, 0.0), 3)
    for z in (1.03, 1.14, 1.38):
        m_b = Matrix.Translation((0.0, 0.004, z)) @ Matrix.Diagonal((0.168, 0.128, 0.022, 1.0))
        bmesh.ops.create_cube(bm, size=2.0, matrix=m_b)
    for side in (-1.0, 1.0):
        add_sculpt_part(bm, (side * 0.196, 0.006, 1.372), (0.086, 0.094, 0.068), (0.0, side * 0.32, 0.0), 2)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.008, segments=1, affect='EDGES', clamp_overlap=True)
    return finalize_bm_obj("Cloth_Torso_IronCuirass", bm, mat, 2.5)
def build_hide_pants(body_obj, mat):
    return duplicate_body_shell(body_obj, "Cloth_Legs_HidePants", lambda c: 0.12 < c.z < 0.99 and abs(c.x) < 0.22, 0.020, 0.016, mat, 7)
def build_iron_greaves(body_obj, mat):
    base = duplicate_body_shell(body_obj, "GreavesBase", lambda c: 0.12 < c.z < 0.99 and abs(c.x) < 0.22, 0.016, 0.013, mat, 6)
    bm = bmesh.new()
    for side in (-1.0, 1.0):
        add_sculpt_part(bm, (side * 0.112, -0.024, 0.68), (0.092, 0.078, 0.145), (0.0, 0.0, 0.0), 2)
        add_sculpt_part(bm, (side * 0.108, -0.036, 0.46), (0.068, 0.056, 0.062), (0.0, 0.0, 0.0), 2)
        add_sculpt_part(bm, (side * 0.108, -0.026, 0.28), (0.066, 0.064, 0.132), (0.0, 0.0, 0.0), 2)
    plates = finalize_bm_obj("GreavesPlates", bm, mat, 3.0)
    return join_objects("Cloth_Legs_IronGreaves", [base, plates], mat, 2.8)
def build_fur_boots(body_obj, mat):
    base = duplicate_body_shell(body_obj, "FurBootsBase", lambda c: c.z < 0.24, 0.014, 0.018, mat, 5)
    bm = bmesh.new()
    for side in (-1.0, 1.0):
        add_sculpt_part(bm, (side * 0.108, 0.010, 0.242), (0.072, 0.078, 0.036), (0.0, 0.0, 0.0), 2)
    cuff = finalize_bm_obj("FurBootsCuff", bm, mat, 2.5)
    return join_objects("Cloth_Feet_FurBoots", [base, cuff], mat, 2.6)
def build_iron_boots(body_obj, mat):
    base = duplicate_body_shell(body_obj, "IronBootsBase", lambda c: c.z < 0.21, 0.012, 0.016, mat, 4)
    bm = bmesh.new()
    for side in (-1.0, 1.0):
        add_sculpt_part(bm, (side * 0.108, -0.095, 0.048), (0.062, 0.088, 0.038), (0.0, 0.0, 0.0), 2)
        add_sculpt_part(bm, (side * 0.108, 0.008, 0.210), (0.064, 0.072, 0.026), (0.0, 0.0, 0.0), 2)
    caps = finalize_bm_obj("IronBootsCaps", bm, mat, 3.0)
    return join_objects("Cloth_Feet_IronBoots", [base, caps], mat, 3.0)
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
            p0, p1 = pts[i], pts[i + 1]
            mid = (p0 + p1) * 0.5
            d = p1 - p0
            rot = d.to_track_quat('Z', 'X').to_matrix().to_4x4()
            m_seg = Matrix.Translation(mid) @ rot @ Matrix.Diagonal((0.020, 0.008, d.length * 0.54, 1.0))
            bmesh.ops.create_cube(bm, size=2.0, matrix=m_seg)
    return finalize_bm_obj("Cloth_Back_BambooPack", bm, pack_mat, 3.0)
def build_hide_pack(pack_mat):
    bm = bmesh.new()
    m_main = Matrix.Translation((0.0, 0.195, 1.20)) @ Matrix.Diagonal((0.195, 0.128, 0.245, 1.0))
    bmesh.ops.create_cube(bm, size=2.0, matrix=m_main)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.055, segments=3, affect='EDGES', clamp_overlap=True)
    m_roll = Matrix.Translation((0.0, 0.185, 1.475)) @ Euler((0.0, math.pi * 0.5, 0.0)).to_matrix().to_4x4() @ Matrix.Diagonal((0.068, 0.068, 0.215, 1.0))
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=20, radius1=1.0, radius2=1.0, depth=2.0, matrix=m_roll)
    for side in (-1.0, 1.0):
        m_pkt = Matrix.Translation((side * 0.215, 0.195, 1.15)) @ Matrix.Diagonal((0.042, 0.088, 0.120, 1.0))
        bmesh.ops.create_cube(bm, size=2.0, matrix=m_pkt)
        pts = [
            Vector((side * 0.122, 0.155, 1.40)),
            Vector((side * 0.124, 0.040, 1.452)),
            Vector((side * 0.120, -0.082, 1.400)),
            Vector((side * 0.124, -0.132, 1.24)),
            Vector((side * 0.128, -0.112, 1.07)),
            Vector((side * 0.136, 0.120, 1.04)),
        ]
        for i in range(len(pts) - 1):
            p0, p1 = pts[i], pts[i + 1]
            mid = (p0 + p1) * 0.5
            d = p1 - p0
            rot = d.to_track_quat('Z', 'X').to_matrix().to_4x4()
            m_seg = Matrix.Translation(mid) @ rot @ Matrix.Diagonal((0.024, 0.010, d.length * 0.55, 1.0))
            bmesh.ops.create_cube(bm, size=2.0, matrix=m_seg)
    return finalize_bm_obj("Cloth_Back_HidePack", bm, pack_mat, 2.8)
def build_character_objects():
    skin_tex = make_skin_texture("skin_albedo")
    loin_tex = make_woven_texture("loin_albedo", (0.76, 0.72, 0.66), (0.94, 0.90, 0.84), 24.0, 24.0)
    hat_tex = make_woven_texture("hat_albedo", (0.17, 0.25, 0.08), (0.35, 0.38, 0.14), 16.0, 28.0)
    vest_tex = make_woven_texture("vest_albedo", (0.28, 0.20, 0.11), (0.44, 0.32, 0.18), 22.0, 14.0)
    wraps_tex = make_woven_texture("wraps_albedo", (0.23, 0.19, 0.14), (0.36, 0.30, 0.22), 18.0, 26.0)
    sandal_tex = make_woven_texture("sandal_albedo", (0.18, 0.11, 0.06), (0.31, 0.20, 0.11), 20.0, 20.0)
    pack_tex = make_woven_texture("pack_albedo", (0.33, 0.26, 0.12), (0.50, 0.40, 0.19), 26.0, 10.0)
    turban_tex = make_woven_texture("turban_albedo", (0.68, 0.59, 0.44), (0.88, 0.81, 0.67), 22.0, 22.0)
    fur_tex = make_fur_texture("fur_albedo", (0.16, 0.11, 0.08), (0.34, 0.25, 0.18))
    bamboo_armor_tex = make_woven_texture("bamboo_armor_albedo", (0.29, 0.25, 0.11), (0.48, 0.41, 0.19), 8.0, 32.0)
    iron_tex = make_iron_texture("iron_armor_albedo", (0.20, 0.22, 0.25), (0.44, 0.47, 0.52))
    hide_pack_tex = make_fur_texture("hide_pack_albedo", (0.22, 0.13, 0.08), (0.38, 0.24, 0.14))
    skin_mat = make_tex_mat("SkinMat", skin_tex, 0.62)
    hair_mat = make_color_mat("HairMat", (0.88, 0.88, 0.88, 1.0), 0.80)
    eye_mat = make_color_mat("EyeMat", (0.88, 0.88, 0.88, 1.0), 0.16)
    sclera_mat = make_color_mat("ScleraMat", (0.88, 0.86, 0.82, 1.0), 0.25)
    loin_mat = make_tex_mat("BaseLoinMat", loin_tex, 0.86)
    hat_mat = make_tex_mat("LeafHatMat", hat_tex, 0.72)
    vest_mat = make_tex_mat("FiberVestMat", vest_tex, 0.82)
    wraps_mat = make_tex_mat("ClothWrapsMat", wraps_tex, 0.86)
    sandal_mat = make_tex_mat("SandalsMat", sandal_tex, 0.74)
    pack_mat = make_tex_mat("BambooPackMat", pack_tex, 0.64)
    turban_mat = make_tex_mat("DesertTurbanMat", turban_tex, 0.82)
    fur_mat = make_tex_mat("FurCoatMat", fur_tex, 0.88)
    bamboo_armor_mat = make_tex_mat("BambooArmorMat", bamboo_armor_tex, 0.58)
    iron_mat = make_tex_mat("IronArmorMat", iron_tex, 0.36, 0.78)
    hide_pack_mat = make_tex_mat("HidePackMat", hide_pack_tex, 0.74)
    body = build_sculpted_body(skin_mat)
    eyes = build_eyes_and_brows(eye_mat, sclera_mat, hair_mat)
    hairs = build_hair_variants(body, hair_mat)
    beards = build_beard_variants(hair_mat)
    loin = duplicate_body_shell(body, "Survivor_BaseLoincloth", lambda c: 0.74 < c.z < 0.99 and abs(c.x) < 0.195, 0.008, 0.011, loin_mat, 8)
    res = {
        "body": body,
        "eyes": eyes,
        "loin": loin,
        "hat": build_leaf_hat(hat_mat),
        "desert_turban": build_desert_turban(turban_mat),
        "fur_hood": build_fur_hood(fur_mat),
        "iron_helm": build_iron_helm(iron_mat),
        "vest": duplicate_body_shell(body, "Cloth_Torso_FiberVest", lambda c: 0.98 < c.z < 1.43 and abs(c.x) < 0.190, 0.013, 0.014, vest_mat, 8),
        "hide_coat": build_hide_coat(body, fur_mat),
        "bamboo_armor": build_bamboo_armor(bamboo_armor_mat),
        "iron_cuirass": build_iron_cuirass(iron_mat),
        "wraps": duplicate_body_shell(body, "Cloth_Legs_ClothWraps", lambda c: 0.44 < c.z < 0.99 and abs(c.x) < 0.21, 0.017, 0.012, wraps_mat, 8),
        "hide_pants": build_hide_pants(body, fur_mat),
        "iron_greaves": build_iron_greaves(body, iron_mat),
        "sandals": duplicate_body_shell(body, "Cloth_Feet_Sandals", lambda c: c.z < 0.095, 0.008, 0.012, sandal_mat, 5),
        "fur_boots": build_fur_boots(body, fur_mat),
        "iron_boots": build_iron_boots(body, iron_mat),
        "pack": build_backpack(pack_mat),
        "hide_pack": build_hide_pack(hide_pack_mat),
    }
    res.update(hairs)
    res.update(beards)
    return res
def smooth_step(a, b, x):
    if b <= a:
        return 1.0 if x >= b else 0.0
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)
def normalize_weights(wdict):
    clean = {k: v for k, v in wdict.items() if v > 0.002}
    if not clean:
        return {"Hips": 1.0}
    total = sum(clean.values())
    return {k: v / total for k, v in clean.items()}
def compute_body_weights(co):
    x, y, z = co.x, co.y, co.z
    ax = abs(x)
    w = {}
    if z >= 1.48:
        t = smooth_step(1.44, 1.54, z)
        w["Head"] = t
        w["Chest"] = 1.0 - t
        return normalize_weights(w)
    if ax > 0.165 and z > 0.72:
        side = "R" if x > 0.0 else "L"
        arm_blend = smooth_step(0.155, 0.210, ax)
        if z >= 1.06:
            elbow = smooth_step(1.02, 1.10, z)
            w["UpperArm_" + side] = arm_blend * elbow
            w["Forearm_" + side] = arm_blend * (1.0 - elbow)
        else:
            wrist = smooth_step(0.79, 0.85, z)
            w["Forearm_" + side] = arm_blend * wrist
            w["Hand_" + side] = arm_blend * (1.0 - wrist)
        torso_w = 1.0 - arm_blend
        if torso_w > 0.01:
            t_ch = smooth_step(1.18, 1.30, z)
            w["Chest"] = torso_w * t_ch
            w["Spine"] = torso_w * (1.0 - t_ch)
        return normalize_weights(w)
    if z < 0.89:
        side = "R" if x > 0.0 else "L"
        hip_t = smooth_step(0.84, 0.94, z)
        leg_w = 1.0 - hip_t
        if hip_t > 0.01:
            w["Hips"] = hip_t
        if leg_w > 0.01:
            if z >= 0.47:
                knee = smooth_step(0.42, 0.52, z)
                w["Thigh_" + side] = leg_w * knee
                w["Shin_" + side] = leg_w * (1.0 - knee)
            else:
                ankle = smooth_step(0.06, 0.13, z)
                w["Shin_" + side] = leg_w * ankle
                w["Foot_" + side] = leg_w * (1.0 - ankle)
        return normalize_weights(w)
    if z < 1.06:
        t = smooth_step(1.00, 1.11, z)
        w["Hips"] = 1.0 - t
        w["Spine"] = t
    elif z < 1.26:
        t = smooth_step(1.18, 1.30, z)
        w["Spine"] = 1.0 - t
        w["Chest"] = t
    else:
        t = smooth_step(1.44, 1.54, z)
        w["Chest"] = 1.0 - t
        w["Head"] = t
    return normalize_weights(w)
def build_armature_and_skin(objs):
    bone_defs = [
        ("Hips", None, (0.0, 0.005, 0.90), (0.0, 0.008, 1.06)),
        ("Spine", "Hips", (0.0, 0.008, 1.06), (0.0, 0.004, 1.24)),
        ("Chest", "Spine", (0.0, 0.004, 1.24), (0.0, 0.002, 1.48)),
        ("Head", "Chest", (0.0, 0.002, 1.48), (0.0, 0.004, 1.74)),
        ("UpperArm_L", "Chest", (-0.185, 0.008, 1.36), (-0.272, 0.018, 1.06)),
        ("Forearm_L", "UpperArm_L", (-0.272, 0.018, 1.06), (-0.312, -0.035, 0.81)),
        ("Hand_L", "Forearm_L", (-0.312, -0.035, 0.81), (-0.315, -0.045, 0.72)),
        ("UpperArm_R", "Chest", (0.185, 0.008, 1.36), (0.272, 0.018, 1.06)),
        ("Forearm_R", "UpperArm_R", (0.272, 0.018, 1.06), (0.312, -0.035, 0.81)),
        ("Hand_R", "Forearm_R", (0.312, -0.035, 0.81), (0.315, -0.045, 0.72)),
        ("Thigh_L", "Hips", (-0.102, 0.006, 0.89), (-0.108, -0.012, 0.47)),
        ("Shin_L", "Thigh_L", (-0.108, -0.012, 0.47), (-0.108, 0.008, 0.08)),
        ("Foot_L", "Shin_L", (-0.108, 0.008, 0.08), (-0.108, -0.140, 0.035)),
        ("Thigh_R", "Hips", (0.102, 0.006, 0.89), (0.108, -0.012, 0.47)),
        ("Shin_R", "Thigh_R", (0.108, -0.012, 0.47), (0.108, 0.008, 0.08)),
        ("Foot_R", "Shin_R", (0.108, 0.008, 0.08), (0.108, -0.140, 0.035)),
    ]
    arm_data = bpy.data.armatures.new("SurvivorRig")
    arm_obj = bpy.data.objects.new("SurvivorRig", arm_data)
    bpy.context.collection.objects.link(arm_obj)
    bpy.ops.object.select_all(action='DESELECT')
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode='EDIT')
    eb_map = {}
    for bname, pname, head, tail in bone_defs:
        eb = arm_data.edit_bones.new(bname)
        eb.head = Vector(head)
        eb.tail = Vector(tail)
        if pname and pname in eb_map:
            eb.parent = eb_map[pname]
        eb_map[bname] = eb
    bpy.ops.object.mode_set(mode='OBJECT')
    mesh_list = []
    for k, val in objs.items():
        if isinstance(val, list):
            for sub in val:
                if sub is not None and sub.type == 'MESH' and sub not in mesh_list:
                    mesh_list.append(sub)
        elif val is not None and val.type == 'MESH' and val not in mesh_list:
            mesh_list.append(val)
    for o in bpy.context.scene.objects:
        if o.type == 'MESH' and o not in mesh_list:
            mesh_list.append(o)
    for obj in mesh_list:
        nm = obj.name
        obj.parent = arm_obj
        mod = obj.modifiers.new("Armature", 'ARMATURE')
        mod.object = arm_obj
        vg_map = {}
        for bname, _, _, _ in bone_defs:
            vg_map[bname] = obj.vertex_groups.new(name=bname)
        is_head_only = (
            "Eyes" in nm or "Sclera" in nm or "Brows" in nm
            or "Hair" in nm or "Beard" in nm or "Cloth_Head_" in nm
        )
        is_back_only = "Cloth_Back_" in nm
        for v in obj.data.vertices:
            if is_head_only:
                vg_map["Head"].add([v.index], 1.0, 'REPLACE')
            elif is_back_only:
                vg_map["Chest"].add([v.index], 1.0, 'REPLACE')
            else:
                co = obj.matrix_world @ v.co
                wd = compute_body_weights(co)
                for bname, wt in wd.items():
                    vg_map[bname].add([v.index], wt, 'REPLACE')
    return arm_obj
def export_character_glb():
    clear_scene()
    objs = build_character_objects()
    build_armature_and_skin(objs)
    os.makedirs(os.path.dirname(CHAR_PATH), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=CHAR_PATH, export_format='GLB', export_materials='EXPORT', export_skins=True, export_yup=True)
def render_clothing_icons():
    os.makedirs(ICON_DIR, exist_ok=True)
    cloth_keys = [
        ("desert_turban", "icon_desert_turban.png"),
        ("fur_hood", "icon_fur_hood.png"),
        ("iron_helm", "icon_iron_helm.png"),
        ("hide_coat", "icon_hide_coat.png"),
        ("bamboo_armor", "icon_bamboo_armor.png"),
        ("iron_cuirass", "icon_iron_cuirass.png"),
        ("hide_pants", "icon_hide_pants.png"),
        ("iron_greaves", "icon_iron_greaves.png"),
        ("fur_boots", "icon_fur_boots.png"),
        ("iron_boots", "icon_iron_boots.png"),
        ("hide_pack", "icon_hide_pack.png"),
    ]
    clear_scene()
    objs = build_character_objects()
    for k, o in objs.items():
        if isinstance(o, list):
            for sub in o:
                sub.hide_render = True
        else:
            o.hide_render = True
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
    cam_o = bpy.data.objects.new("ICam", cam_d)
    bpy.context.collection.objects.link(cam_o)
    scene.camera = cam_o
    world = bpy.data.worlds.new("IW")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.78, 0.80, 0.82, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.95
    scene.world = world
    key_l = bpy.data.lights.new("Key", type='SUN')
    key_l.energy = 3.2
    key_o = bpy.data.objects.new("Key", key_l)
    bpy.context.collection.objects.link(key_o)
    key_o.rotation_euler = (math.radians(38), math.radians(-20), math.radians(24))
    fill_l = bpy.data.lights.new("Fill", type='SUN')
    fill_l.energy = 1.4
    fill_o = bpy.data.objects.new("Fill", fill_l)
    bpy.context.collection.objects.link(fill_o)
    fill_o.rotation_euler = (math.radians(52), math.radians(150), 0.0)
    for key, iname in cloth_keys:
        keep = objs[key]
        keep.hide_render = False
        bpy.context.view_layer.update()
        min_v = [1e9, 1e9, 1e9]
        max_v = [-1e9, -1e9, -1e9]
        for corner in keep.bound_box:
            wc = keep.matrix_world @ Vector(corner)
            for idx in range(3):
                min_v[idx] = min(min_v[idx], wc[idx])
                max_v[idx] = max(max_v[idx], wc[idx])
        cx, cy, cz = (min_v[0] + max_v[0]) * 0.5, (min_v[1] + max_v[1]) * 0.5, (min_v[2] + max_v[2]) * 0.5
        span = max(max_v[0] - min_v[0], max_v[1] - min_v[1], max_v[2] - min_v[2], 0.14)
        cam_d.ortho_scale = span * 1.28
        back_mult = 2.0 if key == "hide_pack" else -2.0
        cam_o.location = (cx + span * 1.0, cy + span * back_mult, cz + span * 0.72)
        cam_o.rotation_euler = (Vector((cx, cy, cz)) - cam_o.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = os.path.join(ICON_DIR, iname)
        bpy.ops.render.render(write_still=True)
        keep.hide_render = True
def main():
    export_character_glb()
    if "--glb-only" not in sys.argv:
        render_clothing_icons()
    print("CHARACTER_SCULPTED_V3_RIGGED_COMPLETE")
if __name__ == "__main__":
    main()
