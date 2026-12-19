import bpy
import bmesh
import math
import os
import random
from mathutils import Vector, Matrix
ENV_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Environment"
PICKUP_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Pickups"
FOL_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Foliage"
ICON_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Icons"
BARK_ALB = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Environment\Bark_Albedo.jpg"
BARK_NRM = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Environment\Bark_Normal.png"
ROCK_ALB = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Terrain\Bedrock_Albedo.jpg"
ROCK_NRM = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Terrain\Bedrock_Normal.png"
PREVIEW_PNG = r"C:\IndusBuilderSimulator\Temp\foliage_v2_preview.png"
def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def set_mat(obj, mat):
    if obj.data.materials:
        obj.data.materials[0] = mat
    else:
        obj.data.materials.append(mat)
def ensure_uv_and_export_obj(name, bm, mat, smooth=True, force_up_normals=False, radial_normal_center=None):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = smooth
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    if force_up_normals and len(me.vertices) > 0:
        me.normals_split_custom_set_from_vertices([(0.0, 0.0, 1.0)] * len(me.vertices))
    elif radial_normal_center is not None and len(me.vertices) > 0:
        c = Vector(radial_normal_center)
        nrms = []
        for v in me.vertices:
            d = (v.co - c)
            if d.length < 1e-4:
                nrms.append((0.0, 0.0, 1.0))
            else:
                d = (d.normalized() * 0.55 + Vector((0.0, 0.0, 0.85))).normalized()
                nrms.append((d.x, d.y, d.z))
        me.normals_split_custom_set_from_vertices(nrms)
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    set_mat(obj, mat)
    return obj
def make_textured_pbr_mat(name, alb_path, nrm_path=None, rough=0.82, uv_scale=1.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = rough
    if os.path.exists(alb_path):
        tex = nt.nodes.new("ShaderNodeTexImage")
        img = bpy.data.images.load(alb_path, check_existing=True)
        img.pack()
        tex.image = img
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    else:
        bsdf.inputs["Base Color"].default_value = (0.28, 0.21, 0.14, 1.0)
    if nrm_path and os.path.exists(nrm_path):
        ntex = nt.nodes.new("ShaderNodeTexImage")
        nimg = bpy.data.images.load(nrm_path, check_existing=True)
        nimg.colorspace_settings.name = 'Non-Color'
        nimg.pack()
        ntex.image = nimg
        nmap = nt.nodes.new("ShaderNodeNormalMap")
        nmap.inputs["Strength"].default_value = 0.85
        nt.links.new(ntex.outputs["Color"], nmap.inputs["Color"])
        nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat
def make_alpha_card_mat(name, tex_path, rough=0.62, clip=0.35):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    mat.use_backface_culling = False
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = rough
    if os.path.exists(tex_path):
        tex = nt.nodes.new("ShaderNodeTexImage")
        img = bpy.data.images.load(tex_path, check_existing=True)
        img.pack()
        tex.image = img
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
        nt.links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
    if hasattr(mat, "blend_method"):
        mat.blend_method = 'CLIP'
        mat.alpha_threshold = clip
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat
def make_color_mat(name, rgba, rough=0.58):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = rough
    return mat
def setup_atlas_render(out_path, res=1024, ortho_h=1.05):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 10
    scene.cycles.use_denoising = True
    scene.render.resolution_x = res
    scene.render.resolution_y = res
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    scene.view_settings.view_transform = 'Standard'
    cam_data = bpy.data.cameras.new("AtlasCam")
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = ortho_h
    cam_obj = bpy.data.objects.new("AtlasCam", cam_data)
    bpy.context.collection.objects.link(cam_obj)
    cam_obj.location = (0.0, 0.0, 3.0)
    cam_obj.rotation_euler = (0.0, 0.0, 0.0)
    scene.camera = cam_obj
    world = bpy.data.worlds.new("AtlasWorld")
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value = (0.85, 0.90, 0.80, 1.0)
    bg.inputs["Strength"].default_value = 0.95
    scene.world = world
    sun_d = bpy.data.lights.new("Sun", type='SUN')
    sun_d.energy = 2.4
    sun_o = bpy.data.objects.new("Sun", sun_d)
    bpy.context.collection.objects.link(sun_o)
    sun_o.rotation_euler = (math.radians(28.0), math.radians(-18.0), math.radians(15.0))
    scene.render.filepath = out_path
def add_leaf_blade(bm, base, dir_vec, side_vec, length, width, arch, segs=5):
    prev_l = None
    prev_r = None
    for i in range(segs + 1):
        t = i / float(segs)
        w = width * math.sin(max(0.0, min(1.0, t)) * math.pi * 0.92 + 0.08) * (1.0 - t * 0.55)
        if i == segs:
            w = 0.001
        c = base + dir_vec * (length * t) + Vector((0.0, 0.0, math.sin(t * math.pi) * arch - t * t * arch * 0.6))
        vl = bm.verts.new(c - side_vec * w)
        vr = bm.verts.new(c + side_vec * w)
        if prev_l is not None:
            bm.faces.new((prev_l, prev_r, vr, vl))
        prev_l = vl
        prev_r = vr
def render_palm_frond_atlas():
    clear_scene()
    os.makedirs(FOL_DIR, exist_ok=True)
    out = os.path.join(FOL_DIR, "palm_frond_atlas.png")
    setup_atlas_render(out, 1024, 1.12)
    stem_mat = make_color_mat("PalmStem", (0.14, 0.24, 0.06, 1.0), 0.66)
    leaf_mat = make_color_mat("PalmLeaf", (0.10, 0.28, 0.055, 1.0), 0.52)
    bm_s = bmesh.new()
    add_leaf_blade(bm_s, Vector((0.0, -0.52, 0.0)), Vector((0.0, 1.0, 0.0)), Vector((1.0, 0.0, 0.0)), 1.02, 0.016, 0.0, 10)
    ensure_uv_and_export_obj("FrondStem", bm_s, stem_mat)
    bm_l = bmesh.new()
    rng = random.Random(12)
    for i in range(25):
        t = 0.08 + (i / 24.0) * 0.88
        y = -0.52 + t * 1.0
        llen = 0.44 * math.sin(t * math.pi * 0.92 + 0.14) * rng.uniform(0.86, 1.08)
        for sgn in (-1.0, 1.0):
            ang = math.radians(52.0 + t * 28.0 + rng.uniform(-5.0, 5.0))
            dv = Vector((sgn * math.sin(ang), math.cos(ang), 0.0)).normalized()
            sv = Vector((-dv.y, dv.x, 0.0)).normalized()
            add_leaf_blade(bm_l, Vector((sgn * 0.008, y, 0.002)), dv, sv, llen, 0.019 * (1.0 - t * 0.25), 0.01, 5)
    ensure_uv_and_export_obj("FrondLeaves", bm_l, leaf_mat)
    bpy.ops.render.render(write_still=True)
def render_bamboo_leaf_atlas():
    clear_scene()
    out = os.path.join(FOL_DIR, "bamboo_leaf_atlas.png")
    setup_atlas_render(out, 1024, 1.08)
    stem_mat = make_color_mat("BTwig", (0.18, 0.27, 0.08, 1.0), 0.65)
    leaf_mat = make_color_mat("BLeaf", (0.14, 0.34, 0.08, 1.0), 0.48)
    bm_s = bmesh.new()
    add_leaf_blade(bm_s, Vector((0.0, -0.48, 0.0)), Vector((0.0, 1.0, 0.0)), Vector((1.0, 0.0, 0.0)), 0.92, 0.007, 0.0, 8)
    ensure_uv_and_export_obj("TwigStem", bm_s, stem_mat)
    bm_l = bmesh.new()
    rng = random.Random(34)
    nodes = [(-0.25, 4), (-0.06, 5), (0.12, 6), (0.30, 5), (0.43, 4)]
    for ny, cnt in nodes:
        for k in range(cnt):
            side = -1.0 if k % 2 == 0 else 1.0
            if k == cnt - 1 and cnt % 2 == 1:
                side = rng.uniform(-0.35, 0.35)
            ang = math.radians(side * rng.uniform(22.0, 74.0))
            dv = Vector((math.sin(ang), math.cos(ang), 0.0)).normalized()
            sv = Vector((-dv.y, dv.x, 0.0)).normalized()
            llen = rng.uniform(0.24, 0.40)
            lw = rng.uniform(0.026, 0.038)
            add_leaf_blade(bm_l, Vector((0.0, ny + rng.uniform(-0.04, 0.04), rng.uniform(-0.01, 0.02))), dv, sv, llen, lw, 0.015, 5)
    ensure_uv_and_export_obj("TwigLeaves", bm_l, leaf_mat)
    bpy.ops.render.render(write_still=True)
def render_fern_atlas():
    clear_scene()
    out = os.path.join(FOL_DIR, "fern_frond_atlas.png")
    setup_atlas_render(out, 1024, 1.1)
    stem_mat = make_color_mat("FStem", (0.10, 0.22, 0.05, 1.0), 0.62)
    leaf_mat = make_color_mat("FLeaf", (0.09, 0.31, 0.065, 1.0), 0.50)
    bm_s = bmesh.new()
    add_leaf_blade(bm_s, Vector((0.0, -0.52, 0.0)), Vector((0.0, 1.0, 0.0)), Vector((1.0, 0.0, 0.0)), 1.02, 0.011, 0.0, 8)
    ensure_uv_and_export_obj("FernStem", bm_s, stem_mat)
    bm_l = bmesh.new()
    for i in range(19):
        t = 0.12 + (i / 18.0) * 0.84
        y = -0.50 + t * 0.98
        llen = 0.36 * math.sin(t * math.pi * 0.95 + 0.12)
        for sgn in (-1.0, 1.0):
            ang = math.radians(66.0 + t * 14.0)
            dv = Vector((sgn * math.sin(ang), math.cos(ang), 0.0)).normalized()
            sv = Vector((-dv.y, dv.x, 0.0)).normalized()
            add_leaf_blade(bm_l, Vector((0.0, y, 0.002)), dv, sv, llen, 0.030 * (1.0 - t * 0.35), 0.008, 4)
    ensure_uv_and_export_obj("FernLeaves", bm_l, leaf_mat)
    bpy.ops.render.render(write_still=True)
def render_bush_leaf_atlas():
    clear_scene()
    os.makedirs(FOL_DIR, exist_ok=True)
    out = os.path.join(FOL_DIR, "bush_leaf_atlas.png")
    setup_atlas_render(out, 1024, 1.05)
    stem_mat = make_color_mat("BushTwig", (0.14, 0.11, 0.065, 1.0), 0.78)
    leaf_dark = make_color_mat("BushLeafDark", (0.095, 0.165, 0.052, 1.0), 0.62)
    leaf_mid = make_color_mat("BushLeafMid", (0.145, 0.235, 0.075, 1.0), 0.56)
    leaf_tip = make_color_mat("BushLeafTip", (0.215, 0.295, 0.105, 1.0), 0.54)
    bm_s = bmesh.new()
    rng = random.Random(108)
    add_leaf_blade(bm_s, Vector((0.0, -0.48, -0.01)), Vector((0.02, 1.0, 0.0)).normalized(), Vector((1.0, 0.0, 0.0)), 0.86, 0.012, 0.0, 7)
    for side, sy, ang_d, ln in ((-1.0, -0.26, 36.0, 0.44), (1.0, -0.18, 38.0, 0.42), (-1.0, 0.04, 42.0, 0.36), (1.0, 0.10, 40.0, 0.34)):
        ang = math.radians(side * ang_d)
        dv = Vector((math.sin(ang), math.cos(ang), 0.0)).normalized()
        sv = Vector((-dv.y, dv.x, 0.0)).normalized()
        add_leaf_blade(bm_s, Vector((0.0, sy, -0.008)), dv, sv, ln, 0.008, 0.0, 5)
    ensure_uv_and_export_obj("BushTwigStems", bm_s, stem_mat)
    bms = [bmesh.new(), bmesh.new(), bmesh.new()]
    clusters = [
        (0.0, -0.26, 6, 0.20, 0.095),
        (-0.20, -0.04, 7, 0.21, 0.092),
        (0.20, 0.02, 7, 0.21, 0.092),
        (0.0, 0.08, 8, 0.22, 0.098),
        (-0.14, 0.25, 7, 0.19, 0.086),
        (0.14, 0.28, 7, 0.19, 0.086),
        (0.0, 0.38, 6, 0.17, 0.080),
    ]
    for cx, cy, cnt, llen_base, lw_base in clusters:
        for k in range(cnt):
            m_idx = (k + int((cy + 0.5) * 3.0)) % 3
            ang = math.radians(rng.uniform(-78.0, 78.0))
            dv = Vector((math.sin(ang), math.cos(ang), 0.0)).normalized()
            sv = Vector((-dv.y, dv.x, 0.0)).normalized()
            ox = cx + rng.uniform(-0.06, 0.06)
            oy = cy + rng.uniform(-0.05, 0.05)
            oz = m_idx * 0.012 + rng.uniform(0.0, 0.01)
            add_leaf_blade(bms[m_idx], Vector((ox, oy, oz)), dv, sv, llen_base * rng.uniform(0.82, 1.15), lw_base * rng.uniform(0.78, 1.12), 0.014, 5)
    for idx, (bm_l, mat_l) in enumerate(zip(bms, (leaf_dark, leaf_mid, leaf_tip))):
        ensure_uv_and_export_obj(f"BushLeaves_{idx}", bm_l, mat_l)
    bpy.ops.render.render(write_still=True)
def render_grass_atlas():
    clear_scene()
    out = os.path.join(FOL_DIR, "jungle_grass_atlas.png")
    setup_atlas_render(out, 1024, 1.0)
    scene = bpy.context.scene
    scene.camera.location = (0.0, -3.0, 0.44)
    scene.camera.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    mat_dark = make_color_mat("GrassDark", (0.105, 0.145, 0.055, 1.0), 0.68)
    mat_mid = make_color_mat("GrassOlive", (0.175, 0.220, 0.082, 1.0), 0.64)
    mat_dry = make_color_mat("GrassDry", (0.275, 0.275, 0.115, 1.0), 0.70)
    rng = random.Random(77)
    for m_idx, mat in enumerate((mat_dark, mat_mid, mat_dry)):
        bm = bmesh.new()
        cnt = 14 if m_idx == 0 else (15 if m_idx == 1 else 7)
        for _ in range(cnt):
            bx = rng.uniform(-0.34, 0.34)
            h = rng.uniform(0.30, 0.64) if m_idx == 0 else (rng.uniform(0.40, 0.80) if m_idx == 1 else rng.uniform(0.48, 0.88))
            lean = rng.uniform(-0.24, 0.24)
            w_base = rng.uniform(0.011, 0.020)
            prev_l = prev_r = None
            segs = 6
            for s in range(segs + 1):
                t = s / float(segs)
                w = w_base * (1.0 - t * 0.94)
                cx = bx + lean * (t * t)
                cz = h * t - abs(lean) * 0.22 * (t * t)
                cy = m_idx * 0.035 + rng.uniform(-0.005, 0.005)
                vl = bm.verts.new((cx - w, cy, cz))
                vr = bm.verts.new((cx + w, cy, cz))
                if prev_l is not None:
                    bm.faces.new((prev_l, prev_r, vr, vl))
                prev_l = vl
                prev_r = vr
        ensure_uv_and_export_obj(f"GrassLayer_{m_idx}", bm, mat)
    bpy.ops.render.render(write_still=True)
def add_tube_with_uv(bm, uv_layer, points, radii, segs=12, v_scale=1.0, ring_bulge=0.0, cap_bottom=False):
    rings = []
    v_acc = 0.0
    for idx, p in enumerate(points):
        if idx > 0:
            v_acc += (p - points[idx - 1]).length * v_scale
        if idx == 0:
            tang = (points[1] - points[0]).normalized()
        elif idx == len(points) - 1:
            tang = (points[-1] - points[-2]).normalized()
        else:
            tang = (points[idx + 1] - points[idx - 1]).normalized()
        ref = Vector((1.0, 0.0, 0.0)) if abs(tang.x) < 0.85 else Vector((0.0, 1.0, 0.0))
        right = tang.cross(ref).normalized()
        fwd = right.cross(tang).normalized()
        rad = radii[idx]
        if ring_bulge > 0.0 and idx % 2 == 1:
            rad *= (1.0 + ring_bulge)
        rv = []
        for s in range(segs + 1):
            a = (s / float(segs)) * 2.0 * math.pi
            co = p + (right * math.cos(a) + fwd * math.sin(a)) * rad
            rv.append((bm.verts.new(co), s / float(segs), v_acc))
        rings.append(rv)
    for ir in range(len(rings) - 1):
        for s in range(segs):
            v0, u0, y0 = rings[ir][s]
            v1, u1, y1 = rings[ir][s + 1]
            v2, u2, y2 = rings[ir + 1][s + 1]
            v3, u3, y3 = rings[ir + 1][s]
            f = bm.faces.new((v0, v1, v2, v3))
            uvs = ((u0, y0), (u1, y1), (u2, y2), (u3, y3))
            for loop, uv in zip(f.loops, uvs):
                loop[uv_layer].uv = uv
    if cap_bottom and len(rings) > 0:
        c_bot = bm.verts.new(points[0])
        for s in range(segs):
            v0 = rings[0][s][0]
            v1 = rings[0][s + 1][0]
            f = bm.faces.new((v1, v0, c_bot))
            for loop in f.loops:
                loop[uv_layer].uv = (0.5, 0.5)
def add_arched_frond_card(bm, uv_layer, origin, yaw, pitch, length, width, droop, segs=6):
    ca = math.cos(yaw)
    sa = math.sin(yaw)
    fwd = Vector((ca, sa, 0.0))
    side = Vector((-sa, ca, 0.0))
    prev_l = prev_m = prev_r = None
    for i in range(segs + 1):
        t = i / float(segs)
        arch_z = math.sin(pitch) * length * t - droop * (t * t) * length
        dist = math.cos(pitch) * length * t
        c = origin + fwd * dist + Vector((0.0, 0.0, arch_z))
        vfold = width * 0.22 * math.sin(t * math.pi)
        vl = bm.verts.new(c - side * (width * 0.5) - Vector((0.0, 0.0, vfold)))
        vm = bm.verts.new(c)
        vr = bm.verts.new(c + side * (width * 0.5) - Vector((0.0, 0.0, vfold)))
        if prev_l is not None:
            f1 = bm.faces.new((prev_l, prev_m, vm, vl))
            f2 = bm.faces.new((prev_m, prev_r, vr, vm))
            t0 = (i - 1) / float(segs)
            for loop, uv in zip(f1.loops, ((0.0, t0), (0.5, t0), (0.5, t), (0.0, t))):
                loop[uv_layer].uv = uv
            for loop, uv in zip(f2.loops, ((0.5, t0), (1.0, t0), (1.0, t), (0.5, t))):
                loop[uv_layer].uv = uv
        prev_l = vl
        prev_m = vm
        prev_r = vr
def build_palm_tree(export_path=None, offset=(0, 0, 0)):
    bark_mat = make_textured_pbr_mat("PalmBark", BARK_ALB, BARK_NRM, 0.88)
    frond_mat = make_alpha_card_mat("PalmFrond", os.path.join(FOL_DIR, "palm_frond_atlas.png"), 0.55)
    coco_mat = make_color_mat("Coconut", (0.20, 0.12, 0.055, 1.0), 0.72)
    bm_t = bmesh.new()
    uv_t = bm_t.loops.layers.uv.new("UVMap")
    pts = []
    rads = []
    h = 6.6
    ox, oy, oz = offset
    zs = [0.0, 0.14, 0.28, 0.40, 0.52, 0.64, 0.76, 0.88, 1.00, 1.12, 1.24, 1.36, 1.48, 1.60, 1.72, 1.84, 1.98, 2.35, 2.85, 3.40, 4.00, 4.65, 5.30, 5.95, 6.60]
    for zv in zs:
        t = zv / h
        bend_x = math.sin(t * math.pi * 0.85) * 0.75 + (t * t) * 0.35
        bend_y = math.sin(t * math.pi * 1.1) * 0.22
        pts.append(Vector((ox + bend_x, oy + bend_y, oz + zv)))
        r = 0.26 * (1.0 - t * 0.52)
        if t < 0.10:
            r += (0.10 - t) * 1.1
        rads.append(r)
    add_tube_with_uv(bm_t, uv_t, pts, rads, 18, 0.55, 0.045, cap_bottom=True)
    trunk = ensure_uv_and_export_obj("PalmTrunk", bm_t, bark_mat)
    top = pts[-1]
    bm_f = bmesh.new()
    uv_f = bm_f.loops.layers.uv.new("UVMap")
    tiers = [(7, 0.62, 3.15, 1.45, 0.52), (7, 0.22, 3.65, 1.55, 0.66)]
    for idx_tier, (cnt, pitch, ln, wd, droop) in enumerate(tiers):
        for k in range(cnt):
            yaw = (k / float(cnt)) * 2.0 * math.pi + idx_tier * 0.45
            add_arched_frond_card(bm_f, uv_f, top + Vector((0, 0, 0.08 - idx_tier * 0.12)), yaw, pitch, ln, wd, droop, 6)
    fronds = ensure_uv_and_export_obj("PalmFronds", bm_f, frond_mat)
    bm_c = bmesh.new()
    for k in range(5):
        a = k * 1.25
        m = Matrix.Translation(top + Vector((math.cos(a) * 0.20, math.sin(a) * 0.20, -0.22)))
        bmesh.ops.create_icosphere(bm_c, subdivisions=1, radius=0.11, matrix=m)
    cocos = ensure_uv_and_export_obj("PalmCoconuts", bm_c, coco_mat)
    if export_path:
        bpy.ops.export_scene.gltf(filepath=export_path, export_format='GLB', export_materials='EXPORT', export_yup=True)
    return [trunk, fronds, cocos]
def build_jungle_tree(export_path=None, offset=(0, 0, 0)):
    bark_mat = make_textured_pbr_mat("JungleBark", BARK_ALB, BARK_NRM, 0.90)
    leaf_mat = make_alpha_card_mat("JungleCanopy", os.path.join(FOL_DIR, "bamboo_leaf_atlas.png"), 0.58)
    bm_t = bmesh.new()
    uv_t = bm_t.loops.layers.uv.new("UVMap")
    ox, oy, oz = offset
    jzs = [0.0, 0.14, 0.28, 0.40, 0.52, 0.64, 0.76, 0.88, 1.00, 1.12, 1.24, 1.36, 1.48, 1.60, 1.72, 1.84, 1.98, 2.50, 3.15, 3.85, 4.55, 5.20, 5.85]
    pts = [Vector((ox + math.sin((zv / 0.65) * 0.45) * 0.18, oy + math.cos((zv / 0.65) * 0.35) * 0.14, oz + zv)) for zv in jzs]
    rads = [0.42 - (zv / 0.65) * 0.025 for zv in jzs]
    rads[0] = 0.58
    rads[1] = 0.49
    rads[2] = 0.43
    add_tube_with_uv(bm_t, uv_t, pts, rads, 18, 0.5, 0.0, cap_bottom=True)
    branch_tips = []
    for k in range(5):
        ang = (k / 5.0) * 2.0 * math.pi + 0.3
        start = pts[-4 + (k % 2)]
        end = start + Vector((math.cos(ang) * 2.3, math.sin(ang) * 2.3, 1.85 + (k % 2) * 0.6))
        mid = (start + end) * 0.5 + Vector((0, 0, 0.4))
        add_tube_with_uv(bm_t, uv_t, [start, mid, end], [0.19, 0.12, 0.055], 8, 0.6, 0.0)
        branch_tips.append(end)
    branch_tips.append(pts[-1] + Vector((0, 0, 1.3)))
    trunk = ensure_uv_and_export_obj("JungleTrunk", bm_t, bark_mat)
    bm_l = bmesh.new()
    uv_l = bm_l.loops.layers.uv.new("UVMap")
    rng = random.Random(55)
    for tip in branch_tips:
        for k in range(10):
            yaw = rng.uniform(0.0, 6.28)
            pitch = rng.uniform(-0.15, 0.68)
            pos = tip + Vector((rng.uniform(-0.9, 0.9), rng.uniform(-0.9, 0.9), rng.uniform(-0.35, 0.55)))
            add_arched_frond_card(bm_l, uv_l, pos, yaw, pitch, rng.uniform(1.6, 2.5), rng.uniform(1.4, 2.1), rng.uniform(0.18, 0.38), 4)
    leaves = ensure_uv_and_export_obj("JungleLeaves", bm_l, leaf_mat)
    if export_path:
        bpy.ops.export_scene.gltf(filepath=export_path, export_format='GLB', export_materials='EXPORT', export_yup=True)
    return [trunk, leaves]
def build_bamboo_clump(export_path=None, offset=(0, 0, 0)):
    stalk_mat = make_color_mat("BambooStalk", (0.28, 0.38, 0.11, 1.0), 0.44)
    leaf_mat = make_alpha_card_mat("BambooLeaves", os.path.join(FOL_DIR, "bamboo_leaf_atlas.png"), 0.52)
    bm_s = bmesh.new()
    uv_s = bm_s.loops.layers.uv.new("UVMap")
    bm_l = bmesh.new()
    uv_l = bm_l.loops.layers.uv.new("UVMap")
    rng = random.Random(91)
    ox, oy, oz = offset
    for i in range(8):
        ang = (i / 8.0) * 6.28 + rng.uniform(-0.2, 0.2)
        d = rng.uniform(0.08, 0.48)
        bx = ox + math.cos(ang) * d
        by = oy + math.sin(ang) * d
        ht = rng.uniform(4.2, 6.4)
        lean = rng.uniform(0.35, 0.95)
        pts = []
        rads = []
        segs = 10
        for s in range(segs + 1):
            t = s / float(segs)
            pts.append(Vector((bx + math.cos(ang) * lean * (t * t), by + math.sin(ang) * lean * (t * t), oz + t * ht)))
            rads.append(0.058 * (1.0 - t * 0.48))
        add_tube_with_uv(bm_s, uv_s, pts, rads, 8, 1.0, 0.16)
        for s in range(5, segs + 1):
            for c in range(2):
                add_arched_frond_card(bm_l, uv_l, pts[s], ang + rng.uniform(-1.9, 1.9), rng.uniform(-0.1, 0.55), rng.uniform(0.95, 1.45), rng.uniform(0.75, 1.15), 0.28, 3)
    stalks = ensure_uv_and_export_obj("BambooStalks", bm_s, stalk_mat)
    leaves = ensure_uv_and_export_obj("BambooFoliage", bm_l, leaf_mat)
    if export_path:
        bpy.ops.export_scene.gltf(filepath=export_path, export_format='GLB', export_materials='EXPORT', export_yup=True)
    return [stalks, leaves]
def build_fern(export_path=None, offset=(0, 0, 0)):
    mat = make_alpha_card_mat("FernCard", os.path.join(FOL_DIR, "fern_frond_atlas.png"), 0.55)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    ox, oy, oz = offset
    for k in range(10):
        yaw = (k / 10.0) * 6.28 + (k % 2) * 0.18
        pitch = 0.72 if k % 2 == 0 else 0.42
        ln = 0.85 if k % 2 == 0 else 1.15
        add_arched_frond_card(bm, uv, Vector((ox, oy, oz)), yaw, pitch, ln, 0.62, 0.55, 5)
    obj = ensure_uv_and_export_obj("JungleFern", bm, mat)
    if export_path:
        bpy.ops.export_scene.gltf(filepath=export_path, export_format='GLB', export_materials='EXPORT', export_yup=True)
    return [obj]
def build_bush_variant(export_path, offset, card_count, height_range, width_range, spread, twig_count, seed, obj_name):
    leaf_mat = make_alpha_card_mat("BushLeafMat", os.path.join(FOL_DIR, "bush_leaf_atlas.png"), 0.60, 0.32)
    bark_mat = make_textured_pbr_mat("BushBarkMat", BARK_ALB, BARK_NRM, 0.90)
    ox, oy, oz = offset
    rng = random.Random(seed)
    bm_t = bmesh.new()
    uv_t = bm_t.loops.layers.uv.new("UVMap")
    for k in range(twig_count):
        ang = (k / float(twig_count)) * 6.28 + rng.uniform(-0.25, 0.25)
        r_top = spread * rng.uniform(0.55, 1.05)
        h_top = rng.uniform(height_range[0] * 0.45, height_range[1] * 0.68)
        p0 = Vector((ox + math.cos(ang) * 0.04, oy + math.sin(ang) * 0.04, oz - 0.04))
        p1 = Vector((ox + math.cos(ang) * r_top * 0.55, oy + math.sin(ang) * r_top * 0.55, oz + h_top * 0.55))
        p2 = Vector((ox + math.cos(ang) * r_top, oy + math.sin(ang) * r_top, oz + h_top))
        add_tube_with_uv(bm_t, uv_t, [p0, p1, p2], [0.028, 0.018, 0.008], 6, 1.2, 0.0)
    twigs = ensure_uv_and_export_obj(obj_name + "_Twigs", bm_t, bark_mat)
    bm_l = bmesh.new()
    uv_l = bm_l.loops.layers.uv.new("UVMap")
    for k in range(card_count):
        ring_t = 0.0 if k < card_count // 2 else 1.0
        yaw = (k / float(card_count)) * 6.28 * (1.0 + ring_t * 0.5) + rng.uniform(-0.28, 0.28)
        pitch = rng.uniform(0.18, 0.52) if ring_t == 0.0 else rng.uniform(0.56, 1.08)
        dist = spread * rng.uniform(0.08, 0.48)
        orig = Vector((ox + math.cos(yaw) * dist, oy + math.sin(yaw) * dist, oz + rng.uniform(0.02, 0.22 + ring_t * 0.28)))
        ln = rng.uniform(height_range[0], height_range[1])
        wd = rng.uniform(width_range[0], width_range[1])
        droop = rng.uniform(0.24, 0.44)
        add_arched_frond_card(bm_l, uv_l, orig, yaw, pitch, ln, wd, droop, 4)
    leaves = ensure_uv_and_export_obj(obj_name, bm_l, leaf_mat, smooth=True, force_up_normals=False, radial_normal_center=(ox, oy, oz + 0.18))
    if export_path:
        bpy.ops.export_scene.gltf(filepath=export_path, export_format='GLB', export_materials='EXPORT', export_yup=True)
    return [twigs, leaves]
def build_bush(export_path=None, offset=(0, 0, 0)):
    return build_bush_variant(export_path, offset, 18, (0.72, 1.05), (0.68, 0.98), 0.34, 6, 42, "JungleBush")
def build_bush_large(export_path=None, offset=(0, 0, 0)):
    return build_bush_variant(export_path, offset, 26, (1.05, 1.55), (0.95, 1.38), 0.52, 9, 88, "JungleBushLarge")
def build_grass_tuft(export_path=None, offset=(0, 0, 0)):
    mat = make_alpha_card_mat("GrassCard", os.path.join(FOL_DIR, "jungle_grass_atlas.png"), 0.68, 0.32)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    ox, oy, oz = offset
    rng = random.Random(31)
    for k in range(5):
        ang = (k / 5.0) * math.pi * 2.0 + rng.uniform(-0.18, 0.18)
        ca = math.cos(ang)
        sa = math.sin(ang)
        side = Vector((-sa, ca, 0.0))
        out = Vector((ca, sa, 0.0))
        hw = rng.uniform(0.20, 0.27)
        h = rng.uniform(0.32, 0.48)
        base_r = rng.uniform(0.02, 0.08)
        bend = rng.uniform(0.09, 0.17)
        prev_l = prev_r = None
        segs = 3
        for s in range(segs + 1):
            t = s / float(segs)
            c = Vector((ox, oy, oz)) + out * (base_r + bend * (t * t)) + Vector((0.0, 0.0, h * t))
            vl = bm.verts.new(c - side * hw)
            vr = bm.verts.new(c + side * hw)
            if prev_l is not None:
                f = bm.faces.new((prev_l, prev_r, vr, vl))
                t0 = (s - 1) / float(segs)
                for loop, uvc in zip(f.loops, ((0.0, t0), (1.0, t0), (1.0, t), (0.0, t))):
                    loop[uv].uv = uvc
            prev_l = vl
            prev_r = vr
    obj = ensure_uv_and_export_obj("GrassTuft", bm, mat, smooth=True, force_up_normals=True)
    if export_path:
        bpy.ops.export_scene.gltf(filepath=export_path, export_format='GLB', export_materials='EXPORT', export_yup=True)
    return [obj]
def build_rock(export_path=None):
    mat = make_textured_pbr_mat("MossRockMat", ROCK_ALB, ROCK_NRM, 0.86)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=3, radius=0.95)
    rng = random.Random(63)
    for v in bm.verts:
        n = math.sin(v.co.x * 2.8) * math.cos(v.co.y * 3.1) * 0.16 + math.sin(v.co.z * 4.2) * 0.09
        v.co.x *= 1.18 + n
        v.co.y *= 0.96 - n * 0.5
        v.co.z *= 0.68 + rng.uniform(-0.04, 0.04)
        v.co.z += 0.36
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for loop in f.loops:
            p = loop.vert.co
            loop[uv].uv = (p.x * 0.6 + p.z * 0.4, p.y * 0.6 + p.z * 0.4)
    obj = ensure_uv_and_export_obj("MossyRock", bm, mat)
    if export_path:
        bpy.ops.export_scene.gltf(filepath=export_path, export_format='GLB', export_materials='EXPORT', export_yup=True)
    return [obj]
def build_starter_pickups():
    os.makedirs(PICKUP_DIR, exist_ok=True)
    os.makedirs(ICON_DIR, exist_ok=True)
    clear_scene()
    wmat = make_textured_pbr_mat("BranchBark", BARK_ALB, BARK_NRM, 0.85)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    pts = [Vector((-0.34, 0.0, 0.025)), Vector((-0.10, 0.03, 0.032)), Vector((0.14, -0.02, 0.026)), Vector((0.36, 0.01, 0.022))]
    add_tube_with_uv(bm, uv, pts, [0.024, 0.022, 0.019, 0.014], 8, 1.5, 0.0)
    add_tube_with_uv(bm, uv, [pts[1], pts[1] + Vector((0.12, 0.14, 0.05))], [0.014, 0.006], 6, 1.5, 0.0)
    ensure_uv_and_export_obj("WoodenStick", bm, wmat)
    bpy.ops.export_scene.gltf(filepath=os.path.join(PICKUP_DIR, "wooden_stick.glb"), export_format='GLB', export_materials='EXPORT', export_yup=True)
    render_icon_current("icon_branch.png")
    clear_scene()
    fmat = make_color_mat("FiberMat", (0.20, 0.34, 0.09, 1.0), 0.72)
    bm_f = bmesh.new()
    uv_f = bm_f.loops.layers.uv.new("UVMap")
    for k in range(5):
        a = k * 1.25
        p0 = Vector((math.cos(a) * 0.04, math.sin(a) * 0.04, 0.02))
        p1 = Vector((math.cos(a + 0.8) * 0.14, math.sin(a + 0.8) * 0.14, 0.06))
        p2 = Vector((math.cos(a + 1.8) * 0.11, math.sin(a + 1.8) * 0.11, 0.03))
        p3 = Vector((math.cos(a + 2.8) * 0.05, math.sin(a + 2.8) * 0.05, 0.05))
        add_tube_with_uv(bm_f, uv_f, [p0, p1, p2, p3], [0.014, 0.012, 0.011, 0.009], 6, 1.0, 0.0)
    ensure_uv_and_export_obj("PlantFiber", bm_f, fmat)
    bpy.ops.export_scene.gltf(filepath=os.path.join(PICKUP_DIR, "plant_fiber.glb"), export_format='GLB', export_materials='EXPORT', export_yup=True)
    render_icon_current("icon_fiber.png")
def render_icon_current(icon_name):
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
    cam_d.ortho_scale = 0.85
    cam_o = bpy.data.objects.new("ICam", cam_d)
    bpy.context.collection.objects.link(cam_o)
    cam_o.location = (0.7, -0.8, 0.65)
    direction = Vector((0.0, 0.0, 0.03)) - cam_o.location
    cam_o.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_o
    world = bpy.data.worlds.new("IW")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.8, 0.84, 0.82, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.8
    scene.world = world
    sun_d = bpy.data.lights.new("ISun", type='SUN')
    sun_d.energy = 3.0
    sun_o = bpy.data.objects.new("ISun", sun_d)
    bpy.context.collection.objects.link(sun_o)
    sun_o.rotation_euler = (math.radians(38), math.radians(-22), math.radians(24))
    scene.render.filepath = os.path.join(ICON_DIR, icon_name)
    bpy.ops.render.render(write_still=True)
def render_preview_collage():
    clear_scene()
    os.makedirs(os.path.dirname(PREVIEW_PNG), exist_ok=True)
    ground_mat = make_color_mat("PreviewGround", (0.14, 0.12, 0.08, 1.0), 0.95)
    bm_g = bmesh.new()
    bmesh.ops.create_grid(bm_g, x_segments=1, y_segments=1, size=10.0)
    ensure_uv_and_export_obj("Ground", bm_g, ground_mat, False)
    build_bush(None, (-1.8, 0.4, 0.0))
    build_bush_large(None, (1.6, 0.8, 0.0))
    build_fern(None, (-0.1, 0.2, 0.0))
    build_grass_tuft(None, (-1.1, -1.3, 0.0))
    build_grass_tuft(None, (-0.5, -1.1, 0.0))
    build_grass_tuft(None, (0.2, -1.4, 0.0))
    build_grass_tuft(None, (0.8, -1.1, 0.0))
    build_grass_tuft(None, (1.4, -1.3, 0.0))
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 18
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    cam_d = bpy.data.cameras.new("PCam")
    cam_d.lens = 38
    cam_o = bpy.data.objects.new("PCam", cam_d)
    bpy.context.collection.objects.link(cam_o)
    cam_o.location = (0.0, -5.6, 1.85)
    direction = Vector((0.0, 0.2, 0.55)) - cam_o.location
    cam_o.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_o
    world = bpy.data.worlds.new("PW")
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value = (0.58, 0.68, 0.78, 1.0)
    bg.inputs["Strength"].default_value = 0.75
    scene.world = world
    sun_d = bpy.data.lights.new("PSun", type='SUN')
    sun_d.energy = 3.0
    sun_o = bpy.data.objects.new("PSun", sun_d)
    bpy.context.collection.objects.link(sun_o)
    sun_o.rotation_euler = (math.radians(46), math.radians(-22), math.radians(30))
    scene.render.filepath = PREVIEW_PNG
    bpy.ops.render.render(write_still=True)
def main():
    os.makedirs(ENV_DIR, exist_ok=True)
    if os.environ.get("TREES_ONLY") == "1":
        clear_scene()
        build_palm_tree(os.path.join(ENV_DIR, "palm_tree.glb"))
        clear_scene()
        build_jungle_tree(os.path.join(ENV_DIR, "jungle_tree.glb"))
        print("TREES_REBUILT_OK")
        return
    render_bush_leaf_atlas()
    render_grass_atlas()
    clear_scene()
    build_bush(os.path.join(ENV_DIR, "jungle_bush.glb"))
    clear_scene()
    build_bush_large(os.path.join(ENV_DIR, "jungle_bush_large.glb"))
    clear_scene()
    build_grass_tuft(os.path.join(ENV_DIR, "grass_tuft.glb"))
    render_preview_collage()
    print("FOLIAGE_V2_COMPLETE")
if __name__ == "__main__":
    main()
