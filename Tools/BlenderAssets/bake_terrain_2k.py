import bpy
import math
import os
TEX_DIR = r"C:\IndusBuilderSimulator\Assets\Art\Textures\Terrain"
def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def make_trig(nt, op, inp_sock):
    m = nt.nodes.new("ShaderNodeMath")
    m.operation = op
    mul = nt.nodes.new("ShaderNodeMath")
    mul.operation = 'MULTIPLY'
    mul.inputs[1].default_value = 2.0 * math.pi
    nt.links.new(inp_sock, mul.inputs[0])
    nt.links.new(mul.outputs["Value"], m.inputs[0])
    return m.outputs["Value"]
def bake_2k_set(name, col_dark, col_mid, col_light, rough_min, rough_max, macro_scale, micro_scale, vor_scale, vor_mix, micro_mix, bump_str):
    clear_scene()
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 2
    bpy.ops.mesh.primitive_plane_add(size=2.0, location=(0, 0, 0))
    plane = bpy.context.active_object
    mat = bpy.data.materials.new(name=name + "_2KMat")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep_uv = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["UV"], sep_uv.inputs["Vector"])
    cu = make_trig(nt, 'COSINE', sep_uv.outputs["X"])
    su = make_trig(nt, 'SINE', sep_uv.outputs["X"])
    cv = make_trig(nt, 'COSINE', sep_uv.outputs["Y"])
    sv = make_trig(nt, 'SINE', sep_uv.outputs["Y"])
    comb_vec = nt.nodes.new("ShaderNodeCombineXYZ")
    nt.links.new(cu, comb_vec.inputs["X"])
    nt.links.new(su, comb_vec.inputs["Y"])
    nt.links.new(cv, comb_vec.inputs["Z"])
    macro_n = nt.nodes.new("ShaderNodeTexNoise")
    macro_n.noise_dimensions = '4D'
    macro_n.inputs["Scale"].default_value = macro_scale
    macro_n.inputs["Detail"].default_value = 6.0
    macro_n.inputs["Roughness"].default_value = 0.65
    micro_n = nt.nodes.new("ShaderNodeTexNoise")
    micro_n.noise_dimensions = '4D'
    micro_n.inputs["Scale"].default_value = micro_scale
    micro_n.inputs["Detail"].default_value = 7.0
    micro_n.inputs["Roughness"].default_value = 0.72
    vor = nt.nodes.new("ShaderNodeTexVoronoi")
    vor.voronoi_dimensions = '4D'
    vor.feature = 'DISTANCE_TO_EDGE'
    vor.inputs["Scale"].default_value = vor_scale
    nt.links.new(comb_vec.outputs["Vector"], macro_n.inputs["Vector"])
    nt.links.new(sv, macro_n.inputs["W"])
    nt.links.new(comb_vec.outputs["Vector"], micro_n.inputs["Vector"])
    nt.links.new(sv, micro_n.inputs["W"])
    nt.links.new(comb_vec.outputs["Vector"], vor.inputs["Vector"])
    nt.links.new(sv, vor.inputs["W"])
    mix_mm = nt.nodes.new("ShaderNodeMix")
    mix_mm.data_type = 'FLOAT'
    mix_mm.inputs[0].default_value = micro_mix
    nt.links.new(macro_n.outputs["Fac"], mix_mm.inputs[2])
    nt.links.new(micro_n.outputs["Fac"], mix_mm.inputs[3])
    mix_vor = nt.nodes.new("ShaderNodeMix")
    mix_vor.data_type = 'FLOAT'
    mix_vor.inputs[0].default_value = vor_mix
    nt.links.new(mix_mm.outputs[0], mix_vor.inputs[2])
    nt.links.new(vor.outputs["Distance"], mix_vor.inputs[3])
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.18
    ramp.color_ramp.elements[0].color = col_dark
    e_mid = ramp.color_ramp.elements.new(0.52)
    e_mid.color = col_mid
    ramp.color_ramp.elements[2].position = 0.84
    ramp.color_ramp.elements[2].color = col_light
    rmap = nt.nodes.new("ShaderNodeMapRange")
    rmap.inputs["From Min"].default_value = 0.0
    rmap.inputs["From Max"].default_value = 1.0
    rmap.inputs["To Min"].default_value = rough_min
    rmap.inputs["To Max"].default_value = rough_max
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = bump_str
    bump.inputs["Distance"].default_value = 0.025
    nt.links.new(mix_vor.outputs[0], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(mix_vor.outputs[0], rmap.inputs["Value"])
    nt.links.new(rmap.outputs["Result"], bsdf.inputs["Roughness"])
    nt.links.new(mix_vor.outputs[0], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    plane.data.materials.append(mat)
    img_node = nt.nodes.new("ShaderNodeTexImage")
    nt.nodes.active = img_node
    res = 2048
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
        out_file = os.path.join(TEX_DIR, f"{name}_{pass_name}.png")
        img.filepath_raw = out_file
        img.file_format = 'PNG'
        img.save()
def setup_dummy_preview():
    clear_scene()
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 8
    scene.render.resolution_x = 320
    scene.render.resolution_y = 240
    bpy.ops.mesh.primitive_plane_add(size=2.0, location=(0, 0, 0))
    cam_data = bpy.data.cameras.new("Cam")
    cam_obj = bpy.data.objects.new("Cam", cam_data)
    scene.collection.objects.link(cam_obj)
    cam_obj.location = (0.0, 0.0, 2.5)
    scene.camera = cam_obj
def main():
    os.makedirs(TEX_DIR, exist_ok=True)
    bake_2k_set("Topsoil", (0.10, 0.14, 0.05, 1.0), (0.19, 0.28, 0.09, 1.0), (0.28, 0.38, 0.14, 1.0), 0.72, 0.94, 4.5, 18.0, 6.0, 0.12, 0.48, 0.65)
    bake_2k_set("RawClay", (0.28, 0.10, 0.06, 1.0), (0.48, 0.19, 0.10, 1.0), (0.62, 0.28, 0.16, 1.0), 0.28, 0.56, 3.8, 14.0, 4.8, 0.22, 0.42, 0.52)
    bake_2k_set("PlasteredClay", (0.42, 0.21, 0.12, 1.0), (0.55, 0.30, 0.18, 1.0), (0.66, 0.39, 0.24, 1.0), 0.24, 0.44, 2.5, 9.0, 3.0, 0.08, 0.30, 0.22)
    bake_2k_set("FiredClay", (0.44, 0.18, 0.09, 1.0), (0.60, 0.27, 0.14, 1.0), (0.72, 0.38, 0.21, 1.0), 0.56, 0.78, 5.2, 20.0, 8.5, 0.32, 0.45, 0.40)
    bake_2k_set("Bedrock", (0.12, 0.13, 0.13, 1.0), (0.24, 0.26, 0.25, 1.0), (0.37, 0.39, 0.37, 1.0), 0.65, 0.90, 4.0, 16.0, 7.5, 0.42, 0.40, 0.85)
    setup_dummy_preview()
    print("TERRAIN_2K_BAKE_OK")
if __name__ == "__main__":
    main()
