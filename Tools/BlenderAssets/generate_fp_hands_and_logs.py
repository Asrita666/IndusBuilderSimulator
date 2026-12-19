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
PREVIEW_PNG = r"C:\IndusBuilderSimulator\Temp\b4_hands_logs_preview.png"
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
    root.location = (side * 0.25, -0.05, -0.19)
    verts = [
        (0.0, 0.02, -0.02),
        (-side * 0.028, -0.15, 0.015),
        (-side * 0.052, -0.32, 0.048),
        (-side * 0.072, -0.45, 0.068),
    ]
    edges = [(0, 1), (1, 2), (2, 3)]
    radii = [
        (0.052, 0.048),
        (0.044, 0.040),
        (0.035, 0.031),
        (0.032, 0.025),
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
    px, py, pz = -side * 0.072, -0.46, 0.068
    add_ellipsoid(bm_h, (px, py, pz), (0.034, 0.052, 0.036), (0.08, 0.0, side * 0.10), 3)
    for fi in range(4):
        z_off = 0.026 - fi * 0.0165
        x_curl = px - side * 0.022
        add_ellipsoid(bm_h, (x_curl, py - 0.038, pz + z_off), (0.016, 0.024, 0.010), (0.12, 0.0, side * 0.35), 2)
        add_ellipsoid(bm_h, (x_curl - side * 0.012, py - 0.018, pz + z_off - 0.008), (0.012, 0.018, 0.009), (0.0, side * 0.45, 0.0), 2)
    add_ellipsoid(bm_h, (px - side * 0.014, py - 0.010, pz + 0.034), (0.014, 0.028, 0.013), (-0.38, 0.0, side * 0.28), 2)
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
    rem.voxel_size = 0.0075
    rem.use_smooth_shade = True
    bpy.ops.object.modifier_apply(modifier="Remesh")
    sm = arm.modifiers.new("Smooth", 'SMOOTH')
    sm.factor = 0.48
    sm.iterations = 5
    bpy.ops.object.modifier_apply(modifier="Smooth")
    dec = arm.modifiers.new("Decimate", 'DECIMATE')
    dec.ratio = min(1.0, 2200.0 / max(1, len(arm.data.polygons) * 2))
    bpy.ops.object.modifier_apply(modifier="Decimate")
    set_smooth(arm)
    apply_box_uvs(arm, 2.5)
    set_mat(arm, skin_mat)
    arm.parent = root
    bm_s = bmesh.new()
    for seg in range(1):
        m = Matrix.Translation((-side * 0.016, -0.07, -0.002)) @ Euler((math.radians(82.0), 0.0, side * math.radians(10.0)), 'XYZ').to_matrix().to_4x4()
        bmesh.ops.create_cone(bm_s, cap_ends=False, segments=16, radius1=0.062, radius2=0.056, depth=0.22, matrix=m)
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
        mount.location = (-side * 0.085, -0.475, 0.072)
        mount.parent = root
    return root
def build_fp_arms():
    clear_scene()
    skin_mat = make_tex_mat("FPSkinMat", SKIN_TEX, None, 0.62)
    sleeve_mat = make_tex_mat("FPSleeveMat", VEST_TEX, None, 0.84)
    build_single_fp_arm("FP_Arm_L", -1.0, skin_mat, sleeve_mat)
    build_single_fp_arm("FP_Arm_R", 1.0, skin_mat, sleeve_mat)
    os.makedirs(CHAR_DIR, exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=os.path.join(CHAR_DIR, "fp_arms.glb"), export_format='GLB', export_materials='EXPORT', export_yup=True)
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
    skin_mat = make_tex_mat("FPSkinMat", SKIN_TEX, None, 0.62)
    sleeve_mat = make_tex_mat("FPSleeveMat", VEST_TEX, None, 0.84)
    build_single_fp_arm("FP_Arm_L", -1.0, skin_mat, sleeve_mat)
    build_single_fp_arm("FP_Arm_R", 1.0, skin_mat, sleeve_mat)
    log = build_timber_log(None)
    log.location = (-0.28, -1.35, -0.35)
    log.rotation_euler = (0.0, 0.0, 0.4)
    leaf = build_palm_leaf(None)
    leaf.location = (0.35, -1.35, -0.32)
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 18
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    cam_d = bpy.data.cameras.new("PCam")
    cam_d.lens = 28
    cam_o = bpy.data.objects.new("PCam", cam_d)
    bpy.context.collection.objects.link(cam_o)
    cam_o.location = (0.0, 0.05, 0.0)
    cam_o.rotation_euler = (math.radians(82.0), 0.0, math.radians(180.0))
    scene.camera = cam_o
    world = bpy.data.worlds.new("PW")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.28, 0.34, 0.38, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.8
    scene.world = world
    sun_d = bpy.data.lights.new("Sun", type='SUN')
    sun_d.energy = 3.2
    sun_o = bpy.data.objects.new("Sun", sun_d)
    bpy.context.collection.objects.link(sun_o)
    sun_o.rotation_euler = (math.radians(48), math.radians(-22), math.radians(24))
    scene.render.filepath = PREVIEW_PNG
    bpy.ops.render.render(write_still=True)
def main():
    os.makedirs(PICKUP_DIR, exist_ok=True)
    os.makedirs(ICON_DIR, exist_ok=True)
    build_fp_arms()
    clear_scene()
    build_timber_log(os.path.join(PICKUP_DIR, "timber_log.glb"))
    render_icon("icon_timber_log.png")
    clear_scene()
    build_palm_leaf(os.path.join(PICKUP_DIR, "palm_leaf.glb"))
    render_icon("icon_palm_leaf.png")
    render_preview()
    print("B4_HANDS_LOGS_COMPLETE")
if __name__ == "__main__":
    main()
