import bpy
import bmesh
import math
import os
from mathutils import Vector, Matrix, Euler
TOOLS_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Tools"
ICON_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Icons"
BARK_ALB = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Environment\Bark_Albedo.jpg"
BARK_NRM = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Environment\Bark_Normal.png"
CLAY_ALB = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Terrain\RawClay_Albedo.jpg"
CLAY_NRM = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Terrain\RawClay_Normal.png"
PREVIEW_PNG = r"C:\IndusBuilderSimulator\Temp\fix_shovel_bucket_preview.png"
def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def make_tex_mat(name, alb_path, nrm_path=None, rough=0.80, tint=(1.0, 1.0, 1.0)):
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
        if tint != (1.0, 1.0, 1.0):
            mix = nt.nodes.new("ShaderNodeMix")
            mix.data_type = 'RGBA'
            mix.blend_type = 'MULTIPLY'
            mix.inputs["Factor"].default_value = 1.0
            mix.inputs[7].default_value = (tint[0], tint[1], tint[2], 1.0)
            nt.links.new(tex.outputs["Color"], mix.inputs[6])
            nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
        else:
            nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    if nrm_path and os.path.exists(nrm_path):
        ntex = nt.nodes.new("ShaderNodeTexImage")
        nimg = bpy.data.images.load(nrm_path, check_existing=True)
        nimg.colorspace_settings.name = 'Non-Color'
        nimg.pack()
        ntex.image = nimg
        nmap = nt.nodes.new("ShaderNodeNormalMap")
        nmap.inputs["Strength"].default_value = 0.72
        nt.links.new(ntex.outputs["Color"], nmap.inputs["Color"])
        nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat
def make_color_mat(name, rgba, rough=0.84):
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
def finish_obj(name, bm, mat, uv_scale=2.2, smooth=True):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = smooth
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    apply_box_uvs(obj, uv_scale)
    return obj
def build_shovel(export_glb=True, offset=(0.0, 0.0, 0.0)):
    shaft_mat = make_tex_mat("ShovelShaftMat", BARK_ALB, BARK_NRM, 0.72, (1.18, 1.05, 0.78))
    blade_mat = make_tex_mat("ShovelBladeMat", BARK_ALB, BARK_NRM, 0.76, (0.86, 0.68, 0.48))
    rope_mat = make_color_mat("ShovelRopeMat", (0.42, 0.32, 0.18, 1.0), 0.90)
    ox, oy, oz = offset
    bm_s = bmesh.new()
    segs = 14
    rings = 14
    z_min = -0.34
    z_max = 0.46
    grid = []
    for ri in range(rings):
        t = ri / float(rings - 1)
        z = oz + z_min + (z_max - z_min) * t
        bulge = 0.004 if (ri in (3, 7, 11)) else 0.0
        r = 0.021 + bulge - t * 0.002
        row = []
        for s in range(segs):
            a = (s / float(segs)) * math.pi * 2.0
            row.append(bm_s.verts.new((ox + math.cos(a) * r, oy + math.sin(a) * r, z)))
        grid.append(row)
    for ri in range(rings - 1):
        for s in range(segs):
            ns = (s + 1) % segs
            bm_s.faces.new((grid[ri][s], grid[ri][ns], grid[ri + 1][ns], grid[ri + 1][s]))
    bm_s.faces.new(grid[0][::-1])
    bm_s.faces.new(grid[-1])
    shaft = finish_obj("ShovelShaft", bm_s, shaft_mat, 2.2, True)
    bm_b = bmesh.new()
    b_rows = 10
    b_cols = 9
    top_v = []
    bot_v = []
    for ri in range(b_rows):
        t = ri / float(b_rows - 1)
        z = oz - 0.30 - t * 0.34
        half_w = 0.030 + math.sin(min(1.0, t * 1.15) * math.pi * 0.5) * 0.088
        if t > 0.62:
            half_w *= 1.0 - ((t - 0.62) / 0.38) * 0.58
        thick = 0.015 * (1.0 - t * 0.65)
        cup = 0.026 * math.sin(t * math.pi * 0.9)
        tr = []
        br = []
        for ci in range(b_cols):
            u = (ci / float(b_cols - 1)) * 2.0 - 1.0
            x = ox + u * half_w
            scoop_y = (1.0 - u * u) * cup
            y_mid = oy - scoop_y + t * 0.015
            tr.append(bm_b.verts.new((x, y_mid + thick * 0.5, z)))
            br.append(bm_b.verts.new((x, y_mid - thick * 0.5, z)))
        top_v.append(tr)
        bot_v.append(br)
    for ri in range(b_rows - 1):
        for ci in range(b_cols - 1):
            bm_b.faces.new((top_v[ri][ci], top_v[ri][ci + 1], top_v[ri + 1][ci + 1], top_v[ri + 1][ci]))
            bm_b.faces.new((bot_v[ri][ci + 1], bot_v[ri][ci], bot_v[ri + 1][ci], bot_v[ri + 1][ci + 1]))
    for ci in range(b_cols - 1):
        bm_b.faces.new((top_v[0][ci + 1], top_v[0][ci], bot_v[0][ci], bot_v[0][ci + 1]))
        bm_b.faces.new((top_v[-1][ci], top_v[-1][ci + 1], bot_v[-1][ci + 1], bot_v[-1][ci]))
    for ri in range(b_rows - 1):
        bm_b.faces.new((top_v[ri][0], top_v[ri + 1][0], bot_v[ri + 1][0], bot_v[ri][0]))
        bm_b.faces.new((top_v[ri + 1][-1], top_v[ri][-1], bot_v[ri][-1], bot_v[ri + 1][-1]))
    blade = finish_obj("ShovelBlade", bm_b, blade_mat, 2.4, True)
    bm_r = bmesh.new()
    for wi in range(5):
        wz = oz - 0.345 + wi * 0.018
        m = Matrix.Translation((ox, oy, wz))
        bmesh.ops.create_cone(bm_r, cap_ends=True, segments=14, radius1=0.031, radius2=0.030, depth=0.014, matrix=m)
    wraps = finish_obj("ShovelWrap", bm_r, rope_mat, 3.0, True)
    if export_glb:
        bpy.ops.export_scene.gltf(filepath=os.path.join(TOOLS_DIR, "bamboo_shovel.glb"), export_format='GLB', export_materials='EXPORT', export_yup=True)
        render_icon("icon_bamboo_shovel.png", -0.08, 1.25)
    return [shaft, blade, wraps]
def build_clay_bucket(export_glb=True, offset=(0.0, 0.0, 0.0)):
    wood_mat = make_tex_mat("BucketWoodMat", BARK_ALB, BARK_NRM, 0.80, (1.10, 0.96, 0.76))
    rope_mat = make_color_mat("BucketRopeMat", (0.36, 0.27, 0.16, 1.0), 0.90)
    clay_mat = make_tex_mat("BucketClayMat", CLAY_ALB, CLAY_NRM, 0.58, (0.92, 0.80, 0.70))
    ox, oy, oz = offset
    bm = bmesh.new()
    b_top_z = oz - 0.12
    b_bot_z = oz - 0.38
    r_top = 0.155
    r_bot = 0.122
    staves = 12
    for i in range(staves):
        a = (i / float(staves)) * math.pi * 2.0
        ca = math.cos(a)
        sa = math.sin(a)
        r_mid = (r_top + r_bot) * 0.5
        z_mid = (b_top_z + b_bot_z) * 0.5
        tilt = math.atan2(r_top - r_bot, b_top_z - b_bot_z)
        m = Matrix.Translation((ox + ca * r_mid, oy + sa * r_mid, z_mid)) @ Euler((0.0, 0.0, a), 'XYZ').to_matrix().to_4x4() @ Euler((0.0, tilt, 0.0), 'XYZ').to_matrix().to_4x4() @ Matrix.Diagonal((0.020, 0.072, b_top_z - b_bot_z, 1.0))
        bmesh.ops.create_cube(bm, size=1.0, matrix=m)
    m_bot = Matrix.Translation((ox, oy, b_bot_z + 0.015))
    bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=r_bot - 0.005, radius2=r_bot - 0.005, depth=0.026, matrix=m_bot)
    body = finish_obj("BucketBody", bm, wood_mat, 2.0, False)
    bm_h = bmesh.new()
    for hz, hr in ((b_bot_z + 0.055, r_bot + 0.016), (b_top_z - 0.050, r_top + 0.005)):
        segs = 20
        prev_l = prev_r = None
        for s in range(segs + 1):
            a = (s / float(segs)) * math.pi * 2.0
            m = Matrix.Translation((ox + math.cos(a) * hr, oy + math.sin(a) * hr, hz)) @ Euler((0.0, 0.0, a), 'XYZ').to_matrix().to_4x4() @ Matrix.Diagonal((0.014, 0.052, 0.024, 1.0))
            bmesh.ops.create_cube(bm_h, size=1.0, matrix=m)
    arch_segs = 14
    for s in range(arch_segs):
        t0 = s / float(arch_segs)
        t1 = (s + 1) / float(arch_segs)
        a0 = t0 * math.pi
        a1 = t1 * math.pi
        p0 = Vector((ox + math.cos(a0) * r_top, oy, b_top_z - 0.02 + math.sin(a0) * 0.145))
        p1 = Vector((ox + math.cos(a1) * r_top, oy, b_top_z - 0.02 + math.sin(a1) * 0.145))
        mid = (p0 + p1) * 0.5
        d = p1 - p0
        quat = Vector((0.0, 0.0, 1.0)).rotation_difference(d.normalized())
        m = Matrix.Translation(mid) @ quat.to_matrix().to_4x4()
        bmesh.ops.create_cone(bm_h, cap_ends=True, segments=8, radius1=0.012, radius2=0.012, depth=d.length * 1.15, matrix=m)
    hoops = finish_obj("BucketHandleAndHoops", bm_h, rope_mat, 2.5, True)
    bm_c = bmesh.new()
    m_c = Matrix.Translation((ox, oy, 0.08)) @ Matrix.Diagonal((r_top * 0.84, r_top * 0.84, 0.095, 1.0))
    bmesh.ops.create_icosphere(bm_c, subdivisions=2, radius=1.0, matrix=m_c)
    for v in bm_c.verts:
        if v.co.z < 0.0:
            v.co.z = 0.0
    fill = finish_obj("BucketFill", bm_c, clay_mat, 2.8, True)
    fill.location = (0.0, 0.0, b_bot_z + 0.03)
    if export_glb:
        bpy.ops.export_scene.gltf(filepath=os.path.join(TOOLS_DIR, "clay_bucket.glb"), export_format='GLB', export_materials='EXPORT', export_yup=True)
        render_icon("icon_clay_bucket.png", -0.20, 0.62)
    return [body, hoops, fill]
def render_icon(filename, target_z, ortho_scale):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 14
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 128
    scene.render.resolution_y = 128
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    cam_d = bpy.data.cameras.new("ICam")
    cam_d.type = 'ORTHO'
    cam_d.ortho_scale = ortho_scale
    cam_o = bpy.data.objects.new("ICam", cam_d)
    bpy.context.collection.objects.link(cam_o)
    cam_o.location = (1.3, -1.5, target_z + 0.85)
    cam_o.rotation_euler = (Vector((0.0, 0.0, target_z)) - cam_o.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_o
    world = bpy.data.worlds.new("IW")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.85, 0.87, 0.88, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.85
    scene.world = world
    sun_d = bpy.data.lights.new("Sun", type='SUN')
    sun_d.energy = 3.2
    sun_o = bpy.data.objects.new("Sun", sun_d)
    bpy.context.collection.objects.link(sun_o)
    sun_o.rotation_euler = (math.radians(42), math.radians(-24), math.radians(28))
    scene.render.filepath = os.path.join(ICON_DIR, filename)
    bpy.ops.render.render(write_still=True)
def render_preview():
    clear_scene()
    os.makedirs(os.path.dirname(PREVIEW_PNG), exist_ok=True)
    build_shovel(False, (-0.32, 0.0, 0.15))
    build_clay_bucket(False, (0.34, 0.0, 0.05))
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
    cam_o.location = (0.0, -1.75, 0.15)
    cam_o.rotation_euler = (Vector((0.0, 0.0, -0.08)) - cam_o.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_o
    world = bpy.data.worlds.new("PW")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.42, 0.50, 0.56, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.85
    scene.world = world
    sun_d = bpy.data.lights.new("Sun", type='SUN')
    sun_d.energy = 3.4
    sun_o = bpy.data.objects.new("Sun", sun_d)
    bpy.context.collection.objects.link(sun_o)
    sun_o.rotation_euler = (math.radians(46), math.radians(-26), math.radians(24))
    scene.render.filepath = PREVIEW_PNG
    bpy.ops.render.render(write_still=True)
def main():
    os.makedirs(TOOLS_DIR, exist_ok=True)
    os.makedirs(ICON_DIR, exist_ok=True)
    clear_scene()
    build_shovel(True)
    clear_scene()
    build_clay_bucket(True)
    render_preview()
    print("SHOVEL_BUCKET_COMPLETE")
if __name__ == "__main__":
    main()