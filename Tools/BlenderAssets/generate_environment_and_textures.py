import bpy
import bmesh
import math
import os
from mathutils import Vector, Euler
OUTPUT_ROOT = r"C:\IndusBuilderSimulator\Assets\Art"
PREVIEW_ROOT = r"C:\IndusBuilderSimulator\Tools\BlenderAssets\Previews"
def ensure_dirs():
    for sub in ["Environment", "Textures/Terrain"]:
        os.makedirs(os.path.join(OUTPUT_ROOT, sub), exist_ok=True)
    os.makedirs(PREVIEW_ROOT, exist_ok=True)
def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def set_smooth(obj):
    if obj.type != 'MESH':
        return
    for p in obj.data.polygons:
        p.use_smooth = True
def apply_smart_uv(obj):
    if obj.type != 'MESH':
        return
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02)
    bpy.ops.object.mode_set(mode='OBJECT')
    obj.select_set(False)
def make_procedural_pbr(name, base_col, dark_col, rough_min, rough_max, noise_scale=18.0, bump_strength=0.25):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex_coord = nt.nodes.new("ShaderNodeTexCoord")
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = noise_scale
    noise.inputs["Detail"].default_value = 8.0
    noise.inputs["Roughness"].default_value = 0.65
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.25
    ramp.color_ramp.elements[0].color = dark_col
    ramp.color_ramp.elements[1].position = 0.78
    ramp.color_ramp.elements[1].color = base_col
    rough_map = nt.nodes.new("ShaderNodeMapRange")
    rough_map.inputs["From Min"].default_value = 0.0
    rough_map.inputs["From Max"].default_value = 1.0
    rough_map.inputs["To Min"].default_value = rough_min
    rough_map.inputs["To Max"].default_value = rough_max
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = bump_strength
    bump.inputs["Distance"].default_value = 0.015
    nt.links.new(tex_coord.outputs["Object"], noise.inputs["Vector"])
    nt.links.new(noise.outputs["Fac"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(noise.outputs["Fac"], rough_map.inputs["Value"])
    nt.links.new(rough_map.outputs["Result"], bsdf.inputs["Roughness"])
    nt.links.new(noise.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat
def add_displace(obj, strength=0.04, scale=3.0, name="Disp"):
    tex = bpy.data.textures.new(name + "_Tex", type='CLOUDS')
    tex.noise_scale = 1.0 / max(scale, 0.1)
    tex.noise_depth = 3
    mod = obj.modifiers.new(name=name, type='DISPLACE')
    mod.texture = tex
    mod.texture_coords = 'LOCAL'
    mod.strength = strength
    mod.mid_level = 0.5
def render_preview(objs, asset_name):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 20
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 640
    scene.render.resolution_y = 480
    world = bpy.data.worlds.new("PreviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.16, 0.21, 0.17, 1.0)
        bg.inputs["Strength"].default_value = 0.9
    min_v = Vector((1e9, 1e9, 1e9))
    max_v = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        if o.type == 'MESH':
            for v in o.bound_box:
                wv = o.matrix_world @ Vector(v)
                min_v.x = min(min_v.x, wv.x)
                min_v.y = min(min_v.y, wv.y)
                min_v.z = min(min_v.z, wv.z)
                max_v.x = max(max_v.x, wv.x)
                max_v.y = max(max_v.y, wv.y)
                max_v.z = max(max_v.z, wv.z)
    center = (min_v + max_v) * 0.5
    size = (max_v - min_v).length
    dist = max(size * 1.35, 0.6)
    cam_data = bpy.data.cameras.new("Cam")
    cam_obj = bpy.data.objects.new("Cam", cam_data)
    scene.collection.objects.link(cam_obj)
    cam_obj.location = center + Vector((dist * 0.72, -dist * 0.72, dist * 0.42))
    cam_obj.rotation_euler = (center - cam_obj.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_obj
    key_data = bpy.data.lights.new("Key", type='AREA')
    key_data.energy = dist * dist * 120.0
    key_data.size = dist * 0.8
    key_data.color = (1.0, 0.95, 0.86)
    key_obj = bpy.data.objects.new("Key", key_data)
    scene.collection.objects.link(key_obj)
    key_obj.location = center + Vector((dist, -dist * 0.5, dist * 1.3))
    key_obj.rotation_euler = (center - key_obj.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(PREVIEW_ROOT, f"{asset_name}.png")
    bpy.ops.render.render(write_still=True)
def finalize_and_export(objs, rel_path):
    bpy.ops.object.select_all(action='DESELECT')
    root = bpy.data.objects.new("Root", None)
    bpy.context.collection.objects.link(root)
    for o in objs:
        if o.type == 'MESH':
            bpy.context.view_layer.objects.active = o
            for m in list(o.modifiers):
                bpy.ops.object.modifier_apply(modifier=m.name)
            set_smooth(o)
            apply_smart_uv(o)
            o.parent = root
    for o in objs:
        o.select_set(True)
    root.select_set(True)
    out_path = os.path.join(OUTPUT_ROOT, rel_path)
    bpy.ops.export_scene.gltf(
        filepath=out_path,
        use_selection=True,
        export_format='GLB',
        export_apply=True,
        export_materials='EXPORT',
        export_normals=True,
        export_tangents=True
    )
    render_preview(objs, os.path.splitext(os.path.basename(rel_path))[0])
def build_palm_tree():
    clear_scene()
    trunk_mat = make_procedural_pbr("PalmBark", (0.30, 0.22, 0.14, 1.0), (0.16, 0.11, 0.06, 1.0), 0.78, 0.94, 24.0, 0.45)
    frond_mat = make_procedural_pbr("PalmFrond", (0.16, 0.36, 0.09, 1.0), (0.08, 0.20, 0.04, 1.0), 0.48, 0.72, 16.0, 0.22)
    bm = bmesh.new()
    rings = 24
    segs = 14
    height = 5.4
    grid = []
    for r in range(rings):
        t = r / float(rings - 1)
        z = t * height
        bend_x = 0.55 * math.pow(t, 1.6)
        bend_y = 0.18 * math.sin(t * math.pi)
        ring_step = (r % 2) * 0.015
        rad = (0.21 * (1.0 - 0.52 * t)) + ring_step
        row = []
        for s in range(segs):
            ang = (s / float(segs)) * 2.0 * math.pi
            row.append(bm.verts.new((bend_x + rad * math.cos(ang), bend_y + rad * math.sin(ang), z)))
        grid.append(row)
    for r in range(rings - 1):
        for s in range(segs):
            ns = (s + 1) % segs
            bm.faces.new((grid[r][s], grid[r][ns], grid[r+1][ns], grid[r+1][s]))
    mesh = bpy.data.meshes.new("PalmTrunk_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    trunk = bpy.data.objects.new("Palm_Trunk", mesh)
    bpy.context.collection.objects.link(trunk)
    trunk.data.materials.append(trunk_mat)
    parts = [trunk]
    crown_pos = Vector((0.55, 0.0, height - 0.05))
    frond_count = 10
    for f in range(frond_count):
        yaw = (f / float(frond_count)) * 2.0 * math.pi + (0.2 if f % 2 == 0 else -0.15)
        pitch = 0.35 if f % 2 == 0 else 0.65
        bm_f = bmesh.new()
        steps_f = 12
        frond_len = 2.15
        prev_l = None
        prev_r = None
        prev_c = None
        for i in range(steps_f):
            ft = i / float(steps_f - 1)
            dist = ft * frond_len
            droop = -0.75 * math.pow(ft, 1.8) + pitch * dist * 0.45
            w = 0.36 * math.sin(ft * math.pi) + 0.03
            if i == steps_f - 1:
                w = 0.01
            c = bm_f.verts.new((0.0, dist, droop + 0.03))
            l = bm_f.verts.new((-w, dist, droop - 0.04 * w))
            r_v = bm_f.verts.new((w, dist, droop - 0.04 * w))
            if prev_c is not None:
                bm_f.faces.new((prev_l, prev_c, c, l))
                bm_f.faces.new((prev_c, prev_r, r_v, c))
            prev_l, prev_c, prev_r = l, c, r_v
        fm = bpy.data.meshes.new(f"PalmFrond_{f}_Mesh")
        bm_f.to_mesh(fm)
        bm_f.free()
        frond = bpy.data.objects.new(f"Palm_Frond_{f}", fm)
        bpy.context.collection.objects.link(frond)
        frond.location = crown_pos
        frond.rotation_euler = Euler((0.0, 0.0, yaw), 'XYZ')
        solid = frond.modifiers.new("Solidify", type='SOLIDIFY')
        solid.thickness = 0.008
        frond.data.materials.append(frond_mat)
        parts.append(frond)
    finalize_and_export(parts, "Environment/palm_tree.glb")
def build_bamboo_clump():
    clear_scene()
    stalk_mat = make_procedural_pbr("LiveBamboo", (0.24, 0.42, 0.14, 1.0), (0.14, 0.25, 0.07, 1.0), 0.36, 0.56, 16.0, 0.18)
    leaf_mat = make_procedural_pbr("BambooLeaf", (0.18, 0.44, 0.11, 1.0), (0.10, 0.28, 0.05, 1.0), 0.45, 0.68, 22.0, 0.16)
    parts = []
    offsets = [
        (0.0, 0.0, 4.2, 0.036, 0.04, 0.02),
        (0.22, 0.12, 3.8, 0.032, 0.08, 0.05),
        (-0.18, 0.16, 4.5, 0.038, -0.07, 0.06),
        (0.14, -0.22, 3.4, 0.029, 0.05, -0.09),
        (-0.20, -0.14, 3.9, 0.033, -0.06, -0.05),
    ]
    for idx, (ox, oy, h, rad, rx, ry) in enumerate(offsets):
        bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=rad, depth=h, location=(ox, oy, h * 0.5))
        stalk = bpy.context.active_object
        stalk.name = f"BambooClump_Stalk_{idx}"
        stalk.rotation_euler = Euler((rx, ry, 0.0), 'XYZ')
        bm = bmesh.new()
        bm.from_mesh(stalk.data)
        bmesh.ops.subdivide_edges(bm, edges=bm.edges, cuts=14, use_grid_fill=True)
        for v in bm.verts:
            zl = v.co.z + h * 0.5
            t = zl / h
            sr = 1.0 - 0.35 * t
            for n in range(1, 7):
                nz = (n / 7.0) * h
                d = abs(zl - nz)
                if d < 0.018:
                    sr += 0.15 * (1.0 - d / 0.018)
            v.co.x *= sr
            v.co.y *= sr
        bm.to_mesh(stalk.data)
        bm.free()
        stalk.data.materials.append(stalk_mat)
        parts.append(stalk)
        for lf in range(4):
            ang = idx * 1.3 + lf * 1.57
            lz = h * (0.58 + lf * 0.10)
            bm_l = bmesh.new()
            v0 = bm_l.verts.new((0.0, 0.0, 0.0))
            v1 = bm_l.verts.new((-0.05, 0.20, 0.03))
            v2 = bm_l.verts.new((0.05, 0.20, 0.03))
            v3 = bm_l.verts.new((0.0, 0.45, -0.08))
            bm_l.faces.new((v0, v1, v3, v2))
            lm = bpy.data.meshes.new(f"BambooLeaf_{idx}_{lf}_Mesh")
            bm_l.to_mesh(lm)
            bm_l.free()
            leaf = bpy.data.objects.new(f"BambooLeaf_{idx}_{lf}", lm)
            bpy.context.collection.objects.link(leaf)
            leaf.location = (ox + math.sin(ry) * lz * 0.5, oy - math.sin(rx) * lz * 0.5, lz)
            leaf.rotation_euler = Euler((0.1, 0.0, ang), 'XYZ')
            leaf.data.materials.append(leaf_mat)
            parts.append(leaf)
    finalize_and_export(parts, "Environment/bamboo_clump.glb")
def build_mossy_rock():
    clear_scene()
    rock_mat = make_procedural_pbr("JungleRock", (0.28, 0.29, 0.26, 1.0), (0.14, 0.15, 0.13, 1.0), 0.72, 0.92, 12.0, 0.42)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4, radius=0.62, location=(0, 0, 0.36))
    rock = bpy.context.active_object
    rock.name = "Mossy_Rock"
    rock.scale = (1.35, 1.05, 0.74)
    bpy.ops.object.transform_apply(scale=True)
    add_displace(rock, strength=0.14, scale=2.2, name="RockMacro")
    add_displace(rock, strength=0.04, scale=7.5, name="RockMicro")
    nt = rock_mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    moss_ramp = nt.nodes.new("ShaderNodeValToRGB")
    moss_ramp.color_ramp.elements[0].position = 0.45
    moss_ramp.color_ramp.elements[0].color = (0.0, 0.0, 0.0, 1.0)
    moss_ramp.color_ramp.elements[1].position = 0.72
    moss_ramp.color_ramp.elements[1].color = (1.0, 1.0, 1.0, 1.0)
    mix_col = nt.nodes.new("ShaderNodeMix")
    mix_col.data_type = 'RGBA'
    mix_col.inputs[7].default_value = (0.14, 0.27, 0.08, 1.0)
    base_link = bsdf.inputs["Base Color"].links[0].from_socket
    nt.links.new(geo.outputs["Normal"], sep.inputs["Vector"])
    nt.links.new(sep.outputs["Z"], moss_ramp.inputs["Fac"])
    nt.links.new(moss_ramp.outputs["Color"], mix_col.inputs[0])
    nt.links.new(base_link, mix_col.inputs[6])
    nt.links.new(mix_col.outputs[2], bsdf.inputs["Base Color"])
    rock.data.materials.append(rock_mat)
    finalize_and_export([rock], "Environment/mossy_rock.glb")
def bake_terrain_texture_set(name, col_a, col_b, rough_min, rough_max, noise_scale, detail, voronoi_mix, bump_str):
    clear_scene()
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 16
    bpy.ops.mesh.primitive_plane_add(size=2.0, location=(0, 0, 0))
    plane = bpy.context.active_object
    mat = bpy.data.materials.new(name=name + "_Mat")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep_uv = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["UV"], sep_uv.inputs["Vector"])
    def make_trig(op, inp_sock):
        m = nt.nodes.new("ShaderNodeMath")
        m.operation = op
        mul = nt.nodes.new("ShaderNodeMath")
        mul.operation = 'MULTIPLY'
        mul.inputs[1].default_value = 2.0 * math.pi
        nt.links.new(inp_sock, mul.inputs[0])
        nt.links.new(mul.outputs["Value"], m.inputs[0])
        return m.outputs["Value"]
    cu = make_trig('COSINE', sep_uv.outputs["X"])
    su = make_trig('SINE', sep_uv.outputs["X"])
    cv = make_trig('COSINE', sep_uv.outputs["Y"])
    sv = make_trig('SINE', sep_uv.outputs["Y"])
    comb_vec = nt.nodes.new("ShaderNodeCombineXYZ")
    nt.links.new(cu, comb_vec.inputs["X"])
    nt.links.new(su, comb_vec.inputs["Y"])
    nt.links.new(cv, comb_vec.inputs["Z"])
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.noise_dimensions = '4D'
    noise.inputs["Scale"].default_value = noise_scale * 0.35
    noise.inputs["Detail"].default_value = detail
    noise.inputs["Roughness"].default_value = 0.65
    vor = nt.nodes.new("ShaderNodeTexVoronoi")
    vor.voronoi_dimensions = '4D'
    vor.inputs["Scale"].default_value = noise_scale * 0.25
    mix_fac = nt.nodes.new("ShaderNodeMix")
    mix_fac.data_type = 'FLOAT'
    mix_fac.inputs[0].default_value = voronoi_mix
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.22
    ramp.color_ramp.elements[0].color = col_a
    ramp.color_ramp.elements[1].position = 0.78
    ramp.color_ramp.elements[1].color = col_b
    rmap = nt.nodes.new("ShaderNodeMapRange")
    rmap.inputs["From Min"].default_value = 0.0
    rmap.inputs["From Max"].default_value = 1.0
    rmap.inputs["To Min"].default_value = rough_min
    rmap.inputs["To Max"].default_value = rough_max
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = bump_str
    bump.inputs["Distance"].default_value = 0.02
    nt.links.new(comb_vec.outputs["Vector"], noise.inputs["Vector"])
    nt.links.new(sv, noise.inputs["W"])
    nt.links.new(comb_vec.outputs["Vector"], vor.inputs["Vector"])
    nt.links.new(sv, vor.inputs["W"])
    nt.links.new(noise.outputs["Fac"], mix_fac.inputs[2])
    nt.links.new(vor.outputs["Distance"], mix_fac.inputs[3])
    nt.links.new(mix_fac.outputs[0], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(mix_fac.outputs[0], rmap.inputs["Value"])
    nt.links.new(rmap.outputs["Result"], bsdf.inputs["Roughness"])
    nt.links.new(mix_fac.outputs[0], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    plane.data.materials.append(mat)
    tex_dir = os.path.join(OUTPUT_ROOT, "Textures", "Terrain")
    res = 1024
    img_node = nt.nodes.new("ShaderNodeTexImage")
    nt.nodes.active = img_node
    for pass_name, bake_type, colorspace in [
        ("Albedo", 'DIFFUSE', 'sRGB'),
        ("Normal", 'NORMAL', 'Non-Color'),
        ("Roughness", 'ROUGHNESS', 'Non-Color'),
    ]:
        img = bpy.data.images.new(f"{name}_{pass_name}", width=res, height=res)
        img.colorspace_settings.name = colorspace
        img_node.image = img
        if bake_type == 'DIFFUSE':
            scene.render.bake.use_pass_direct = False
            scene.render.bake.use_pass_indirect = False
            scene.render.bake.use_pass_color = True
        bpy.ops.object.bake(type=bake_type)
        out_file = os.path.join(tex_dir, f"{name}_{pass_name}.png")
        img.filepath_raw = out_file
        img.file_format = 'PNG'
        img.save()
def main():
    ensure_dirs()
    build_palm_tree()
    build_bamboo_clump()
    build_mossy_rock()
    bake_terrain_texture_set("Topsoil", (0.11, 0.08, 0.05, 1.0), (0.18, 0.24, 0.09, 1.0), 0.78, 0.95, 14.0, 10.0, 0.15, 0.45)
    bake_terrain_texture_set("RawClay", (0.36, 0.14, 0.08, 1.0), (0.54, 0.23, 0.13, 1.0), 0.35, 0.60, 10.0, 8.0, 0.25, 0.35)
    bake_terrain_texture_set("PlasteredClay", (0.48, 0.25, 0.15, 1.0), (0.60, 0.34, 0.20, 1.0), 0.28, 0.46, 6.0, 4.0, 0.10, 0.14)
    bake_terrain_texture_set("FiredClay", (0.55, 0.24, 0.12, 1.0), (0.68, 0.36, 0.19, 1.0), 0.60, 0.80, 16.0, 6.0, 0.35, 0.25)
    bake_terrain_texture_set("Bedrock", (0.15, 0.16, 0.15, 1.0), (0.29, 0.30, 0.28, 1.0), 0.70, 0.92, 12.0, 12.0, 0.45, 0.55)
    print("ENV_AND_TEXTURES_EXPORT_OK")
if __name__ == "__main__":
    main()
