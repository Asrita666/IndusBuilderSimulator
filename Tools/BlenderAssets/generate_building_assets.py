import bpy
import bmesh
import math
import os
from mathutils import Vector, Matrix, Euler
OUT_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Building"
ICON_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Icons"
CLAY_ALB = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Terrain\RawClay_Albedo.jpg"
CLAY_NRM = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Terrain\RawClay_Normal.png"
BARK_ALB = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Environment\Bark_Albedo.jpg"
BARK_NRM = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Environment\Bark_Normal.png"
PREVIEW_PNG = r"C:\IndusBuilderSimulator\Temp\sprint_c_assets_preview.png"
def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def make_tex_mat(name, alb_path, nrm_path=None, rough=0.82, tint=(1.0, 1.0, 1.0)):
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
    else:
        bsdf.inputs["Base Color"].default_value = (0.48 * tint[0], 0.30 * tint[1], 0.19 * tint[2], 1.0)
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
def make_color_mat(name, rgba, rough=0.80):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = rough
    return mat
def apply_box_uvs(obj, scale=1.2):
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
def add_organic_noise(obj, amp=0.008, freq=9.5, keep_bottom_flat=True):
    me = obj.data
    for v in me.vertices:
        if keep_bottom_flat and v.co.z <= 0.008:
            continue
        p = v.co
        n = math.sin(p.x * freq + p.z * 3.1) * math.cos(p.y * freq + 1.2) + math.sin(p.z * (freq * 1.3) - p.x * 4.7) * 0.5
        v.co.x += n * amp * 0.65
        v.co.y += math.cos(p.x * freq - p.z * 5.2) * amp * 0.65
        v.co.z += n * amp * 0.35
def add_beveled_box(bm, center, size, bevel_w=0.014, segs=2):
    m = Matrix.Translation(center) @ Matrix.Diagonal((size[0], size[1], size[2], 1.0))
    res = bmesh.ops.create_cube(bm, size=1.0, matrix=m)
    verts = res["verts"]
    edges = list({e for v in verts for e in v.link_edges})
    if bevel_w > 0.0:
        bmesh.ops.bevel(bm, geom=edges, offset=bevel_w, segments=segs, affect='EDGES', clamp_overlap=True)
def finish_mesh_obj(name, bm, mat, uv_scale=1.25, smooth=False, noise_amp=0.0):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = smooth
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    if noise_amp > 0.0:
        add_organic_noise(obj, amp=noise_amp)
    apply_box_uvs(obj, uv_scale)
    return obj
def export_current_glb(filename):
    bpy.ops.export_scene.gltf(filepath=os.path.join(OUT_DIR, filename), export_format='GLB', export_materials='EXPORT', export_yup=True)
def render_icon(filename, target_z=0.18, ortho_scale=1.4):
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
    cam_o.location = (1.6, -1.8, target_z + 1.35)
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
def build_mold_brick(export_glb=True, offset=(0.0, 0.0, 0.0)):
    wood_mat = make_tex_mat("MoldWoodMat", BARK_ALB, BARK_NRM, 0.86, (0.95, 0.85, 0.72))
    rope_mat = make_color_mat("MoldRopeMat", (0.46, 0.36, 0.21, 1.0), 0.90)
    clay_mat = make_tex_mat("MoldClayMat", CLAY_ALB, CLAY_NRM, 0.62, (0.82, 0.72, 0.64))
    ox, oy, oz = offset
    w, d, h, t = 0.84, 0.48, 0.14, 0.036
    bm = bmesh.new()
    add_beveled_box(bm, (ox, oy - d * 0.5 + t * 0.5, oz + h * 0.5), (w + 0.08, t, h), 0.006, 1)
    add_beveled_box(bm, (ox, oy + d * 0.5 - t * 0.5, oz + h * 0.5), (w + 0.08, t, h), 0.006, 1)
    add_beveled_box(bm, (ox - w * 0.5 + t * 0.5, oy, oz + h * 0.5), (t, d + 0.06, h), 0.006, 1)
    add_beveled_box(bm, (ox + w * 0.5 - t * 0.5, oy, oz + h * 0.5), (t, d + 0.06, h), 0.006, 1)
    add_beveled_box(bm, (ox, oy, oz + h * 0.5), (t * 0.78, d - t, h * 0.96), 0.004, 1)
    add_beveled_box(bm, (ox, oy, oz + h * 0.5), (w - t, t * 0.78, h * 0.96), 0.004, 1)
    frame = finish_mesh_obj("MoldBrickFrame", bm, wood_mat, 1.8)
    bm_r = bmesh.new()
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_beveled_box(bm_r, (ox + sx * (w * 0.5 - t * 0.5), oy + sy * (d * 0.5 - t * 0.5), oz + h * 0.5), (0.056, 0.056, 0.030), 0.005, 1)
    ropes = finish_mesh_obj("MoldBrickWraps", bm_r, rope_mat, 2.0)
    bm_c = bmesh.new()
    cw = (w - t * 3.0) * 0.5
    cd = (d - t * 3.0) * 0.5
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            cx = ox + sx * (cw * 0.5 + t * 0.42)
            cy = oy + sy * (cd * 0.5 + t * 0.42)
            add_beveled_box(bm_c, (cx, cy, (h * 0.88) * 0.5), (cw * 0.95, cd * 0.95, h * 0.88), 0.008, 1)
    fill = finish_mesh_obj("MoldFill", bm_c, clay_mat, 2.2, smooth=False, noise_amp=0.004)
    fill.location = (0.0, 0.0, oz + 0.004)
    if export_glb:
        export_current_glb("mold_brick.glb")
        render_icon("icon_mold_brick.png", 0.08, 1.08)
    return [frame, ropes, fill]
def build_mold_wall_block(export_glb=True, offset=(0.0, 0.0, 0.0)):
    wood_mat = make_tex_mat("MoldWoodMat", BARK_ALB, BARK_NRM, 0.86, (0.94, 0.84, 0.70))
    rope_mat = make_color_mat("MoldRopeMat", (0.46, 0.36, 0.21, 1.0), 0.90)
    clay_mat = make_tex_mat("MoldClayMat", CLAY_ALB, CLAY_NRM, 0.62, (0.82, 0.72, 0.64))
    ox, oy, oz = offset
    w, d, h, t = 1.06, 0.42, 0.36, 0.044
    bm = bmesh.new()
    add_beveled_box(bm, (ox, oy - d * 0.5 + t * 0.5, oz + h * 0.5), (w + 0.14, t, h), 0.007, 1)
    add_beveled_box(bm, (ox, oy + d * 0.5 - t * 0.5, oz + h * 0.5), (w + 0.14, t, h), 0.007, 1)
    add_beveled_box(bm, (ox - w * 0.5 + t * 0.5, oy, oz + h * 0.5), (t, d + 0.10, h), 0.007, 1)
    add_beveled_box(bm, (ox + w * 0.5 - t * 0.5, oy, oz + h * 0.5), (t, d + 0.10, h), 0.007, 1)
    frame = finish_mesh_obj("MoldBlockFrame", bm, wood_mat, 1.4)
    bm_r = bmesh.new()
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_beveled_box(bm_r, (ox + sx * (w * 0.5 - t * 0.5), oy + sy * (d * 0.5 - t * 0.5), oz + h * 0.26), (0.068, 0.068, 0.036), 0.005, 1)
            add_beveled_box(bm_r, (ox + sx * (w * 0.5 - t * 0.5), oy + sy * (d * 0.5 - t * 0.5), oz + h * 0.74), (0.068, 0.068, 0.036), 0.005, 1)
    ropes = finish_mesh_obj("MoldBlockWraps", bm_r, rope_mat, 2.0)
    bm_c = bmesh.new()
    add_beveled_box(bm_c, (ox, oy, (h * 0.90) * 0.5), (w - t * 2.1, d - t * 2.1, h * 0.90), 0.012, 1)
    fill = finish_mesh_obj("MoldFill", bm_c, clay_mat, 1.4, smooth=False, noise_amp=0.006)
    fill.location = (0.0, 0.0, oz + 0.005)
    if export_glb:
        export_current_glb("mold_wall_block.glb")
        render_icon("icon_mold_block.png", 0.18, 1.38)
    return [frame, ropes, fill]
def build_clay_brick(export_glb=True, offset=(0.0, 0.0, 0.0)):
    clay_mat = make_tex_mat("RawClayMat", CLAY_ALB, CLAY_NRM, 0.84)
    ox, oy, oz = offset
    bm = bmesh.new()
    add_beveled_box(bm, (ox, oy, oz + 0.065), (0.34, 0.18, 0.13), 0.014, 2)
    obj = finish_mesh_obj("ClayBrick", bm, clay_mat, 2.6, smooth=False, noise_amp=0.004)
    if export_glb:
        export_current_glb("clay_brick.glb")
        render_icon("icon_clay_brick.png", 0.07, 0.48)
    return [obj]
def build_clay_wall_block(export_glb=True, offset=(0.0, 0.0, 0.0)):
    clay_mat = make_tex_mat("RawClayMat", CLAY_ALB, CLAY_NRM, 0.86)
    ox, oy, oz = offset
    bm = bmesh.new()
    add_beveled_box(bm, (ox, oy, oz + 0.325), (1.00, 0.34, 0.65), 0.020, 2)
    obj = finish_mesh_obj("ClayWallBlock", bm, clay_mat, 1.15, smooth=False, noise_amp=0.009)
    if export_glb:
        export_current_glb("clay_wall_block.glb")
        render_icon("icon_clay_wall_block.png", 0.32, 1.35)
    return [obj]
def build_clay_slab(export_glb=True, offset=(0.0, 0.0, 0.0)):
    clay_mat = make_tex_mat("RawClayMat", CLAY_ALB, CLAY_NRM, 0.86)
    ox, oy, oz = offset
    bm = bmesh.new()
    add_beveled_box(bm, (ox, oy, oz + 0.08), (1.00, 1.00, 0.16), 0.016, 2)
    obj = finish_mesh_obj("ClaySlab", bm, clay_mat, 1.1, smooth=False, noise_amp=0.006)
    if export_glb:
        export_current_glb("clay_slab.glb")
        render_icon("icon_clay_slab.png", 0.08, 1.48)
    return [obj]
def build_clay_stairs(export_glb=True, offset=(0.0, 0.0, 0.0)):
    clay_mat = make_tex_mat("RawClayMat", CLAY_ALB, CLAY_NRM, 0.86)
    ox, oy, oz = offset
    bm = bmesh.new()
    sh = 0.65 / 3.0
    sd = 1.00 / 3.0
    add_beveled_box(bm, (ox, oy - 0.50 + sd * 0.5, oz + sh * 0.5), (1.00, sd, sh), 0.012, 1)
    add_beveled_box(bm, (ox, oy - 0.50 + sd * 1.5, oz + sh), (1.00, sd + 0.01, sh * 2.0), 0.012, 1)
    add_beveled_box(bm, (ox, oy - 0.50 + sd * 2.5, oz + sh * 1.5), (1.00, sd + 0.01, sh * 3.0), 0.012, 1)
    obj = finish_mesh_obj("ClayStairs", bm, clay_mat, 1.1, smooth=False, noise_amp=0.007)
    if export_glb:
        export_current_glb("clay_stairs.glb")
        render_icon("icon_clay_stairs.png", 0.30, 1.48)
    return [obj]
def build_clay_pillar(export_glb=True, offset=(0.0, 0.0, 0.0)):
    clay_mat = make_tex_mat("RawClayMat", CLAY_ALB, CLAY_NRM, 0.86)
    ox, oy, oz = offset
    bm = bmesh.new()
    add_beveled_box(bm, (ox, oy, oz + 0.07), (0.40, 0.40, 0.14), 0.014, 1)
    add_beveled_box(bm, (ox, oy, oz + 0.72), (0.32, 0.32, 1.16), 0.022, 2)
    add_beveled_box(bm, (ox, oy, oz + 1.24), (0.38, 0.38, 0.12), 0.012, 1)
    obj = finish_mesh_obj("ClayPillar", bm, clay_mat, 1.25, smooth=False, noise_amp=0.006)
    if export_glb:
        export_current_glb("clay_pillar.glb")
        render_icon("icon_clay_pillar.png", 0.65, 1.65)
    return [obj]
def build_clay_arch(export_glb=True, offset=(0.0, 0.0, 0.0)):
    clay_mat = make_tex_mat("RawClayMat", CLAY_ALB, CLAY_NRM, 0.86)
    ox, oy, oz = offset
    bm = bmesh.new()
    add_beveled_box(bm, (ox - 0.39, oy, oz + 0.45), (0.22, 0.34, 0.90), 0.014, 1)
    add_beveled_box(bm, (ox + 0.39, oy, oz + 0.45), (0.22, 0.34, 0.90), 0.014, 1)
    segs = 8
    r_in = 0.28
    r_out = 0.50
    half_y = 0.17
    for i in range(segs):
        a0 = (i / float(segs)) * math.pi
        a1 = ((i + 1) / float(segs)) * math.pi
        p_in0 = (ox + math.cos(a0) * r_in, oz + 0.80 + math.sin(a0) * r_in)
        p_in1 = (ox + math.cos(a1) * r_in, oz + 0.80 + math.sin(a1) * r_in)
        p_out0 = (ox + math.cos(a0) * r_out, min(oz + 1.30, oz + 0.80 + math.sin(a0) * r_out))
        p_out1 = (ox + math.cos(a1) * r_out, min(oz + 1.30, oz + 0.80 + math.sin(a1) * r_out))
        f_verts = [
            bm.verts.new((p_in0[0], oy - half_y, p_in0[1])),
            bm.verts.new((p_out0[0], oy - half_y, p_out0[1])),
            bm.verts.new((p_out1[0], oy - half_y, p_out1[1])),
            bm.verts.new((p_in1[0], oy - half_y, p_in1[1])),
        ]
        b_verts = [
            bm.verts.new((p_in0[0], oy + half_y, p_in0[1])),
            bm.verts.new((p_out0[0], oy + half_y, p_out0[1])),
            bm.verts.new((p_out1[0], oy + half_y, p_out1[1])),
            bm.verts.new((p_in1[0], oy + half_y, p_in1[1])),
        ]
        bm.faces.new(f_verts)
        bm.faces.new(b_verts[::-1])
        bm.faces.new((f_verts[0], f_verts[3], b_verts[3], b_verts[0]))
        bm.faces.new((f_verts[1], b_verts[1], b_verts[2], f_verts[2]))
    obj = finish_mesh_obj("ClayArch", bm, clay_mat, 1.15, smooth=False, noise_amp=0.006)
    if export_glb:
        export_current_glb("clay_arch.glb")
        render_icon("icon_clay_arch.png", 0.65, 1.72)
    return [obj]
def render_preview():
    clear_scene()
    os.makedirs(os.path.dirname(PREVIEW_PNG), exist_ok=True)
    ground_mat = make_color_mat("PGround", (0.20, 0.22, 0.18, 1.0), 0.94)
    bm_g = bmesh.new()
    bmesh.ops.create_grid(bm_g, x_segments=1, y_segments=1, size=10.0)
    finish_mesh_obj("Ground", bm_g, ground_mat, 1.0)
    build_mold_brick(False, (-2.6, -0.5, 0.0))
    build_mold_wall_block(False, (-1.2, -0.5, 0.0))
    build_clay_brick(False, (0.0, -0.5, 0.0))
    build_clay_wall_block(False, (1.2, -0.5, 0.0))
    build_clay_slab(False, (-2.2, 1.1, 0.0))
    build_clay_stairs(False, (-0.7, 1.1, 0.0))
    build_clay_pillar(False, (0.6, 1.1, 0.0))
    build_clay_arch(False, (1.9, 1.1, 0.0))
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 18
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    cam_d = bpy.data.cameras.new("PCam")
    cam_d.lens = 35
    cam_o = bpy.data.objects.new("PCam", cam_d)
    bpy.context.collection.objects.link(cam_o)
    cam_o.location = (-0.2, -4.4, 2.3)
    cam_o.rotation_euler = (Vector((-0.2, 0.3, 0.35)) - cam_o.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_o
    world = bpy.data.worlds.new("PW")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.45, 0.55, 0.65, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.85
    scene.world = world
    sun_d = bpy.data.lights.new("Sun", type='SUN')
    sun_d.energy = 3.2
    sun_o = bpy.data.objects.new("Sun", sun_d)
    bpy.context.collection.objects.link(sun_o)
    sun_o.rotation_euler = (math.radians(46), math.radians(-26), math.radians(24))
    scene.render.filepath = PREVIEW_PNG
    bpy.ops.render.render(write_still=True)
def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(ICON_DIR, exist_ok=True)
    for fn in (build_mold_brick, build_mold_wall_block, build_clay_brick, build_clay_wall_block, build_clay_slab, build_clay_stairs, build_clay_pillar, build_clay_arch):
        clear_scene()
        fn(True)
    render_preview()
    print("SPRINT_C_ASSETS_COMPLETE")
if __name__ == "__main__":
    main()