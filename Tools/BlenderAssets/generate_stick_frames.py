import bpy
import bmesh
import math
import os
from mathutils import Vector, Matrix, Euler
OUT_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Building"
ICON_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Icons"
BARK_ALB = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Environment\Bark_Albedo.jpg"
BARK_NRM = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Environment\Bark_Normal.png"
CLAY_ALB = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Terrain\RawClay_Albedo.jpg"
CLAY_NRM = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Terrain\RawClay_Normal.png"
PREVIEW_PNG = r"C:\IndusBuilderSimulator\Temp\stick_frames_preview.png"
def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def make_tex_mat(name, alb_path, nrm_path=None, rough=0.84, tint=(1.0, 1.0, 1.0)):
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
def make_color_mat(name, rgba, rough=0.88):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = rough
    return mat
def apply_box_uvs(obj, scale=1.6):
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
def add_pole(bm, p0, p1, r, segs=10):
    v0 = Vector(p0)
    v1 = Vector(p1)
    d = v1 - v0
    mid = (v0 + v1) * 0.5
    quat = Vector((0.0, 0.0, 1.0)).rotation_difference(d.normalized())
    m = Matrix.Translation(mid) @ quat.to_matrix().to_4x4()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=segs, radius1=r, radius2=r * 0.94, depth=d.length, matrix=m)
def finish_obj(name, bm, mat, uv_scale=1.6, smooth=True):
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
def build_stick_frame_wall(export_glb=True, offset=(0.0, 0.0, 0.0)):
    wood_mat = make_tex_mat("StickWoodMat", BARK_ALB, BARK_NRM, 0.84, (1.12, 0.96, 0.72))
    rope_mat = make_color_mat("StickRopeMat", (0.44, 0.34, 0.19, 1.0), 0.92)
    clay_mat = make_tex_mat("StickClayMat", CLAY_ALB, CLAY_NRM, 0.86)
    ox, oy, oz = offset
    bm_w = bmesh.new()
    for sx in (-0.45, 0.0, 0.45):
        add_pole(bm_w, (ox + sx, oy, oz), (ox + sx, oy, oz + 1.30), 0.042 if sx != 0.0 else 0.036, 10)
    for hz in (0.14, 0.48, 0.84, 1.20):
        add_pole(bm_w, (ox - 0.50, oy + 0.038, oz + hz), (ox + 0.50, oy + 0.038, oz + hz), 0.028, 8)
        add_pole(bm_w, (ox - 0.50, oy - 0.038, oz + hz), (ox + 0.50, oy - 0.038, oz + hz), 0.028, 8)
    wood = finish_obj("StickFrameWallWood", bm_w, wood_mat, 1.8, True)
    bm_r = bmesh.new()
    for sx in (-0.45, 0.0, 0.45):
        for hz in (0.14, 0.84, 1.20):
            m = Matrix.Translation((ox + sx, oy, oz + hz)) @ Matrix.Diagonal((0.105, 0.13, 0.085, 1.0))
            bmesh.ops.create_cube(bm_r, size=1.0, matrix=m)
    ropes = finish_obj("StickFrameWallRopes", bm_r, rope_mat, 2.5, False)
    bm_c = bmesh.new()
    m_c = Matrix.Translation((ox, oy, 0.65)) @ Matrix.Diagonal((0.98, 0.22, 1.28, 1.0))
    res = bmesh.ops.create_cube(bm_c, size=1.0, matrix=m_c)
    edges = list({e for v in res["verts"] for e in v.link_edges})
    bmesh.ops.bevel(bm_c, geom=edges, offset=0.016, segments=2, affect='EDGES', clamp_overlap=True)
    fill = finish_obj("ClayFill", bm_c, clay_mat, 1.15, False)
    fill.location = (0.0, 0.0, oz)
    if export_glb:
        bpy.ops.export_scene.gltf(filepath=os.path.join(OUT_DIR, "stick_frame_wall.glb"), export_format='GLB', export_materials='EXPORT', export_yup=True)
        render_icon("icon_stick_frame_wall.png", 0.65, 1.75)
    return [wood, ropes, fill]
def build_stick_frame_roof(export_glb=True, offset=(0.0, 0.0, 0.0)):
    wood_mat = make_tex_mat("StickWoodMat", BARK_ALB, BARK_NRM, 0.84, (1.12, 0.96, 0.72))
    rope_mat = make_color_mat("StickRopeMat", (0.44, 0.34, 0.19, 1.0), 0.92)
    clay_mat = make_tex_mat("StickClayMat", CLAY_ALB, CLAY_NRM, 0.86)
    ox, oy, oz = offset
    bm_w = bmesh.new()
    for sx in (-0.42, 0.0, 0.42):
        add_pole(bm_w, (ox + sx, oy - 0.50, oz + 0.048), (ox + sx, oy + 0.50, oz + 0.048), 0.040, 10)
    for sy in (-0.40, -0.14, 0.14, 0.40):
        add_pole(bm_w, (ox - 0.50, oy + sy, oz + 0.105), (ox + 0.50, oy + sy, oz + 0.105), 0.028, 8)
    wood = finish_obj("StickFrameRoofWood", bm_w, wood_mat, 1.8, True)
    bm_r = bmesh.new()
    for sx in (-0.42, 0.42):
        for sy in (-0.40, 0.40):
            m = Matrix.Translation((ox + sx, oy + sy, oz + 0.078)) @ Matrix.Diagonal((0.10, 0.10, 0.11, 1.0))
            bmesh.ops.create_cube(bm_r, size=1.0, matrix=m)
    ropes = finish_obj("StickFrameRoofRopes", bm_r, rope_mat, 2.5, False)
    bm_c = bmesh.new()
    m_c = Matrix.Translation((ox, oy, 0.11)) @ Matrix.Diagonal((0.98, 0.98, 0.18, 1.0))
    res = bmesh.ops.create_cube(bm_c, size=1.0, matrix=m_c)
    edges = list({e for v in res["verts"] for e in v.link_edges})
    bmesh.ops.bevel(bm_c, geom=edges, offset=0.015, segments=2, affect='EDGES', clamp_overlap=True)
    fill = finish_obj("ClayFill", bm_c, clay_mat, 1.15, False)
    fill.location = (0.0, 0.0, oz)
    if export_glb:
        bpy.ops.export_scene.gltf(filepath=os.path.join(OUT_DIR, "stick_frame_roof.glb"), export_format='GLB', export_materials='EXPORT', export_yup=True)
        render_icon("icon_stick_frame_roof.png", 0.10, 1.48)
    return [wood, ropes, fill]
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
    cam_o.location = (1.6, -1.8, target_z + 1.25)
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
    w = build_stick_frame_wall(False, (-0.75, 0.0, 0.0))
    w[2].scale = (1.0, 1.0, 0.52)
    r = build_stick_frame_roof(False, (0.75, 0.0, 0.0))
    r[2].scale = (1.0, 1.0, 0.001)
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 16
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    cam_d = bpy.data.cameras.new("PCam")
    cam_d.lens = 35
    cam_o = bpy.data.objects.new("PCam", cam_d)
    bpy.context.collection.objects.link(cam_o)
    cam_o.location = (0.0, -3.4, 1.55)
    cam_o.rotation_euler = (Vector((0.0, 0.0, 0.45)) - cam_o.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_o
    world = bpy.data.worlds.new("PW")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.42, 0.50, 0.56, 1.0)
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
    clear_scene()
    build_stick_frame_wall(True)
    clear_scene()
    build_stick_frame_roof(True)
    render_preview()
    print("STICK_FRAMES_COMPLETE")
if __name__ == "__main__":
    main()