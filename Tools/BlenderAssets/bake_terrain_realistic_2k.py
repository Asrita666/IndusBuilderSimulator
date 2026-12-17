import bpy
import bmesh
import math
import random
import os
TEX_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Terrain"
TILE = 2.0
def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def set_material(obj, mat):
    if obj.data.materials:
        obj.data.materials[0] = mat
    else:
        obj.data.materials.append(mat)
def make_noise_mat(name, col_a, col_b, col_c, scale1, scale2, rough_min, rough_max, bump_str, vor_mix=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    n1 = nt.nodes.new("ShaderNodeTexNoise")
    n1.noise_dimensions = '3D'
    n1.inputs["Scale"].default_value = scale1
    n1.inputs["Detail"].default_value = 9.0
    n1.inputs["Roughness"].default_value = 0.68
    n2 = nt.nodes.new("ShaderNodeTexNoise")
    n2.noise_dimensions = '3D'
    n2.inputs["Scale"].default_value = scale2
    n2.inputs["Detail"].default_value = 10.0
    n2.inputs["Roughness"].default_value = 0.78
    nt.links.new(tc.outputs["Object"], n1.inputs["Vector"])
    nt.links.new(tc.outputs["Object"], n2.inputs["Vector"])
    mix_n = nt.nodes.new("ShaderNodeMix")
    mix_n.data_type = 'FLOAT'
    mix_n.inputs[0].default_value = 0.45
    nt.links.new(n1.outputs["Fac"], mix_n.inputs[2])
    nt.links.new(n2.outputs["Fac"], mix_n.inputs[3])
    fac_out = mix_n.outputs[0]
    if vor_mix > 0.01:
        vor = nt.nodes.new("ShaderNodeTexVoronoi")
        vor.feature = 'DISTANCE_TO_EDGE'
        vor.inputs["Scale"].default_value = scale1 * 1.4
        nt.links.new(tc.outputs["Object"], vor.inputs["Vector"])
        mix_v = nt.nodes.new("ShaderNodeMix")
        mix_v.data_type = 'FLOAT'
        mix_v.inputs[0].default_value = vor_mix
        nt.links.new(fac_out, mix_v.inputs[2])
        nt.links.new(vor.outputs["Distance"], mix_v.inputs[3])
        fac_out = mix_v.outputs[0]
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.20
    ramp.color_ramp.elements[0].color = col_a
    e1 = ramp.color_ramp.elements.new(0.52)
    e1.color = col_b
    ramp.color_ramp.elements[2].position = 0.82
    ramp.color_ramp.elements[2].color = col_c
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
    ao.inputs["Distance"].default_value = 0.14
    nt.links.new(fac_out, ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], ao.inputs["Color"])
    mix_ao = nt.nodes.new("ShaderNodeMix")
    mix_ao.data_type = 'RGBA'
    mix_ao.blend_type = 'MULTIPLY'
    mix_ao.inputs[0].default_value = 0.55
    nt.links.new(ramp.outputs["Color"], mix_ao.inputs[6])
    nt.links.new(ao.outputs["Color"], mix_ao.inputs[7])
    nt.links.new(mix_ao.outputs[2], bsdf.inputs["Base Color"])
    rmap = nt.nodes.new("ShaderNodeMapRange")
    rmap.inputs["To Min"].default_value = rough_min
    rmap.inputs["To Max"].default_value = rough_max
    nt.links.new(fac_out, rmap.inputs["Value"])
    nt.links.new(rmap.outputs["Result"], bsdf.inputs["Roughness"])
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = bump_str
    bump.inputs["Distance"].default_value = 0.015
    nt.links.new(fac_out, bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat
def make_ground_tile(name, height_fn, mat):
    bm = bmesh.new()
    n = 72
    step = TILE / n
    verts = []
    for iy in range(n + 1):
        row = []
        y = -TILE * 0.5 + iy * step
        for ix in range(n + 1):
            x = -TILE * 0.5 + ix * step
            tx = (x + TILE * 0.5) / TILE
            ty = (y + TILE * 0.5) / TILE
            z = height_fn(tx * 2.0 * math.pi, ty * 2.0 * math.pi)
            row.append(bm.verts.new((x, y, z)))
        verts.append(row)
    for iy in range(n):
        for ix in range(n):
            bm.faces.new((verts[iy][ix], verts[iy][ix + 1], verts[iy + 1][ix + 1], verts[iy + 1][ix]))
    for f in bm.faces:
        f.smooth = True
    me = bpy.data.meshes.new(name + "_Base")
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name + "_Base", me)
    bpy.context.collection.objects.link(obj)
    set_material(obj, mat)
    return obj
def wrap_tile_instances(obj, mat):
    set_material(obj, mat)
    objs = [obj]
    for ox in (-TILE, 0.0, TILE):
        for oy in (-TILE, 0.0, TILE):
            if ox == 0.0 and oy == 0.0:
                continue
            dup = obj.copy()
            dup.data = obj.data
            dup.location = (obj.location.x + ox, obj.location.y + oy, obj.location.z)
            bpy.context.collection.objects.link(dup)
            objs.append(dup)
    return objs
def add_grass_tufts(rng, count, mat_a, mat_b):
    bm = bmesh.new()
    for i in range(count):
        cx = rng.uniform(-TILE * 0.5, TILE * 0.5)
        cy = rng.uniform(-TILE * 0.5, TILE * 0.5)
        blades = rng.randint(4, 7)
        for b in range(blades):
            ang = rng.uniform(0.0, 2.0 * math.pi)
            tilt = rng.uniform(0.04, 0.14)
            h = rng.uniform(0.05, 0.13)
            w = rng.uniform(0.008, 0.015)
            dx = math.cos(ang)
            dy = math.sin(ang)
            px = -dy * w
            py = dx * w
            v0 = bm.verts.new((cx - px, cy - py, -0.01))
            v1 = bm.verts.new((cx + px, cy + py, -0.01))
            v2 = bm.verts.new((cx + dx * tilt * 0.5 + px * 0.55, cy + dy * tilt * 0.5 + py * 0.55, h * 0.55))
            v3 = bm.verts.new((cx + dx * tilt * 0.5 - px * 0.55, cy + dy * tilt * 0.5 - py * 0.55, h * 0.55))
            v4 = bm.verts.new((cx + dx * tilt, cy + dy * tilt, h))
            bm.faces.new((v0, v1, v2, v3))
            bm.faces.new((v3, v2, v4))
    me = bpy.data.meshes.new("GrassTufts")
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new("GrassTufts", me)
    bpy.context.collection.objects.link(obj)
    wrap_tile_instances(obj, mat_a if rng.random() > 0.3 else mat_b)
def add_scattered_leaves(rng, count, mat):
    bm = bmesh.new()
    for _ in range(count):
        cx = rng.uniform(-TILE * 0.5, TILE * 0.5)
        cy = rng.uniform(-TILE * 0.5, TILE * 0.5)
        cz = rng.uniform(0.003, 0.016)
        ang = rng.uniform(0.0, 2.0 * math.pi)
        ln = rng.uniform(0.035, 0.085)
        wd = ln * rng.uniform(0.32, 0.52)
        ca = math.cos(ang)
        sa = math.sin(ang)
        def p(lx, ly, lz):
            return (cx + lx * ca - ly * sa, cy + lx * sa + ly * ca, cz + lz)
        v0 = bm.verts.new(p(-ln, 0.0, 0.004))
        v1 = bm.verts.new(p(0.0, wd, 0.0))
        v2 = bm.verts.new(p(ln, 0.0, 0.007))
        v3 = bm.verts.new(p(0.0, -wd, 0.0))
        bm.faces.new((v0, v1, v2, v3))
    me = bpy.data.meshes.new("Leaves")
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new("Leaves", me)
    bpy.context.collection.objects.link(obj)
    wrap_tile_instances(obj, mat)
def add_twigs_or_fibers(rng, count, length_min, length_max, rad_min, rad_max, mat):
    bm = bmesh.new()
    for _ in range(count):
        cx = rng.uniform(-TILE * 0.5, TILE * 0.5)
        cy = rng.uniform(-TILE * 0.5, TILE * 0.5)
        cz = rng.uniform(0.002, 0.012)
        ang = rng.uniform(0.0, 2.0 * math.pi)
        ln = rng.uniform(length_min, length_max)
        rd = rng.uniform(rad_min, rad_max)
        dx = math.cos(ang) * ln * 0.5
        dy = math.sin(ang) * ln * 0.5
        px = -math.sin(ang) * rd
        py = math.cos(ang) * rd
        v0 = bm.verts.new((cx - dx - px, cy - dy - py, cz))
        v1 = bm.verts.new((cx - dx + px, cy - dy + py, cz))
        v2 = bm.verts.new((cx + dx + px, cy + dy + py, cz))
        v3 = bm.verts.new((cx + dx - px, cy + dy - py, cz))
        v4 = bm.verts.new((cx - dx, cy - dy, cz + rd * 1.4))
        v5 = bm.verts.new((cx + dx, cy + dy, cz + rd * 1.4))
        bm.faces.new((v0, v1, v5, v4))
        bm.faces.new((v1, v2, v5))
        bm.faces.new((v2, v3, v4, v5))
        bm.faces.new((v3, v0, v4))
    me = bpy.data.meshes.new("Twigs")
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new("Twigs", me)
    bpy.context.collection.objects.link(obj)
    wrap_tile_instances(obj, mat)
def add_lumps_or_pebbles(rng, count, scale_min, scale_max, z_bias, flat_factor, mat):
    bm = bmesh.new()
    for _ in range(count):
        cx = rng.uniform(-TILE * 0.5, TILE * 0.5)
        cy = rng.uniform(-TILE * 0.5, TILE * 0.5)
        s = rng.uniform(scale_min, scale_max)
        m_sub = bmesh.new()
        bmesh.ops.create_icosphere(m_sub, subdivisions=1, radius=s)
        rot_z = rng.uniform(0, 6.28)
        ca = math.cos(rot_z)
        sa = math.sin(rot_z)
        sx = rng.uniform(0.8, 1.35)
        sy = rng.uniform(0.75, 1.25)
        sz = s * flat_factor * rng.uniform(0.7, 1.2)
        new_verts = []
        for v in m_sub.verts:
            vx = v.co.x * sx * (1.0 + rng.uniform(-0.18, 0.18))
            vy = v.co.y * sy * (1.0 + rng.uniform(-0.18, 0.18))
            vz = v.co.z * (sz / max(s, 0.001)) * (1.0 + rng.uniform(-0.15, 0.15))
            wx = cx + vx * ca - vy * sa
            wy = cy + vx * sa + vy * ca
            wz = z_bias + vz
            new_verts.append(bm.verts.new((wx, wy, wz)))
        for f in m_sub.faces:
            try:
                bm.faces.new([new_verts[v.index] for v in f.verts])
            except ValueError:
                pass
        m_sub.free()
    for f in bm.faces:
        f.smooth = True
    me = bpy.data.meshes.new("Lumps")
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new("Lumps", me)
    bpy.context.collection.objects.link(obj)
    wrap_tile_instances(obj, mat)
def setup_camera_and_lighting():
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.use_adaptive_sampling = True
    scene.render.resolution_x = 2048
    scene.render.resolution_y = 2048
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGB'
    scene.render.image_settings.color_depth = '8'
    cam_data = bpy.data.cameras.new("OrthoCam")
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = TILE
    cam_obj = bpy.data.objects.new("OrthoCam", cam_data)
    bpy.context.collection.objects.link(cam_obj)
    cam_obj.location = (0.0, 0.0, 4.0)
    cam_obj.rotation_euler = (0.0, 0.0, 0.0)
    scene.camera = cam_obj
    world = bpy.data.worlds.new("BakeWorld")
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value = (0.72, 0.72, 0.70, 1.0)
    bg.inputs["Strength"].default_value = 0.85
    scene.world = world
    sun_data = bpy.data.lights.new("TopSun", type='SUN')
    sun_data.energy = 2.6
    sun_data.angle = math.radians(18.0)
    sun_obj = bpy.data.objects.new("TopSun", sun_data)
    bpy.context.collection.objects.link(sun_obj)
    sun_obj.rotation_euler = (math.radians(24.0), math.radians(-18.0), 0.0)
def convert_materials_for_normal_pass():
    mat = bpy.data.materials.new("NormalBakeOverride")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    em = nt.nodes.new("ShaderNodeEmission")
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    v_mul = nt.nodes.new("ShaderNodeVectorMath")
    v_mul.operation = 'SCALE'
    v_mul.inputs["Scale"].default_value = 0.5
    v_add = nt.nodes.new("ShaderNodeVectorMath")
    v_add.operation = 'ADD'
    v_add.inputs[1].default_value = (0.5, 0.5, 0.5)
    nt.links.new(geo.outputs["Normal"], v_mul.inputs[0])
    nt.links.new(v_mul.outputs["Vector"], v_add.inputs[0])
    nt.links.new(v_add.outputs["Vector"], em.inputs["Color"])
    nt.links.new(em.outputs["Emission"], out.inputs["Surface"])
    return mat
def convert_materials_for_rough_pass():
    for mat in bpy.data.materials:
        if not mat.use_nodes:
            continue
        nt = mat.node_tree
        bsdf = None
        out = None
        for node in nt.nodes:
            if node.type == 'BSDF_PRINCIPLED':
                bsdf = node
            elif node.type == 'OUTPUT_MATERIAL':
                out = node
        if bsdf is None or out is None:
            continue
        em = nt.nodes.new("ShaderNodeEmission")
        rough_in = bsdf.inputs["Roughness"]
        if rough_in.is_linked:
            nt.links.new(rough_in.links[0].from_socket, em.inputs["Color"])
        else:
            v = rough_in.default_value
            em.inputs["Color"].default_value = (v, v, v, 1.0)
        nt.links.new(em.outputs["Emission"], out.inputs["Surface"])
def render_pbr_passes(name):
    scene = bpy.context.scene
    scene.view_settings.view_transform = 'Standard'
    scene.cycles.samples = 6
    scene.cycles.use_denoising = True
    scene.render.filepath = os.path.join(TEX_DIR, f"{name}_Albedo.png")
    bpy.ops.render.render(write_still=True)
    scene.view_settings.view_transform = 'Raw'
    scene.cycles.samples = 1
    scene.cycles.use_denoising = False
    convert_materials_for_rough_pass()
    scene.render.filepath = os.path.join(TEX_DIR, f"{name}_Roughness.png")
    bpy.ops.render.render(write_still=True)
    nmat = convert_materials_for_normal_pass()
    for obj in bpy.context.scene.objects:
        if obj.type == 'MESH':
            set_material(obj, nmat)
    scene.render.filepath = os.path.join(TEX_DIR, f"{name}_Normal.png")
    bpy.ops.render.render(write_still=True)
def build_topsoil():
    clear_scene()
    setup_camera_and_lighting()
    rng = random.Random(101)
    soil_mat = make_noise_mat("SoilMat", (0.045, 0.032, 0.020, 1.0), (0.095, 0.068, 0.040, 1.0), (0.16, 0.115, 0.065, 1.0), 18.0, 64.0, 0.78, 0.96, 0.85)
    grass_a = make_noise_mat("GrassA", (0.05, 0.14, 0.035, 1.0), (0.12, 0.25, 0.06, 1.0), (0.22, 0.34, 0.09, 1.0), 22.0, 50.0, 0.58, 0.82, 0.35)
    grass_b = make_noise_mat("GrassB", (0.08, 0.15, 0.03, 1.0), (0.19, 0.26, 0.06, 1.0), (0.28, 0.32, 0.10, 1.0), 24.0, 60.0, 0.60, 0.85, 0.35)
    leaf_mat = make_noise_mat("DryLeaf", (0.13, 0.08, 0.03, 1.0), (0.22, 0.14, 0.045, 1.0), (0.11, 0.16, 0.04, 1.0), 16.0, 45.0, 0.62, 0.88, 0.4)
    twig_mat = make_noise_mat("Twig", (0.09, 0.06, 0.035, 1.0), (0.16, 0.11, 0.06, 1.0), (0.24, 0.18, 0.11, 1.0), 20.0, 55.0, 0.75, 0.92, 0.5)
    pebble_mat = make_noise_mat("Pebble", (0.14, 0.14, 0.13, 1.0), (0.24, 0.23, 0.21, 1.0), (0.34, 0.32, 0.29, 1.0), 26.0, 70.0, 0.68, 0.90, 0.5)
    base = make_ground_tile("Topsoil", lambda u, v: 0.014 * math.sin(u) * math.cos(v) + 0.008 * math.sin(2.0 * u + v), soil_mat)
    wrap_tile_instances(base, soil_mat)
    add_grass_tufts(rng, 220, grass_a, grass_b)
    add_scattered_leaves(rng, 140, leaf_mat)
    add_twigs_or_fibers(rng, 85, 0.04, 0.14, 0.003, 0.007, twig_mat)
    add_lumps_or_pebbles(rng, 70, 0.012, 0.030, -0.004, 0.45, pebble_mat)
    render_pbr_passes("Topsoil")
def build_raw_clay():
    clear_scene()
    setup_camera_and_lighting()
    rng = random.Random(202)
    clay_mat = make_noise_mat("RawClayMat", (0.17, 0.065, 0.032, 1.0), (0.32, 0.135, 0.068, 1.0), (0.45, 0.22, 0.11, 1.0), 14.0, 52.0, 0.35, 0.86, 0.90, 0.28)
    clod_mat = make_noise_mat("ClayClod", (0.20, 0.08, 0.038, 1.0), (0.36, 0.15, 0.075, 1.0), (0.48, 0.24, 0.12, 1.0), 20.0, 65.0, 0.30, 0.78, 0.85, 0.20)
    root_mat = make_noise_mat("ClayRoot", (0.10, 0.06, 0.03, 1.0), (0.18, 0.12, 0.06, 1.0), (0.25, 0.17, 0.09, 1.0), 24.0, 60.0, 0.78, 0.94, 0.5)
    base = make_ground_tile("RawClay", lambda u, v: 0.022 * math.sin(u + v) + 0.011 * math.cos(3.0 * u) * math.sin(2.0 * v), clay_mat)
    wrap_tile_instances(base, clay_mat)
    add_lumps_or_pebbles(rng, 160, 0.018, 0.055, -0.008, 0.55, clod_mat)
    add_twigs_or_fibers(rng, 45, 0.05, 0.16, 0.002, 0.005, root_mat)
    render_pbr_passes("RawClay")
def build_sand():
    clear_scene()
    setup_camera_and_lighting()
    rng = random.Random(303)
    sand_mat = make_noise_mat("SandMat", (0.44, 0.35, 0.21, 1.0), (0.58, 0.47, 0.29, 1.0), (0.69, 0.58, 0.38, 1.0), 55.0, 140.0, 0.74, 0.95, 0.92)
    pebble_mat = make_noise_mat("SandPebble", (0.34, 0.29, 0.23, 1.0), (0.52, 0.46, 0.38, 1.0), (0.70, 0.65, 0.55, 1.0), 30.0, 80.0, 0.62, 0.88, 0.5)
    base = make_ground_tile("Sand", lambda u, v: 0.022 * math.sin(3.0 * u + 0.45 * math.sin(v)) + 0.006 * math.cos(6.0 * u + v), sand_mat)
    wrap_tile_instances(base, sand_mat)
    add_lumps_or_pebbles(rng, 150, 0.006, 0.020, 0.004, 0.40, pebble_mat)
    render_pbr_passes("Sand")
def build_plastered_clay():
    clear_scene()
    setup_camera_and_lighting()
    rng = random.Random(404)
    plaster_mat = make_noise_mat("PlasterMat", (0.36, 0.20, 0.10, 1.0), (0.49, 0.29, 0.15, 1.0), (0.58, 0.37, 0.21, 1.0), 10.0, 42.0, 0.42, 0.72, 0.65, 0.14)
    straw_mat = make_noise_mat("StrawMat", (0.46, 0.38, 0.17, 1.0), (0.60, 0.50, 0.24, 1.0), (0.72, 0.61, 0.31, 1.0), 25.0, 70.0, 0.75, 0.92, 0.3)
    base = make_ground_tile("Plastered", lambda u, v: 0.012 * math.sin(2.0 * u) + 0.009 * math.cos(2.0 * v + u), plaster_mat)
    wrap_tile_instances(base, plaster_mat)
    add_twigs_or_fibers(rng, 160, 0.025, 0.075, 0.0015, 0.0035, straw_mat)
    render_pbr_passes("PlasteredClay")
def build_fired_clay():
    clear_scene()
    setup_camera_and_lighting()
    rng = random.Random(505)
    fired_mat = make_noise_mat("FiredMat", (0.20, 0.075, 0.042, 1.0), (0.46, 0.19, 0.095, 1.0), (0.60, 0.27, 0.14, 1.0), 16.0, 68.0, 0.62, 0.90, 0.85, 0.35)
    grit_mat = make_noise_mat("FiredGrit", (0.14, 0.06, 0.035, 1.0), (0.30, 0.12, 0.06, 1.0), (0.42, 0.18, 0.09, 1.0), 28.0, 80.0, 0.68, 0.92, 0.6)
    base = make_ground_tile("Fired", lambda u, v: 0.010 * math.sin(3.0 * u + v) + 0.007 * math.sin(5.0 * v), fired_mat)
    wrap_tile_instances(base, fired_mat)
    add_lumps_or_pebbles(rng, 90, 0.008, 0.024, -0.003, 0.48, grit_mat)
    render_pbr_passes("FiredClay")
def build_bedrock():
    clear_scene()
    setup_camera_and_lighting()
    rng = random.Random(606)
    rock_mat = make_noise_mat("BedrockMat", (0.13, 0.135, 0.13, 1.0), (0.24, 0.25, 0.24, 1.0), (0.36, 0.37, 0.35, 1.0), 12.0, 48.0, 0.55, 0.92, 0.95, 0.42)
    moss_mat = make_noise_mat("RockMoss", (0.07, 0.14, 0.05, 1.0), (0.14, 0.23, 0.08, 1.0), (0.21, 0.30, 0.11, 1.0), 24.0, 65.0, 0.78, 0.95, 0.6)
    base = make_ground_tile("Bedrock", lambda u, v: 0.028 * math.sin(2.0 * u - v) + 0.018 * abs(math.sin(3.0 * u + 2.0 * v)), rock_mat)
    wrap_tile_instances(base, rock_mat)
    add_lumps_or_pebbles(rng, 110, 0.022, 0.075, -0.012, 0.50, rock_mat)
    add_grass_tufts(rng, 36, moss_mat, moss_mat)
    render_pbr_passes("Bedrock")
def main():
    os.makedirs(TEX_DIR, exist_ok=True)
    build_topsoil()
    build_raw_clay()
    build_sand()
    build_plastered_clay()
    build_fired_clay()
    build_bedrock()
    print("REALISTIC_2K_COMPLETE")
if __name__ == "__main__":
    main()
