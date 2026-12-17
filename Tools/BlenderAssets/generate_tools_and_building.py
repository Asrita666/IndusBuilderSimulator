import bpy
import bmesh
import math
import os
from mathutils import Vector, Matrix, Euler
OUTPUT_ROOT = r"C:\IndusBuilderSimulator\Assets\Art"
PREVIEW_ROOT = r"C:\IndusBuilderSimulator\Tools\BlenderAssets\Previews"
def ensure_dirs():
    for sub in ["Tools", "Building", "Environment", "Textures/Terrain"]:
        os.makedirs(os.path.join(OUTPUT_ROOT, sub), exist_ok=True)
    os.makedirs(PREVIEW_ROOT, exist_ok=True)
def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def set_smooth_with_auto(obj):
    if obj.type != 'MESH':
        return
    for poly in obj.data.polygons:
        poly.use_smooth = True
def make_procedural_pbr(name, base_col, dark_col, rough_min, rough_max, noise_scale=18.0, bump_strength=0.25, metallic=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Metallic"].default_value = metallic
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
def add_displace(obj, strength=0.008, scale=8.0, name="Disp"):
    tex = bpy.data.textures.new(name + "_Tex", type='CLOUDS')
    tex.noise_scale = 1.0 / max(scale, 0.1)
    tex.noise_depth = 3
    mod = obj.modifiers.new(name=name, type='DISPLACE')
    mod.texture = tex
    mod.texture_coords = 'LOCAL'
    mod.strength = strength
    mod.mid_level = 0.5
def finalize_and_export(objs, rel_path):
    bpy.ops.object.select_all(action='DESELECT')
    root = bpy.data.objects.new("Root", None)
    bpy.context.collection.objects.link(root)
    for o in objs:
        if o.type == 'MESH':
            bpy.context.view_layer.objects.active = o
            for m in list(o.modifiers):
                bpy.ops.object.modifier_apply(modifier=m.name)
            set_smooth_with_auto(o)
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
def render_preview(objs, asset_name):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 24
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
    dist = max(size * 1.45, 0.45)
    cam_data = bpy.data.cameras.new("Cam")
    cam_obj = bpy.data.objects.new("Cam", cam_data)
    scene.collection.objects.link(cam_obj)
    cam_obj.location = center + Vector((dist * 0.72, -dist * 0.72, dist * 0.48))
    direction = center - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_obj
    key_data = bpy.data.lights.new("Key", type='AREA')
    key_data.energy = dist * dist * 120.0
    key_data.size = dist * 0.8
    key_data.color = (1.0, 0.95, 0.86)
    key_obj = bpy.data.objects.new("Key", key_data)
    scene.collection.objects.link(key_obj)
    key_obj.location = center + Vector((dist, -dist * 0.5, dist * 1.3))
    key_obj.rotation_euler = (center - key_obj.location).to_track_quat('-Z', 'Y').to_euler()
    fill_data = bpy.data.lights.new("Fill", type='AREA')
    fill_data.energy = dist * dist * 40.0
    fill_data.size = dist * 1.2
    fill_data.color = (0.72, 0.88, 1.0)
    fill_obj = bpy.data.objects.new("Fill", fill_data)
    scene.collection.objects.link(fill_obj)
    fill_obj.location = center + Vector((-dist, dist * 0.6, dist * 0.5))
    fill_obj.rotation_euler = (center - fill_obj.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(PREVIEW_ROOT, f"{asset_name}.png")
    bpy.ops.render.render(write_still=True)
def add_vine_wrap(name, center_z, radius, turns, height, mat, tilt_x=0.0):
    curve_data = bpy.data.curves.new(name=name + "_Curve", type='CURVE')
    curve_data.dimensions = '3D'
    curve_data.bevel_depth = 0.0045
    curve_data.bevel_resolution = 3
    spline = curve_data.splines.new('POLY')
    steps = turns * 18
    spline.points.add(steps - 1)
    for i in range(steps):
        t = i / float(steps - 1)
        ang = t * turns * 2.0 * math.pi
        r = radius + 0.0015 * math.sin(ang * 3.0)
        z = center_z - height * 0.5 + t * height
        spline.points[i].co = (r * math.cos(ang), r * math.sin(ang), z, 1.0)
    obj = bpy.data.objects.new(name, curve_data)
    obj.rotation_euler.x = tilt_x
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.convert(target='MESH')
    obj = bpy.context.active_object
    obj.data.materials.append(mat)
    return obj
def build_digging_stick():
    clear_scene()
    wood_mat = make_procedural_pbr("Hardwood", (0.28, 0.16, 0.08, 1.0), (0.14, 0.08, 0.04, 1.0), 0.65, 0.88, 22.0, 0.3)
    char_mat = make_procedural_pbr("CharredTip", (0.07, 0.05, 0.04, 1.0), (0.03, 0.02, 0.02, 1.0), 0.72, 0.94, 30.0, 0.35)
    vine_mat = make_procedural_pbr("VineLashing", (0.36, 0.28, 0.14, 1.0), (0.22, 0.16, 0.07, 1.0), 0.75, 0.92, 26.0, 0.28)
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.021, depth=1.18, location=(0, 0, 0.59))
    shaft = bpy.context.active_object
    shaft.name = "DiggingStick_Shaft"
    bm = bmesh.new()
    bm.from_mesh(shaft.data)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges, cuts=6, use_grid_fill=True)
    for v in bm.verts:
        z_local = v.co.z + 0.59
        bend_x = 0.018 * math.sin(z_local * 3.1)
        bend_y = 0.012 * math.cos(z_local * 2.3)
        taper = 1.0
        if z_local < 0.18:
            taper = max(0.16, z_local / 0.18)
        elif z_local > 1.02:
            taper = 1.08
        v.co.x = v.co.x * taper + bend_x
        v.co.y = v.co.y * taper * 0.92 + bend_y
    bm.to_mesh(shaft.data)
    bm.free()
    add_displace(shaft, strength=0.004, scale=10.0, name="WoodGrain")
    shaft.data.materials.append(wood_mat)
    bpy.ops.mesh.primitive_cone_add(vertices=14, radius1=0.019, radius2=0.003, depth=0.19, location=(0.005, 0.011, 0.095))
    tip = bpy.context.active_object
    tip.name = "DiggingStick_Tip"
    tip.rotation_euler.x = math.radians(180)
    tip.data.materials.append(char_mat)
    wrap1 = add_vine_wrap("DiggingStick_WrapTop", 0.95, 0.0225, 7, 0.12, vine_mat)
    wrap1.location = (0.018 * math.sin(0.95 * 3.1), 0.012 * math.cos(0.95 * 2.3), 0.0)
    wrap2 = add_vine_wrap("DiggingStick_WrapMid", 0.24, 0.022, 5, 0.07, vine_mat)
    wrap2.location = (0.018 * math.sin(0.24 * 3.1), 0.012 * math.cos(0.24 * 2.3), 0.0)
    finalize_and_export([shaft, tip, wrap1, wrap2], "Tools/digging_stick.glb")
def build_bamboo_pole_mesh(name, length, radius, nodes_count, mat):
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=radius, depth=length, location=(0, 0, length * 0.5))
    obj = bpy.context.active_object
    obj.name = name
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges, cuts=nodes_count * 4, use_grid_fill=True)
    for v in bm.verts:
        z_local = v.co.z + length * 0.5
        t = z_local / length
        scale_r = 1.0 - 0.08 * t
        for n in range(1, nodes_count):
            nz = (n / float(nodes_count)) * length
            d = abs(z_local - nz)
            if d < 0.016:
                scale_r += 0.14 * (1.0 - d / 0.016)
        v.co.x *= scale_r
        v.co.y *= scale_r
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.materials.append(mat)
    return obj
def build_bamboo_shovel():
    clear_scene()
    bamboo_mat = make_procedural_pbr("BambooHandle", (0.48, 0.44, 0.20, 1.0), (0.30, 0.28, 0.11, 1.0), 0.42, 0.65, 16.0, 0.18)
    blade_mat = make_procedural_pbr("BambooBlade", (0.40, 0.34, 0.16, 1.0), (0.24, 0.19, 0.08, 1.0), 0.52, 0.78, 22.0, 0.24)
    vine_mat = make_procedural_pbr("VineLashing", (0.35, 0.25, 0.12, 1.0), (0.20, 0.14, 0.06, 1.0), 0.75, 0.92, 26.0, 0.28)
    handle = build_bamboo_pole_mesh("Shovel_Handle", 1.15, 0.019, 5, bamboo_mat)
    handle.location.z = 0.22 + 1.15 * 0.5
    bm = bmesh.new()
    rows = 12
    cols = 10
    blade_len = 0.30
    blade_w = 0.18
    verts_grid = []
    for r in range(rows):
        v_t = r / float(rows - 1)
        z = v_t * blade_len
        width_scale = 0.55 + 0.45 * math.sin(v_t * math.pi * 0.75)
        if v_t < 0.18:
            width_scale = 0.35 + 0.65 * (v_t / 0.18)
        row_verts = []
        for c in range(cols):
            u_t = c / float(cols - 1) - 0.5
            x = u_t * blade_w * width_scale
            y = -0.028 * (1.0 - 4.0 * u_t * u_t)
            row_verts.append(bm.verts.new((x, y, z)))
        verts_grid.append(row_verts)
    for r in range(rows - 1):
        for c in range(cols - 1):
            bm.faces.new((verts_grid[r][c], verts_grid[r][c+1], verts_grid[r+1][c+1], verts_grid[r+1][c]))
    mesh = bpy.data.meshes.new("Shovel_Blade_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    blade = bpy.data.objects.new("Shovel_Blade", mesh)
    bpy.context.collection.objects.link(blade)
    blade.rotation_euler.x = math.radians(8.0)
    solid = blade.modifiers.new("Solidify", type='SOLIDIFY')
    solid.thickness = 0.009
    solid.offset = 0.0
    bev = blade.modifiers.new("Bevel", type='BEVEL')
    bev.width = 0.002
    bev.segments = 2
    blade.data.materials.append(blade_mat)
    wrap = add_vine_wrap("Shovel_Wrap", 0.25, 0.026, 8, 0.10, vine_mat)
    finalize_and_export([handle, blade, wrap], "Tools/bamboo_shovel.glb")
def build_clay_basket():
    clear_scene()
    wicker_mat = make_procedural_pbr("WickerWeave", (0.46, 0.33, 0.17, 1.0), (0.26, 0.17, 0.08, 1.0), 0.72, 0.90, 34.0, 0.42)
    rim_mat = make_procedural_pbr("WickerRim", (0.38, 0.26, 0.12, 1.0), (0.20, 0.12, 0.05, 1.0), 0.68, 0.88, 24.0, 0.30)
    parts = []
    rings = 11
    segs = 28
    bm = bmesh.new()
    grid = []
    for r in range(rings):
        t = r / float(rings - 1)
        z = t * 0.24
        rad = 0.12 + 0.10 * math.pow(t, 0.65)
        row = []
        for s in range(segs):
            ang = (s / float(segs)) * 2.0 * math.pi
            weave = 0.0055 * math.sin(ang * 14.0 + r * math.pi)
            rr = rad + weave
            row.append(bm.verts.new((rr * math.cos(ang), rr * math.sin(ang), z)))
        grid.append(row)
    for r in range(rings - 1):
        for s in range(segs):
            ns = (s + 1) % segs
            bm.faces.new((grid[r][s], grid[r][ns], grid[r+1][ns], grid[r+1][s]))
    center_bot = bm.verts.new((0, 0, 0.005))
    for s in range(segs):
        ns = (s + 1) % segs
        bm.faces.new((center_bot, grid[0][ns], grid[0][s]))
    mesh = bpy.data.meshes.new("Basket_Body_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    body = bpy.data.objects.new("Basket_Body", mesh)
    bpy.context.collection.objects.link(body)
    solid = body.modifiers.new("Solidify", type='SOLIDIFY')
    solid.thickness = 0.011
    body.data.materials.append(wicker_mat)
    parts.append(body)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.222, minor_radius=0.013, major_segments=32, minor_segments=10, location=(0, 0, 0.24))
    rim = bpy.context.active_object
    rim.name = "Basket_Rim"
    rim.data.materials.append(rim_mat)
    parts.append(rim)
    for side in [-1.0, 1.0]:
        bpy.ops.mesh.primitive_torus_add(major_radius=0.042, minor_radius=0.009, major_segments=20, minor_segments=8, location=(side * 0.225, 0, 0.255))
        h = bpy.context.active_object
        h.name = f"Basket_Handle_{'R' if side > 0 else 'L'}"
        h.rotation_euler.y = math.radians(90)
        h.data.materials.append(rim_mat)
        parts.append(h)
    finalize_and_export(parts, "Tools/clay_basket.glb")
def build_clay_lump():
    clear_scene()
    clay_mat = make_procedural_pbr("WetRedClay", (0.52, 0.22, 0.13, 1.0), (0.34, 0.12, 0.07, 1.0), 0.35, 0.58, 18.0, 0.35)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4, radius=0.095, location=(0, 0, 0.07))
    lump = bpy.context.active_object
    lump.name = "Clay_Lump"
    lump.scale = (1.25, 1.05, 0.78)
    bpy.ops.object.transform_apply(scale=True)
    add_displace(lump, strength=0.022, scale=4.5, name="ClayDeform1")
    add_displace(lump, strength=0.007, scale=14.0, name="ClayDeform2")
    lump.data.materials.append(clay_mat)
    finalize_and_export([lump], "Tools/clay_lump.glb")
def build_clay_jug():
    clear_scene()
    terracotta = make_procedural_pbr("FiredTerracotta", (0.58, 0.27, 0.16, 1.0), (0.38, 0.16, 0.09, 1.0), 0.58, 0.80, 20.0, 0.28)
    profile = [
        (0.00, 0.00),
        (0.065, 0.00),
        (0.075, 0.02),
        (0.115, 0.08),
        (0.122, 0.15),
        (0.098, 0.22),
        (0.052, 0.265),
        (0.044, 0.305),
        (0.058, 0.33),
        (0.052, 0.336),
        (0.036, 0.305),
        (0.042, 0.265),
        (0.088, 0.215),
        (0.105, 0.14),
        (0.055, 0.02),
        (0.00, 0.015),
    ]
    bm = bmesh.new()
    segs = 28
    rings = []
    for r, z in profile:
        if r <= 0.001:
            v = bm.verts.new((0, 0, z))
            rings.append([v])
        else:
            row = []
            for s in range(segs):
                ang = (s / float(segs)) * 2.0 * math.pi
                row.append(bm.verts.new((r * math.cos(ang), r * math.sin(ang), z)))
            rings.append(row)
    for i in range(len(rings) - 1):
        a = rings[i]
        b = rings[i + 1]
        if len(a) == 1:
            for s in range(segs):
                ns = (s + 1) % segs
                bm.faces.new((a[0], b[s], b[ns]))
        elif len(b) == 1:
            for s in range(segs):
                ns = (s + 1) % segs
                bm.faces.new((a[s], b[0], a[ns]))
        else:
            for s in range(segs):
                ns = (s + 1) % segs
                bm.faces.new((a[s], a[ns], b[ns], b[s]))
    mesh = bpy.data.meshes.new("ClayJug_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    jug = bpy.data.objects.new("Clay_Jug", mesh)
    bpy.context.collection.objects.link(jug)
    sub = jug.modifiers.new("Subsurf", type='SUBSURF')
    sub.levels = 1
    add_displace(jug, strength=0.003, scale=12.0, name="HandSculpt")
    jug.data.materials.append(terracotta)
    curve_data = bpy.data.curves.new("JugHandle_Curve", type='CURVE')
    curve_data.dimensions = '3D'
    curve_data.bevel_depth = 0.011
    curve_data.bevel_resolution = 4
    sp = curve_data.splines.new('BEZIER')
    pts = [
        (0.048, 0.0, 0.305),
        (0.145, 0.0, 0.31),
        (0.155, 0.0, 0.21),
        (0.108, 0.0, 0.16),
    ]
    sp.bezier_points.add(len(pts) - 1)
    for idx, p in enumerate(pts):
        bp = sp.bezier_points[idx]
        bp.co = p
        bp.handle_left_type = 'AUTO'
        bp.handle_right_type = 'AUTO'
    handle = bpy.data.objects.new("Clay_Jug_Handle", curve_data)
    bpy.context.collection.objects.link(handle)
    bpy.context.view_layer.objects.active = handle
    handle.select_set(True)
    bpy.ops.object.convert(target='MESH')
    handle = bpy.context.active_object
    handle.data.materials.append(terracotta)
    finalize_and_export([jug, handle], "Tools/clay_jug.glb")
def build_resin_torch():
    clear_scene()
    bamboo_mat = make_procedural_pbr("TorchBamboo", (0.38, 0.32, 0.15, 1.0), (0.22, 0.18, 0.08, 1.0), 0.55, 0.78, 18.0, 0.22)
    fiber_mat = make_procedural_pbr("DryFiber", (0.42, 0.31, 0.16, 1.0), (0.24, 0.17, 0.08, 1.0), 0.80, 0.96, 36.0, 0.40)
    resin_mat = make_procedural_pbr("DarkResin", (0.09, 0.06, 0.04, 1.0), (0.03, 0.02, 0.015, 1.0), 0.25, 0.45, 22.0, 0.32)
    pole = build_bamboo_pole_mesh("Torch_Pole", 0.68, 0.021, 3, bamboo_mat)
    bpy.ops.mesh.primitive_cylinder_add(vertices=18, radius=0.044, depth=0.14, location=(0, 0, 0.67))
    head = bpy.context.active_object
    head.name = "Torch_Head"
    sub = head.modifiers.new("Subsurf", type='SUBSURF')
    sub.levels = 2
    add_displace(head, strength=0.008, scale=14.0, name="FiberRough")
    head.data.materials.append(fiber_mat)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=0.046, location=(0, 0, 0.73))
    resin = bpy.context.active_object
    resin.name = "Torch_ResinCap"
    resin.scale = (1.0, 1.0, 0.75)
    add_displace(resin, strength=0.007, scale=10.0, name="ResinLump")
    resin.data.materials.append(resin_mat)
    wrap = add_vine_wrap("Torch_Wrap", 0.60, 0.026, 6, 0.06, fiber_mat)
    finalize_and_export([pole, head, resin, wrap], "Tools/resin_torch.glb")
def build_bamboo_pole():
    clear_scene()
    bamboo_mat = make_procedural_pbr("GreenBamboo", (0.28, 0.44, 0.16, 1.0), (0.18, 0.28, 0.09, 1.0), 0.35, 0.58, 14.0, 0.18)
    pole = build_bamboo_pole_mesh("Bamboo_Pole", 2.0, 0.042, 6, bamboo_mat)
    finalize_and_export([pole], "Building/bamboo_pole.glb")
def build_bamboo_trough():
    clear_scene()
    trough_mat = make_procedural_pbr("SplitBamboo", (0.44, 0.40, 0.18, 1.0), (0.26, 0.23, 0.09, 1.0), 0.45, 0.70, 18.0, 0.22)
    inner_mat = make_procedural_pbr("SplitBambooInner", (0.62, 0.54, 0.31, 1.0), (0.45, 0.38, 0.19, 1.0), 0.60, 0.82, 22.0, 0.25)
    vine_mat = make_procedural_pbr("VineLashing", (0.34, 0.24, 0.11, 1.0), (0.19, 0.13, 0.05, 1.0), 0.75, 0.92, 26.0, 0.28)
    bm = bmesh.new()
    segs_len = 28
    segs_arc = 14
    length = 2.0
    radius = 0.085
    grid = []
    for i in range(segs_len):
        z = (i / float(segs_len - 1) - 0.5) * length
        node_bump = 0.0
        for n in [-0.66, -0.22, 0.22, 0.66]:
            d = abs(z - n)
            if d < 0.025:
                node_bump = 0.008 * (1.0 - d / 0.025)
        row = []
        for j in range(segs_arc):
            ang = math.pi + (j / float(segs_arc - 1)) * math.pi
            r = radius + node_bump
            x = r * math.cos(ang)
            y = r * math.sin(ang)
            row.append(bm.verts.new((x, z, y + radius)))
        grid.append(row)
    for i in range(segs_len - 1):
        for j in range(segs_arc - 1):
            bm.faces.new((grid[i][j], grid[i+1][j], grid[i+1][j+1], grid[i][j+1]))
    mesh = bpy.data.meshes.new("Trough_Body_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    trough = bpy.data.objects.new("Bamboo_Trough", mesh)
    bpy.context.collection.objects.link(trough)
    solid = trough.modifiers.new("Solidify", type='SOLIDIFY')
    solid.thickness = 0.011
    trough.data.materials.append(trough_mat)
    leg1 = build_bamboo_pole_mesh("Trough_Leg1", 0.72, 0.022, 3, inner_mat)
    leg1.location = (-0.11, -0.70, -0.32)
    leg1.rotation_euler.y = math.radians(18.0)
    leg2 = build_bamboo_pole_mesh("Trough_Leg2", 0.72, 0.022, 3, inner_mat)
    leg2.location = (0.11, -0.70, -0.32)
    leg2.rotation_euler.y = math.radians(-18.0)
    leg3 = build_bamboo_pole_mesh("Trough_Leg3", 0.72, 0.022, 3, inner_mat)
    leg3.location = (-0.11, 0.70, -0.32)
    leg3.rotation_euler.y = math.radians(18.0)
    leg4 = build_bamboo_pole_mesh("Trough_Leg4", 0.72, 0.022, 3, inner_mat)
    leg4.location = (0.11, 0.70, -0.32)
    leg4.rotation_euler.y = math.radians(-18.0)
    wrap_a = add_vine_wrap("Trough_WrapA", 0.0, 0.036, 5, 0.07, vine_mat, math.radians(90))
    wrap_a.location = (0.0, -0.70, -0.02)
    wrap_b = add_vine_wrap("Trough_WrapB", 0.0, 0.036, 5, 0.07, vine_mat, math.radians(90))
    wrap_b.location = (0.0, 0.70, -0.02)
    finalize_and_export([trough, leg1, leg2, leg3, leg4, wrap_a, wrap_b], "Building/bamboo_trough.glb")
def main():
    ensure_dirs()
    build_digging_stick()
    build_bamboo_shovel()
    build_clay_basket()
    build_clay_lump()
    build_clay_jug()
    build_resin_torch()
    build_bamboo_pole()
    build_bamboo_trough()
    print("TOOLS_AND_BUILDING_EXPORT_OK")
if __name__ == "__main__":
    main()
