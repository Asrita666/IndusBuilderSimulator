import bpy
import bmesh
import math
import os
from mathutils import Vector, Matrix, Euler
CHAR_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Character"
PICKUP_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Pickups"
ICON_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Icons"
SKIN_TEX = r"C:\IndusBuilderSimulator\Assets\Art\Character\Textures\skin_albedo.png"
VEST_TEX = r"C:\IndusBuilderSimulator\Assets\Art\Character\Textures\vest_albedo.png"
BARK_ALB = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Environment\Bark_Albedo.jpg"
BARK_NRM = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Environment\Bark_Normal.png"
ENV_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Environment"
ENV_TEX_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Environment"
WOOD_CUT_TEX = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Environment\WoodCut_Albedo.png"
PREVIEW_PNG = r"C:\IndusBuilderSimulator\Temp\polish_hands_stump_preview.png"
def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def set_mat(obj, mat):
    if obj.data.materials:
        obj.data.materials[0] = mat
    else:
        obj.data.materials.append(mat)
def make_tex_mat(name, alb_path, nrm_path=None, rough=0.62):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = rough
    if alb_path and os.path.exists(alb_path):
        tex = nt.nodes.new("ShaderNodeTexImage")
        img = bpy.data.images.load(alb_path, check_existing=True)
        img.pack()
        tex.image = img
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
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
def make_color_mat(name, rgba, rough=0.68):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = rough
    return mat
def apply_box_uvs(obj, scale=2.2):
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
def add_ellipsoid(bm, center, radii, rot_euler=(0.0, 0.0, 0.0), subdiv=3):
    rot = Euler(rot_euler, 'XYZ').to_matrix().to_4x4()
    m = Matrix.Translation(center) @ rot @ Matrix.Diagonal((radii[0], radii[1], radii[2], 1.0))
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0, matrix=m)
def build_single_fp_arm(name, u_side, skin_mat, sleeve_mat):
    side = -u_side
    root = bpy.data.objects.new(f"ArmRoot_{'L' if u_side < 0 else 'R'}", None)
    bpy.context.collection.objects.link(root)
    root.location = (side * 0.31, 0.02, -0.25)
    verts = [
        (0.0, 0.04, -0.05),
        (-side * 0.045, -0.14, 0.015),
        (-side * 0.088, -0.32, 0.072),
        (-side * 0.118, -0.46, 0.112),
    ]
    edges = [(0, 1), (1, 2), (2, 3)]
    radii = [
        (0.050, 0.046),
        (0.042, 0.038),
        (0.031, 0.027),
        (0.026, 0.022),
    ]
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, edges, [])
    me.update()
    arm = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    skin_mod = arm.modifiers.new("Skin", 'SKIN')
    skin_mod.use_smooth_shade = True
    sd = arm.data.skin_vertices[0].data
    for i, (rx, ry) in enumerate(radii):
        sd[i].radius = (rx, ry)
    sd[0].use_root = True
    bpy.ops.object.modifier_apply(modifier="Skin")
    sub_mod = arm.modifiers.new("Sub", 'SUBSURF')
    sub_mod.levels = 1
    sub_mod.render_levels = 1
    bpy.ops.object.modifier_apply(modifier="Sub")
    bm_h = bmesh.new()
    px, py, pz = -side * 0.122, -0.485, 0.118
    add_ellipsoid(bm_h, (px, py, pz), (0.028, 0.046, 0.034), (0.14, -side * 0.16, side * 0.24), 3)
    add_ellipsoid(bm_h, (px + side * 0.012, py - 0.020, pz + 0.018), (0.024, 0.022, 0.018), (0.0, 0.0, side * 0.22), 2)
    for fi in range(4):
        z_off = 0.026 - fi * 0.0165
        f_scale = 1.0 - abs(fi - 1.2) * 0.08
        knuckle = (px - side * 0.012, py - 0.040, pz + z_off)
        add_ellipsoid(bm_h, knuckle, (0.010, 0.012, 0.009), (0.0, 0.0, side * 0.28), 2)
        mid_f = (px - side * 0.026 * f_scale, py - 0.056, pz + z_off - 0.006)
        add_ellipsoid(bm_h, mid_f, (0.011, 0.021 * f_scale, 0.0085), (0.28, -side * 0.22, side * 0.56), 2)
        tip_f = (px - side * 0.033 * f_scale, py - 0.038, pz + z_off - 0.015)
        add_ellipsoid(bm_h, tip_f, (0.0095, 0.017 * f_scale, 0.008), (-0.18, -side * 0.35, side * 0.92), 2)
    add_ellipsoid(bm_h, (px - side * 0.012, py - 0.016, pz + 0.030), (0.012, 0.023, 0.011), (-0.36, -side * 0.25, side * 0.42), 2)
    add_ellipsoid(bm_h, (px - side * 0.024, py - 0.032, pz + 0.036), (0.010, 0.019, 0.009), (-0.52, -side * 0.30, side * 0.64), 2)
    me_h = bpy.data.meshes.new(name + "_Hand")
    bm_h.to_mesh(me_h)
    bm_h.free()
    h_obj = bpy.data.objects.new(name + "_Hand", me_h)
    bpy.context.collection.objects.link(h_obj)
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    h_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.join()
    rem = arm.modifiers.new("Remesh", 'REMESH')
    rem.mode = 'VOXEL'
    rem.voxel_size = 0.0062
    rem.use_smooth_shade = True
    bpy.ops.object.modifier_apply(modifier="Remesh")
    sm = arm.modifiers.new("Smooth", 'SMOOTH')
    sm.factor = 0.44
    sm.iterations = 4
    bpy.ops.object.modifier_apply(modifier="Smooth")
    dec = arm.modifiers.new("Decimate", 'DECIMATE')
    dec.ratio = min(1.0, 2800.0 / max(1, len(arm.data.polygons) * 2))
    bpy.ops.object.modifier_apply(modifier="Decimate")
    set_smooth(arm)
    apply_box_uvs(arm, 2.5)
    set_mat(arm, skin_mat)
    arm.parent = root
    bm_s = bmesh.new()
    m = Matrix.Translation((-side * 0.022, -0.06, -0.012)) @ Euler((math.radians(74.0), 0.0, side * math.radians(15.0)), 'XYZ').to_matrix().to_4x4()
    bmesh.ops.create_cone(bm_s, cap_ends=False, segments=16, radius1=0.058, radius2=0.052, depth=0.22, matrix=m)
    me_s = bpy.data.meshes.new(f"Sleeve_{'L' if u_side < 0 else 'R'}")
    bm_s.to_mesh(me_s)
    bm_s.free()
    sleeve = bpy.data.objects.new(f"Sleeve_{'L' if u_side < 0 else 'R'}", me_s)
    bpy.context.collection.objects.link(sleeve)
    sol = sleeve.modifiers.new("Sol", 'SOLIDIFY')
    sol.thickness = 0.006
    bpy.context.view_layer.objects.active = sleeve
    bpy.ops.object.select_all(action='DESELECT')
    sleeve.select_set(True)
    bpy.ops.object.modifier_apply(modifier="Sol")
    set_smooth(sleeve)
    apply_box_uvs(sleeve, 3.0)
    set_mat(sleeve, sleeve_mat)
    sleeve.parent = root
    if u_side > 0:
        mount = bpy.data.objects.new("ToolMount_R", None)
        bpy.context.collection.objects.link(mount)
        mount.location = (-side * 0.136, -0.515, 0.122)
        mount.parent = root
    return root
def build_fp_arms():
    clear_scene()
    skin_mat = make_tex_mat("FPSkinMat", SKIN_TEX, None, 0.78)
    sleeve_mat = make_tex_mat("FPSleeveMat", VEST_TEX, None, 0.86)
    build_single_fp_arm("FP_Arm_L", -1.0, skin_mat, sleeve_mat)
    build_single_fp_arm("FP_Arm_R", 1.0, skin_mat, sleeve_mat)
    os.makedirs(CHAR_DIR, exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=os.path.join(CHAR_DIR, "fp_arms.glb"), export_format='GLB', export_materials='EXPORT', export_yup=True)
def generate_wood_cut_texture():
    os.makedirs(ENV_TEX_DIR, exist_ok=True)
    size = 512
    img = bpy.data.images.new("WoodCut_Albedo", width=size, height=size, alpha=False)
    pixels = [0.0] * (size * size * 4)
    for y in range(size):
        dy = (y / float(size - 1)) * 2.0 - 1.0
        for x in range(size):
            dx = (x / float(size - 1)) * 2.0 - 1.0
            r = math.sqrt(dx * dx + dy * dy)
            ang = math.atan2(dy, dx)
            wob = 0.04 * math.sin(ang * 5.0 + 0.4) + 0.025 * math.cos(ang * 9.0) + 0.015 * math.sin(ang * 17.0)
            rr = r + wob
            ring = 0.5 + 0.5 * math.sin(rr * 48.0 + math.sin(rr * 11.0) * 1.4)
            fine = 0.5 + 0.5 * math.sin(rr * 120.0 + ang * 3.0)
            crack_a = abs(math.sin((ang + math.sin(r * 7.0) * 0.14) * 1.5 + 0.5))
            crack_m = 1.0 if (crack_a < 0.014 and r > 0.14 and r < 0.78) else 0.0
            heart = max(0.0, min(1.0, 1.0 - r * 1.15))
            base_r = 0.68 - heart * 0.18 - ring * 0.12 - fine * 0.04
            base_g = 0.53 - heart * 0.16 - ring * 0.11 - fine * 0.04
            base_b = 0.34 - heart * 0.12 - ring * 0.08 - fine * 0.03
            if r < 0.06:
                base_r *= 0.68
                base_g *= 0.62
                base_b *= 0.56
            if crack_m > 0.5:
                base_r *= 0.68
                base_g *= 0.64
                base_b *= 0.60
            if r > 0.88:
                t_b = max(0.0, min(1.0, (r - 0.88) / 0.10))
                base_r = base_r * (1.0 - t_b) + 0.22 * t_b
                base_g = base_g * (1.0 - t_b) + 0.16 * t_b
                base_b = base_b * (1.0 - t_b) + 0.11 * t_b
            idx = (y * size + x) * 4
            pixels[idx] = max(0.0, min(1.0, base_r))
            pixels[idx + 1] = max(0.0, min(1.0, base_g))
            pixels[idx + 2] = max(0.0, min(1.0, base_b))
            pixels[idx + 3] = 1.0
    img.pixels[:] = pixels
    img.filepath_raw = WOOD_CUT_TEX
    img.file_format = 'PNG'
    img.save()
def build_sculpted_stump(name, export_path, base_r, top_r, top_h, bot_h, root_count, root_flare, ring_style):
    bark_mat = make_tex_mat("StumpBarkMat", BARK_ALB, BARK_NRM, 0.90)
    cut_mat = make_tex_mat("StumpCutMat", WOOD_CUT_TEX, None, 0.76)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    segs = 22
    rings = 7
    grid = []
    for ri in range(rings):
        t = ri / float(rings - 1)
        z_base = bot_h + (top_h - bot_h) * t
        r_t = base_r * (1.0 - t) + top_r * t
        row = []
        for s in range(segs):
            a = (s / float(segs)) * math.pi * 2.0
            root_env = math.pow(max(0.0, 1.0 - t * 1.35), 1.8)
            buttress = math.pow(max(0.0, math.cos(a * root_count + 0.35)), 2.2) * root_flare * root_env
            ring_b = (0.018 if (ri % 2 == 1 and ring_style) else 0.0)
            wob = 1.0 + math.sin(a * 5.0 + t * 2.0) * 0.045 + math.cos(a * 7.0) * 0.025
            r = (r_t + buttress + ring_b) * wob
            z = z_base
            if ri == rings - 1:
                notch = -0.095 * max(0.0, -math.cos(a))
                ridge = 0.055 * max(0.0, math.sin(a * 2.0 + 0.8)) * max(0.0, math.cos(a))
                z += notch + ridge + 0.025 * math.cos(a)
            row.append(bm.verts.new((math.cos(a) * r, math.sin(a) * r, z)))
        grid.append(row)
    for ri in range(rings - 1):
        for s in range(segs):
            ns = (s + 1) % segs
            f = bm.faces.new((grid[ri][s], grid[ri][ns], grid[ri + 1][ns], grid[ri + 1][s]))
            f.material_index = 0
            f.smooth = True
            u0 = s / float(segs) * 2.0
            u1 = (s + 1) / float(segs) * 2.0
            v0 = ri / float(rings - 1) * 1.4
            v1 = (ri + 1) / float(rings - 1) * 1.4
            for loop, uvc in zip(f.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))):
                loop[uv].uv = uvc
    center_top = bm.verts.new((0.0, 0.0, top_h + 0.02))
    top_ring = grid[-1]
    for s in range(segs):
        ns = (s + 1) % segs
        f = bm.faces.new((top_ring[s], top_ring[ns], center_top))
        f.material_index = 1
        f.smooth = False
        a0 = (s / float(segs)) * math.pi * 2.0
        a1 = ((s + 1) / float(segs)) * math.pi * 2.0
        uvs = (
            (0.5 + math.cos(a0) * 0.44, 0.5 + math.sin(a0) * 0.44),
            (0.5 + math.cos(a1) * 0.44, 0.5 + math.sin(a1) * 0.44),
            (0.5, 0.5),
        )
        for loop, uvc in zip(f.loops, uvs):
            loop[uv].uv = uvc
    if not ring_style:
        for sp_a, sp_h in ((0.22, 0.14), (-0.18, 0.11)):
            sx = math.cos(sp_a) * top_r * 0.55
            sy = math.sin(sp_a) * top_r * 0.55
            sv0 = bm.verts.new((sx - 0.035, sy - 0.03, top_h - 0.02))
            sv1 = bm.verts.new((sx + 0.035, sy - 0.03, top_h - 0.02))
            sv2 = bm.verts.new((sx + 0.02, sy + 0.03, top_h - 0.02))
            sv3 = bm.verts.new((sx - 0.02, sy + 0.03, top_h - 0.02))
            tip = bm.verts.new((sx + 0.025, sy, top_h + sp_h))
            for tri in ((sv0, sv1, tip), (sv1, sv2, tip), (sv2, sv3, tip), (sv3, sv0, tip)):
                ft = bm.faces.new(tri)
                ft.material_index = 1
                ft.smooth = False
                for lp in ft.loops:
                    lp[uv].uv = (0.52, 0.52)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(bark_mat)
    obj.data.materials.append(cut_mat)
    if export_path:
        bpy.ops.export_scene.gltf(filepath=export_path, export_format='GLB', export_materials='EXPORT', export_yup=True)
    return obj
def build_trunk_cut_cap(export_path=None):
    bark_mat = make_tex_mat("CapBarkMat", BARK_ALB, BARK_NRM, 0.90)
    cut_mat = make_tex_mat("CapCutMat", WOOD_CUT_TEX, None, 0.74)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    segs = 20
    rim = []
    inner = []
    for s in range(segs):
        a = (s / float(segs)) * math.pi * 2.0
        wob = 1.0 + math.sin(a * 5.0) * 0.03
        r_out = 1.04 * wob
        r_in = 0.90 * wob
        rim.append(bm.verts.new((math.cos(a) * r_out, math.sin(a) * r_out, 0.08)))
        inner.append(bm.verts.new((math.cos(a) * r_in, math.sin(a) * r_in, -0.02)))
    for s in range(segs):
        ns = (s + 1) % segs
        f = bm.faces.new((rim[s], rim[ns], inner[ns], inner[s]))
        f.material_index = 0
        f.smooth = True
        u0 = s / float(segs) * 2.0
        u1 = (s + 1) / float(segs) * 2.0
        for loop, uvc in zip(f.loops, ((u0, 0.0), (u1, 0.0), (u1, 0.18), (u0, 0.18))):
            loop[uv].uv = uvc
    apex = bm.verts.new((0.0, 0.0, -0.26))
    for s in range(segs):
        ns = (s + 1) % segs
        f = bm.faces.new((inner[s], inner[ns], apex))
        f.material_index = 1
        f.smooth = False
        a0 = (s / float(segs)) * math.pi * 2.0
        a1 = ((s + 1) / float(segs)) * math.pi * 2.0
        uvs = (
            (0.5 + math.cos(a0) * 0.45, 0.5 + math.sin(a0) * 0.45),
            (0.5 + math.cos(a1) * 0.45, 0.5 + math.sin(a1) * 0.45),
            (0.5, 0.5),
        )
        for loop, uvc in zip(f.loops, uvs):
            loop[uv].uv = uvc
    me = bpy.data.meshes.new("TrunkCutCap")
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new("TrunkCutCap", me)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(bark_mat)
    obj.data.materials.append(cut_mat)
    if export_path:
        bpy.ops.export_scene.gltf(filepath=export_path, export_format='GLB', export_materials='EXPORT', export_yup=True)
    return obj
def build_timber_log(export_path=None):
    bark_mat = make_tex_mat("TimberBarkMat", BARK_ALB, BARK_NRM, 0.88)
    wood_mat = make_color_mat("TimberCutMat", (0.58, 0.41, 0.24, 1.0), 0.72)
    bm = bmesh.new()
    segs = 18
    ln = 0.82
    rad = 0.13
    ring0 = []
    ring1 = []
    for s in range(segs):
        a = (s / float(segs)) * math.pi * 2.0
        wob = 1.0 + math.sin(a * 5.0) * 0.045 + math.cos(a * 3.0) * 0.03
        ring0.append(bm.verts.new((-ln * 0.5, math.cos(a) * rad * wob, rad + math.sin(a) * rad * wob)))
        ring1.append(bm.verts.new((ln * 0.5, math.cos(a) * rad * wob * 0.96, rad + math.sin(a) * rad * wob * 0.96)))
    uv = bm.loops.layers.uv.new("UVMap")
    for s in range(segs):
        ns = (s + 1) % segs
        f = bm.faces.new((ring0[s], ring0[ns], ring1[ns], ring1[s]))
        f.material_index = 0
        f.smooth = True
        u0 = s / float(segs)
        u1 = (s + 1) / float(segs)
        for loop, uvc in zip(f.loops, ((u0, 0.0), (u1, 0.0), (u1, 1.2), (u0, 1.2))):
            loop[uv].uv = uvc
    c0 = bm.faces.new(ring0[::-1])
    c0.material_index = 1
    c0.smooth = False
    c1 = bm.faces.new(ring1)
    c1.material_index = 1
    c1.smooth = False
    me = bpy.data.meshes.new("TimberLog")
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new("TimberLog", me)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(bark_mat)
    obj.data.materials.append(wood_mat)
    if export_path:
        bpy.ops.export_scene.gltf(filepath=export_path, export_format='GLB', export_materials='EXPORT', export_yup=True)
    return obj
def build_palm_leaf(export_path=None):
    mat = make_color_mat("PalmLeafPickupMat", (0.17, 0.34, 0.09, 1.0), 0.58)
    stem_mat = make_color_mat("PalmStemPickupMat", (0.26, 0.32, 0.11, 1.0), 0.68)
    bm = bmesh.new()
    segs = 8
    for i in range(segs):
        t0 = i / float(segs)
        t1 = (i + 1) / float(segs)
        x0 = -0.34 + t0 * 0.68
        x1 = -0.34 + t1 * 0.68
        w0 = math.sin(t0 * math.pi) * 0.18 + 0.01
        w1 = math.sin(t1 * math.pi) * 0.18 + 0.01
        z0 = 0.04 + math.sin(t0 * math.pi) * 0.05
        z1 = 0.04 + math.sin(t1 * math.pi) * 0.05
        v0 = bm.verts.new((x0, -w0, z0))
        v1 = bm.verts.new((x0, 0.0, z0 + 0.02))
        v2 = bm.verts.new((x1, 0.0, z1 + 0.02))
        v3 = bm.verts.new((x1, -w1, z1))
        v4 = bm.verts.new((x0, w0, z0))
        v5 = bm.verts.new((x1, w1, z1))
        f1 = bm.faces.new((v0, v1, v2, v3))
        f2 = bm.faces.new((v1, v4, v5, v2))
        f1.material_index = 0
        f2.material_index = 0
        f1.smooth = True
        f2.smooth = True
    me = bpy.data.meshes.new("PalmLeaf")
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new("PalmLeaf", me)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.data.materials.append(stem_mat)
    sol = obj.modifiers.new("Sol", 'SOLIDIFY')
    sol.thickness = 0.012
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.ops.object.modifier_apply(modifier="Sol")
    if export_path:
        bpy.ops.export_scene.gltf(filepath=export_path, export_format='GLB', export_materials='EXPORT', export_yup=True)
    return obj
def render_icon(icon_name):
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
    cam_d.ortho_scale = 0.98
    cam_o = bpy.data.objects.new("ICam", cam_d)
    bpy.context.collection.objects.link(cam_o)
    cam_o.location = (0.85, -1.0, 0.72)
    cam_o.rotation_euler = (Vector((0.0, 0.0, 0.12)) - cam_o.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_o
    world = bpy.data.worlds.new("IW")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.82, 0.85, 0.84, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.9
    scene.world = world
    sun_d = bpy.data.lights.new("Sun", type='SUN')
    sun_d.energy = 3.2
    sun_o = bpy.data.objects.new("Sun", sun_d)
    bpy.context.collection.objects.link(sun_o)
    sun_o.rotation_euler = (math.radians(40), math.radians(-22), math.radians(28))
    scene.render.filepath = os.path.join(ICON_DIR, icon_name)
    bpy.ops.render.render(write_still=True)
def render_preview():
    clear_scene()
    os.makedirs(os.path.dirname(PREVIEW_PNG), exist_ok=True)
    skin_mat = make_tex_mat("FPSkinMat", SKIN_TEX, None, 0.78)
    sleeve_mat = make_tex_mat("FPSleeveMat", VEST_TEX, None, 0.86)
    r_arm = build_single_fp_arm("FP_Arm_R", 1.0, skin_mat, sleeve_mat)
    r_arm.location = (-0.95, 0.25, 0.15)
    t_stump = build_sculpted_stump("TreeStumpP", None, 0.50, 0.36, 0.58, -0.25, 5, 0.30, False)
    t_stump.location = (-0.15, -1.65, -0.35)
    p_stump = build_sculpted_stump("PalmStumpP", None, 0.34, 0.24, 0.54, -0.22, 4, 0.16, True)
    p_stump.location = (0.75, -1.65, -0.35)
    cap = build_trunk_cut_cap(None)
    cap.scale = (0.34, 0.34, 0.34)
    cap.location = (1.55, -1.60, 0.05)
    cap.rotation_euler = (math.radians(78.0), 0.0, 0.0)
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 20
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    cam_d = bpy.data.cameras.new("PCam")
    cam_d.lens = 35
    cam_o = bpy.data.objects.new("PCam", cam_d)
    bpy.context.collection.objects.link(cam_o)
    cam_o.location = (0.25, -3.95, 1.35)
    cam_o.rotation_euler = (Vector((0.25, -1.25, 0.10)) - cam_o.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_o
    world = bpy.data.worlds.new("PW")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.30, 0.36, 0.42, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.85
    scene.world = world
    sun_d = bpy.data.lights.new("Sun", type='SUN')
    sun_d.energy = 3.2
    sun_o = bpy.data.objects.new("Sun", sun_d)
    bpy.context.collection.objects.link(sun_o)
    sun_o.rotation_euler = (math.radians(48), math.radians(-24), math.radians(22))
    scene.render.filepath = PREVIEW_PNG
    bpy.ops.render.render(write_still=True)
def main():
    os.makedirs(PICKUP_DIR, exist_ok=True)
    os.makedirs(ICON_DIR, exist_ok=True)
    os.makedirs(ENV_DIR, exist_ok=True)
    generate_wood_cut_texture()
    build_fp_arms()
    clear_scene()
    build_sculpted_stump("TreeStump", os.path.join(ENV_DIR, "tree_stump.glb"), 0.50, 0.36, 0.60, -0.35, 5, 0.32, False)
    clear_scene()
    build_sculpted_stump("PalmStump", os.path.join(ENV_DIR, "palm_stump.glb"), 0.34, 0.24, 0.56, -0.30, 4, 0.16, True)
    clear_scene()
    build_trunk_cut_cap(os.path.join(ENV_DIR, "trunk_cut_cap.glb"))
    clear_scene()
    build_timber_log(os.path.join(PICKUP_DIR, "timber_log.glb"))
    render_icon("icon_timber_log.png")
    clear_scene()
    build_palm_leaf(os.path.join(PICKUP_DIR, "palm_leaf.glb"))
    render_icon("icon_palm_leaf.png")
    render_preview()
    print("B4_HANDS_STUMPS_COMPLETE")
if __name__ == "__main__":
    main()
