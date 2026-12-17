import bpy
import bmesh
import math
import os
from mathutils import Vector, Euler
OUTPUT_ROOT = r"C:\IndusBuilderSimulator\Assets\Art"
PREVIEW_ROOT = r"C:\IndusBuilderSimulator\Tools\BlenderAssets\Previews"
def ensure_dirs():
    os.makedirs(os.path.join(OUTPUT_ROOT, "Environment"), exist_ok=True)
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
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.025)
    bpy.ops.object.mode_set(mode='OBJECT')
    obj.select_set(False)
def make_procedural_pbr(name, base_col, dark_col, rough_min, rough_max, noise_scale=18.0, bump_strength=0.25):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tc = nt.nodes.new("ShaderNodeTexCoord")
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
    nt.links.new(tc.outputs["Object"], noise.inputs["Vector"])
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
def join_by_material(objs):
    by_mat = {}
    for o in objs:
        if o.type != 'MESH':
            continue
        bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers):
            bpy.ops.object.modifier_apply(modifier=m.name)
        set_smooth(o)
        mat = o.data.materials[0] if len(o.data.materials) > 0 else None
        key = mat.name if mat else "Default"
        by_mat.setdefault(key, []).append(o)
    merged = []
    for key, group in by_mat.items():
        if len(group) == 1:
            merged.append(group[0])
            continue
        bpy.ops.object.select_all(action='DESELECT')
        for o in group:
            o.select_set(True)
        bpy.context.view_layer.objects.active = group[0]
        bpy.ops.object.join()
        joined = bpy.context.active_object
        joined.name = key + "_Mesh"
        merged.append(joined)
    return merged
def bake_pbr_into_object(obj, tex_res=1024):
    if obj.type != 'MESH' or len(obj.data.materials) == 0:
        return
    mat = obj.data.materials[0]
    if mat is None or not mat.use_nodes:
        return
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 12
    scene.render.bake.margin = 4
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    nt = mat.node_tree
    bake_node = nt.nodes.new("ShaderNodeTexImage")
    nt.nodes.active = bake_node
    alb_img = bpy.data.images.new(f"{mat.name}_Alb", width=tex_res, height=tex_res)
    alb_img.colorspace_settings.name = 'sRGB'
    bake_node.image = alb_img
    scene.render.bake.use_pass_direct = False
    scene.render.bake.use_pass_indirect = False
    scene.render.bake.use_pass_color = True
    bpy.ops.object.bake(type='DIFFUSE')
    alb_img.pack()
    rgh_img = bpy.data.images.new(f"{mat.name}_Rgh", width=tex_res, height=tex_res)
    rgh_img.colorspace_settings.name = 'Non-Color'
    bake_node.image = rgh_img
    bpy.ops.object.bake(type='ROUGHNESS')
    rgh_img.pack()
    nrm_img = bpy.data.images.new(f"{mat.name}_Nrm", width=tex_res, height=tex_res)
    nrm_img.colorspace_settings.name = 'Non-Color'
    bake_node.image = nrm_img
    bpy.ops.object.bake(type='NORMAL')
    nrm_img.pack()
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Metallic"].default_value = 0.0
    t_alb = nt.nodes.new("ShaderNodeTexImage")
    t_alb.image = alb_img
    t_rgh = nt.nodes.new("ShaderNodeTexImage")
    t_rgh.image = rgh_img
    t_nrm = nt.nodes.new("ShaderNodeTexImage")
    t_nrm.image = nrm_img
    nrm_map = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(t_alb.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(t_rgh.outputs["Color"], bsdf.inputs["Roughness"])
    nt.links.new(t_nrm.outputs["Color"], nrm_map.inputs["Color"])
    nt.links.new(nrm_map.outputs["Normal"], bsdf.inputs["Normal"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    obj.select_set(False)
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
def finalize_and_export(objs, rel_path, tex_res=1024):
    merged = join_by_material(objs)
    for o in merged:
        apply_smart_uv(o)
        bake_pbr_into_object(o, tex_res=tex_res)
    bpy.ops.object.select_all(action='DESELECT')
    root = bpy.data.objects.new("Root", None)
    bpy.context.collection.objects.link(root)
    for o in merged:
        o.parent = root
        o.select_set(True)
    root.select_set(True)
    out_path = os.path.join(OUTPUT_ROOT, rel_path)
    bpy.ops.export_scene.gltf(
        filepath=out_path,
        use_selection=True,
        export_format='GLB',
        export_apply=True,
        export_materials='EXPORT',
        export_image_format='AUTO',
        export_normals=True,
        export_tangents=True
    )
    render_preview(merged, os.path.splitext(os.path.basename(rel_path))[0])
def build_palm_tree():
    clear_scene()
    trunk_mat = make_procedural_pbr("PalmBark", (0.34, 0.23, 0.14, 1.0), (0.16, 0.10, 0.05, 1.0), 0.78, 0.94, 24.0, 0.45)
    frond_mat = make_procedural_pbr("PalmFrond", (0.17, 0.42, 0.09, 1.0), (0.07, 0.22, 0.04, 1.0), 0.46, 0.70, 18.0, 0.22)
    coconut_mat = make_procedural_pbr("CoconutShell", (0.24, 0.15, 0.07, 1.0), (0.13, 0.07, 0.03, 1.0), 0.65, 0.88, 28.0, 0.32)
    bm = bmesh.new()
    rings = 28
    segs = 14
    height = 5.4
    grid = []
    for r in range(rings):
        t = r / float(rings - 1)
        z = t * height
        bend_x = 0.55 * math.pow(t, 1.6)
        bend_y = 0.18 * math.sin(t * math.pi)
        ring_step = (r % 2) * 0.022
        rad = (0.22 * (1.0 - 0.52 * t)) + ring_step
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
    for c_idx in range(4):
        c_ang = c_idx * 1.57 + 0.4
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.11, location=(crown_pos.x + 0.16 * math.cos(c_ang), crown_pos.y + 0.16 * math.sin(c_ang), crown_pos.z - 0.18))
        coco = bpy.context.active_object
        coco.name = f"Palm_Coconut_{c_idx}"
        coco.scale = (1.0, 1.0, 1.2)
        coco.data.materials.append(coconut_mat)
        parts.append(coco)
    frond_count = 12
    for f in range(frond_count):
        yaw = (f / float(frond_count)) * 2.0 * math.pi + (0.15 if f % 2 == 0 else -0.1)
        pitch = 0.25 if f % 2 == 0 else 0.58
        bm_f = bmesh.new()
        rib_steps = 16
        frond_len = 2.35
        rib_pts = []
        for i in range(rib_steps):
            ft = i / float(rib_steps - 1)
            dist = ft * frond_len
            droop = -0.82 * math.pow(ft, 1.85) + pitch * dist * 0.48
            rib_pts.append((ft, dist, droop))
        for i in range(rib_steps - 1):
            t0, d0, z0 = rib_pts[i]
            t1, d1, z1 = rib_pts[i + 1]
            v00 = bm_f.verts.new((-0.022 * (1.0 - t0 * 0.6), d0, z0))
            v01 = bm_f.verts.new((0.022 * (1.0 - t0 * 0.6), d0, z0))
            v10 = bm_f.verts.new((-0.022 * (1.0 - t1 * 0.6), d1, z1))
            v11 = bm_f.verts.new((0.022 * (1.0 - t1 * 0.6), d1, z1))
            bm_f.faces.new((v00, v01, v11, v10))
            if i >= 1 and i <= rib_steps - 2:
                leaf_span = 0.44 * math.sin(t0 * math.pi) + 0.06
                for side in [-1.0, 1.0]:
                    b0 = bm_f.verts.new((0.0, d0, z0))
                    b1 = bm_f.verts.new((0.0, d0 + 0.055, z0 + (z1 - z0) * 0.4))
                    mid = bm_f.verts.new((side * leaf_span * 0.55, d0 + 0.14, z0 - 0.04))
                    tip = bm_f.verts.new((side * leaf_span, d0 + 0.25, z0 - 0.18 * leaf_span))
                    if side > 0:
                        bm_f.faces.new((b0, b1, mid))
                        bm_f.faces.new((b1, tip, mid))
                    else:
                        bm_f.faces.new((b0, mid, b1))
                        bm_f.faces.new((b1, mid, tip))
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
    finalize_and_export(parts, "Environment/palm_tree.glb", 1024)
def build_bamboo_clump():
    clear_scene()
    stalk_mat = make_procedural_pbr("LiveBamboo", (0.24, 0.44, 0.13, 1.0), (0.12, 0.26, 0.06, 1.0), 0.36, 0.56, 16.0, 0.18)
    leaf_mat = make_procedural_pbr("BambooLeaf", (0.16, 0.46, 0.10, 1.0), (0.08, 0.28, 0.04, 1.0), 0.45, 0.68, 22.0, 0.16)
    parts = []
    offsets = [
        (0.0, 0.0, 4.3, 0.038, 0.04, 0.02),
        (0.22, 0.12, 3.8, 0.033, 0.08, 0.05),
        (-0.18, 0.16, 4.6, 0.040, -0.07, 0.06),
        (0.14, -0.22, 3.5, 0.030, 0.05, -0.09),
        (-0.20, -0.14, 4.0, 0.034, -0.06, -0.05),
        (0.04, 0.25, 3.6, 0.031, 0.03, 0.08),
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
        for lf in range(8):
            ang = idx * 1.1 + lf * 0.95
            lz = h * (0.48 + lf * 0.062)
            bm_l = bmesh.new()
            for sub in [-0.25, 0.0, 0.25]:
                a = sub
                v0 = bm_l.verts.new((0.0, 0.0, 0.0))
                v1 = bm_l.verts.new((-0.045 + a * 0.12, 0.24, 0.04 + sub * 0.05))
                v2 = bm_l.verts.new((0.045 + a * 0.12, 0.24, 0.04 + sub * 0.05))
                v3 = bm_l.verts.new((a * 0.22, 0.52, -0.09))
                bm_l.faces.new((v0, v1, v3, v2))
            lm = bpy.data.meshes.new(f"BambooLeaf_{idx}_{lf}_Mesh")
            bm_l.to_mesh(lm)
            bm_l.free()
            leaf = bpy.data.objects.new(f"BambooLeaf_{idx}_{lf}", lm)
            bpy.context.collection.objects.link(leaf)
            leaf.location = (ox + math.sin(ry) * lz * 0.5, oy - math.sin(rx) * lz * 0.5, lz)
            leaf.rotation_euler = Euler((0.12, 0.0, ang), 'XYZ')
            solid = leaf.modifiers.new("Solidify", type='SOLIDIFY')
            solid.thickness = 0.005
            leaf.data.materials.append(leaf_mat)
            parts.append(leaf)
    finalize_and_export(parts, "Environment/bamboo_clump.glb", 1024)
def build_mossy_rock():
    clear_scene()
    rock_mat = make_procedural_pbr("JungleRock", (0.27, 0.28, 0.25, 1.0), (0.12, 0.13, 0.11, 1.0), 0.72, 0.92, 12.0, 0.48)
    nt = rock_mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    moss_ramp = nt.nodes.new("ShaderNodeValToRGB")
    moss_ramp.color_ramp.elements[0].position = 0.42
    moss_ramp.color_ramp.elements[0].color = (0.0, 0.0, 0.0, 1.0)
    moss_ramp.color_ramp.elements[1].position = 0.68
    moss_ramp.color_ramp.elements[1].color = (1.0, 1.0, 1.0, 1.0)
    mix_col = nt.nodes.new("ShaderNodeMix")
    mix_col.data_type = 'RGBA'
    mix_col.inputs[7].default_value = (0.13, 0.28, 0.07, 1.0)
    base_link = bsdf.inputs["Base Color"].links[0].from_socket
    nt.links.new(geo.outputs["Normal"], sep.inputs["Vector"])
    nt.links.new(sep.outputs["Z"], moss_ramp.inputs["Fac"])
    nt.links.new(moss_ramp.outputs["Color"], mix_col.inputs[0])
    nt.links.new(base_link, mix_col.inputs[6])
    nt.links.new(mix_col.outputs[2], bsdf.inputs["Base Color"])
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=0.68, location=(0, 0, 0.34))
    rock = bpy.context.active_object
    rock.name = "Mossy_Rock"
    rock.scale = (1.45, 1.12, 0.72)
    bpy.ops.object.transform_apply(scale=True)
    tex_v = bpy.data.textures.new("RockVoronoi", type='VORONOI')
    tex_v.noise_scale = 0.85
    tex_v.distance_metric = 'DISTANCE'
    mod_v = rock.modifiers.new("RockVoronoi", type='DISPLACE')
    mod_v.texture = tex_v
    mod_v.texture_coords = 'LOCAL'
    mod_v.strength = 0.24
    mod_v.mid_level = 0.5
    add_displace(rock, strength=0.06, scale=4.5, name="RockDetail")
    rock.data.materials.append(rock_mat)
    finalize_and_export([rock], "Environment/mossy_rock.glb", 1024)
def build_jungle_fern():
    clear_scene()
    fern_mat = make_procedural_pbr("JungleFern", (0.14, 0.42, 0.09, 1.0), (0.06, 0.22, 0.03, 1.0), 0.45, 0.70, 20.0, 0.20)
    parts = []
    fronds = 12
    for f in range(fronds):
        yaw = (f / float(fronds)) * 2.0 * math.pi + (0.12 if f % 2 == 0 else -0.08)
        elev = 0.38 if f < 6 else 0.72
        bm = bmesh.new()
        steps = 10
        flen = 0.78 if f < 6 else 0.62
        for i in range(steps - 1):
            t0 = i / float(steps - 1)
            t1 = (i + 1) / float(steps - 1)
            d0 = t0 * flen
            d1 = t1 * flen
            z0 = 0.04 + math.sin(t0 * math.pi * 0.72) * elev - 0.16 * t0 * t0
            z1 = 0.04 + math.sin(t1 * math.pi * 0.72) * elev - 0.16 * t1 * t1
            w0 = 0.15 * math.sin(t0 * math.pi) + 0.015
            w1 = 0.15 * math.sin(t1 * math.pi) + 0.015
            v0 = bm.verts.new((-w0, d0, z0))
            v1 = bm.verts.new((w0, d0, z0))
            v2 = bm.verts.new((w1, d1, z1))
            v3 = bm.verts.new((-w1, d1, z1))
            bm.faces.new((v0, v1, v2, v3))
        m = bpy.data.meshes.new(f"FernFrond_{f}_Mesh")
        bm.to_mesh(m)
        bm.free()
        obj = bpy.data.objects.new(f"FernFrond_{f}", m)
        bpy.context.collection.objects.link(obj)
        obj.rotation_euler.z = yaw
        solid = obj.modifiers.new("Solidify", type='SOLIDIFY')
        solid.thickness = 0.005
        obj.data.materials.append(fern_mat)
        parts.append(obj)
    finalize_and_export(parts, "Environment/jungle_fern.glb", 512)
def build_jungle_bush():
    clear_scene()
    stem_mat = make_procedural_pbr("BushStem", (0.24, 0.18, 0.09, 1.0), (0.14, 0.10, 0.04, 1.0), 0.72, 0.90, 22.0, 0.30)
    leaf_mat = make_procedural_pbr("BroadLeaf", (0.13, 0.37, 0.08, 1.0), (0.06, 0.19, 0.03, 1.0), 0.38, 0.62, 16.0, 0.22)
    parts = []
    leaf_count = 18
    for i in range(leaf_count):
        yaw = (i / float(leaf_count)) * 2.0 * math.pi * 1.618
        tilt = 0.35 + (i % 4) * 0.18
        rad = 0.15 + (i % 3) * 0.10
        lz = 0.22 + (i % 4) * 0.12
        bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.014, depth=0.35, location=(rad * 0.5 * math.cos(yaw), rad * 0.5 * math.sin(yaw), lz * 0.5))
        st = bpy.context.active_object
        st.name = f"BushStem_{i}"
        st.rotation_euler = Euler((tilt * math.sin(yaw), -tilt * math.cos(yaw), 0.0), 'XYZ')
        st.data.materials.append(stem_mat)
        parts.append(st)
        bm = bmesh.new()
        steps = 8
        llen = 0.56
        for s in range(steps - 1):
            t0 = s / float(steps - 1)
            t1 = (s + 1) / float(steps - 1)
            w0 = 0.20 * math.sin(t0 * math.pi) + 0.02
            w1 = 0.20 * math.sin(t1 * math.pi) + 0.02
            z0 = -0.18 * t0 * t0
            z1 = -0.18 * t1 * t1
            v0 = bm.verts.new((-w0, t0 * llen, z0))
            v1 = bm.verts.new((w0, t0 * llen, z0))
            v2 = bm.verts.new((w1, t1 * llen, z1))
            v3 = bm.verts.new((-w1, t1 * llen, z1))
            bm.faces.new((v0, v1, v2, v3))
        m = bpy.data.meshes.new(f"BushLeaf_{i}_Mesh")
        bm.to_mesh(m)
        bm.free()
        leaf = bpy.data.objects.new(f"BushLeaf_{i}", m)
        bpy.context.collection.objects.link(leaf)
        leaf.location = (rad * math.cos(yaw), rad * math.sin(yaw), lz)
        leaf.rotation_euler = Euler((0.25 - (i % 3) * 0.15, 0.0, yaw), 'XYZ')
        solid = leaf.modifiers.new("Solidify", type='SOLIDIFY')
        solid.thickness = 0.006
        leaf.data.materials.append(leaf_mat)
        parts.append(leaf)
    finalize_and_export(parts, "Environment/jungle_bush.glb", 1024)
def main():
    ensure_dirs()
    build_palm_tree()
    build_bamboo_clump()
    build_mossy_rock()
    build_jungle_fern()
    build_jungle_bush()
    print("ENV_BAKED_OK")
if __name__ == "__main__":
    main()
