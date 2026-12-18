import bpy
import bmesh
import math
import os
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
STOCK = os.path.join(ROOT, "tools", "stock_meshes")
MODEL_OUT = os.path.join(ROOT, "Assets", "StationeersDeepCooling", "Models")
RENDER_OUT = os.path.join(ROOT, "tools", "renders")
BLEND_OUT = os.path.join(ROOT, "tools", "DeepCoolerModels.blend")
os.makedirs(MODEL_OUT, exist_ok=True)
os.makedirs(RENDER_OUT, exist_ok=True)

# Blender X = Unity X, Blender Y = Unity Z, Blender Z = Unity Y.
# Negative Y is the front face, matching the existing prefab builder.


def reset_scene():
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=True)


def collection(name):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def move_to_collection(obj, col):
    for old in list(obj.users_collection):
        old.objects.unlink(obj)
    col.objects.link(obj)


def activate(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def mat_principled(name, color, metallic=0.0, roughness=0.5, emission=None, emission_strength=0.0):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
    bsdf = m.node_tree.nodes.get('Principled BSDF')
    if bsdf:
        if bsdf.inputs.get('Base Color'):
            bsdf.inputs['Base Color'].default_value = (*color, 1.0)
        if bsdf.inputs.get('Metallic'):
            bsdf.inputs['Metallic'].default_value = metallic
        if bsdf.inputs.get('Roughness'):
            bsdf.inputs['Roughness'].default_value = roughness
        if emission is not None:
            emission_input = bsdf.inputs.get('Emission Color') or bsdf.inputs.get('Emission')
            if emission_input:
                emission_input.default_value = (*emission, 1.0)
            if bsdf.inputs.get('Emission Strength'):
                bsdf.inputs['Emission Strength'].default_value = emission_strength
    return m


def mat_texture(name, filename, metallic=0.0, roughness=0.45):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
    nodes = m.node_tree.nodes
    bsdf = nodes.get('Principled BSDF')
    if bsdf:
        if bsdf.inputs.get('Metallic'):
            bsdf.inputs['Metallic'].default_value = metallic
        if bsdf.inputs.get('Roughness'):
            bsdf.inputs['Roughness'].default_value = roughness
        tex = nodes.get(name + '_Texture')
        if tex is None:
            tex = nodes.new('ShaderNodeTexImage')
            tex.name = name + '_Texture'
        tex.image = bpy.data.images.load(os.path.join(ROOT, 'Assets', 'StationeersDeepCooling', 'Textures', filename), check_existing=True)
        tex.interpolation = 'Closest'
        if not bsdf.inputs['Base Color'].is_linked:
            m.node_tree.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
    return m


def assign_mat(obj, mat):
    if obj.type in {'MESH', 'CURVE', 'FONT'}:
        obj.data.materials.clear()
        obj.data.materials.append(mat)


def finish_mesh(obj, bevel=0.0, segments=2, smooth=False):
    if smooth and obj.type == 'MESH':
        for poly in obj.data.polygons:
            poly.use_smooth = True
    if bevel > 0.0 and obj.type == 'MESH':
        activate(obj)
        mod = obj.modifiers.new('Edge softening', 'BEVEL')
        mod.width = bevel
        mod.segments = segments
        mod.limit_method = 'ANGLE'
        try:
            bpy.ops.object.modifier_apply(modifier=mod.name)
        except Exception:
            pass
    return obj


def box(name, loc, size, mat, col, bevel=0.015, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    obj.scale = (size[0] * 0.5, size[1] * 0.5, size[2] * 0.5)
    activate(obj)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign_mat(obj, mat)
    finish_mesh(obj, bevel)
    move_to_collection(obj, col)
    return obj


def cylinder(name, loc, radius, depth, mat, col, rot=(0, 0, 0), vertices=32, bevel=0.008, smooth=True):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    assign_mat(obj, mat)
    finish_mesh(obj, bevel, 2, smooth)
    move_to_collection(obj, col)
    return obj


def sphere(name, loc, scale, mat, col, segments=32, rings=16):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, location=loc)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    activate(obj)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign_mat(obj, mat)
    finish_mesh(obj, 0.0, smooth=True)
    move_to_collection(obj, col)
    return obj


def torus(name, loc, major, minor, mat, col, rot=(0, 0, 0), major_segments=40, minor_segments=8):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor,
                                    major_segments=major_segments, minor_segments=minor_segments,
                                    location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    assign_mat(obj, mat)
    finish_mesh(obj, 0.0, smooth=True)
    move_to_collection(obj, col)
    return obj


def cyl_between(name, a, b, radius, mat, col, vertices=20, bevel=0.004):
    a, b = Vector(a), Vector(b)
    delta = b - a
    mid = (a + b) * 0.5
    obj = cylinder(name, mid, radius, delta.length, mat, col, vertices=vertices, bevel=bevel)
    obj.rotation_mode = 'QUATERNION'
    obj.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(delta.normalized())
    return obj


def pipe(name, points, radius, mat, col, resolution=3):
    curve_data = bpy.data.curves.new(name + 'Curve', 'CURVE')
    curve_data.dimensions = '3D'
    curve_data.resolution_u = 12
    curve_data.bevel_depth = radius
    curve_data.bevel_resolution = resolution
    curve_data.use_fill_caps = True
    spline = curve_data.splines.new('BEZIER')
    spline.bezier_points.add(len(points) - 1)
    for bp, co in zip(spline.bezier_points, points):
        bp.co = co
        bp.handle_left_type = 'AUTO'
        bp.handle_right_type = 'AUTO'
    obj = bpy.data.objects.new(name, curve_data)
    col.objects.link(obj)
    assign_mat(obj, mat)
    activate(obj)
    bpy.ops.object.convert(target='MESH')
    obj = bpy.context.object
    obj.name = name
    return obj


def pipe_end_flange(name, point, tangent, radius, depth, mat, col):
    direction = Vector(tangent).normalized()
    center = Vector(point)
    a = center - direction * (depth * 0.5)
    b = center + direction * (depth * 0.5)
    return cyl_between(name, a, b, radius, mat, col, vertices=28, bevel=0.003)


def text_obj(name, body, loc, size, mat, col, rot=(math.radians(90), 0, 0), extrude=0.001, align='CENTER'):
    curve = bpy.data.curves.new(name + 'Font', 'FONT')
    curve.body = body
    curve.align_x = align
    curve.align_y = 'CENTER'
    curve.size = size
    curve.extrude = extrude
    curve.bevel_depth = 0.0004
    obj = bpy.data.objects.new(name, curve)
    obj.location = loc
    obj.rotation_euler = rot
    col.objects.link(obj)
    assign_mat(obj, mat)
    activate(obj)
    bpy.ops.object.convert(target='MESH')
    obj = bpy.context.object
    obj.name = name
    return obj


def remove_power_lightning(obj):
    mesh = obj.data
    bm = bmesh.new()
    bm.from_mesh(mesh)
    lightning_faces = []
    for face in bm.faces:
        coords = [vert.co for vert in face.verts]
        if (max(abs(co.x) for co in coords) <= 0.021
                and min(co.z for co in coords) >= 0.025
                and min(co.y for co in coords) >= 0.249):
            lightning_faces.append(face)
    if lightning_faces:
        bmesh.ops.delete(bm, geom=lightning_faces, context='FACES')
        bm.to_mesh(mesh)
    bm.free()
    print('POWER_LIGHTNING_FACES_REMOVED=' + str(len(lightning_faces)))


def import_stock(name):
    path = os.path.join(STOCK, name + '.obj')
    before = set(bpy.data.objects)
    bpy.ops.wm.obj_import(filepath=path, forward_axis='Z', up_axis='Y')
    objs = [o for o in bpy.data.objects if o not in before]
    if not objs:
        raise RuntimeError('failed to import ' + path)
    obj = objs[0]
    obj.name = 'Stock_' + name
    activate(obj)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if name == 'PowerConnectorCurved':
        remove_power_lightning(obj)
    move_to_collection(obj, collection('StockTemplates'))
    obj.hide_set(True)
    obj.hide_render = True
    return obj


def stock_copy(template, name, loc, rot, scale, mat, col):
    obj = template.copy()
    obj.data = template.data.copy()
    obj.name = name
    obj.location = loc
    obj.rotation_euler = rot
    obj.scale = (scale, scale, scale) if isinstance(scale, (int, float)) else scale
    obj.hide_set(False)
    obj.hide_render = False
    col.objects.link(obj)
    assign_mat(obj, mat)
    return obj


def assign_pipe_connector_materials(obj, pipe_mat, end_mat, end_start_y):
    obj.data.materials.clear()
    obj.data.materials.append(pipe_mat)
    obj.data.materials.append(end_mat)
    for poly in obj.data.polygons:
        center_y = sum(obj.data.vertices[index].co.y for index in poly.vertices) / len(poly.vertices)
        poly.material_index = 1 if center_y >= end_start_y else 0


def add_bolts(prefix, xs, zs, y, mat, col, radius=0.012):
    for i, x in enumerate(xs):
        for j, z in enumerate(zs):
            cylinder(f'{prefix}_Bolt{i}_{j}', (x, y, z), radius, 0.012, mat, col,
                     rot=(math.radians(90), 0, 0), vertices=16, bevel=0.002)


def add_fan_grille(prefix, center, radius, mat, col, bar_count=6):
    x, y, z = center
    torus(prefix + '_OuterRing', center, radius, 0.012, mat, col, rot=(math.radians(90), 0, 0))
    torus(prefix + '_InnerRing', (x, y - 0.002, z), radius * 0.58, 0.008, mat, col,
          rot=(math.radians(90), 0, 0), major_segments=32, minor_segments=8)
    for i in range(bar_count):
        ang = i * math.pi / bar_count
        length = radius * 1.72
        box(prefix + f'_GrilleBar{i}', (x, y - 0.004, z), (length, 0.012, 0.009), mat, col,
            bevel=0.003, rot=(0, ang, 0))
    cylinder(prefix + '_HubGuard', (x, y - 0.009, z), radius * 0.12, 0.018, mat, col,
             rot=(math.radians(90), 0, 0), vertices=24, bevel=0.003)


def add_power_data_pictogram(prefix, center, mats, stock, col):
    x, y, z = center
    box(prefix + '_PowerDataIconPlate', center, (0.140, 0.095, 0.010), mats['rubber'], col, bevel=0.004)
    icon = stock_copy(stock['HelperPowerDataNoPlus'], prefix + '_StockPowerDataPictogram',
                      (x, y, z + 0.009), (0, 0, 0), (0.42, 0.42, 0.10), mats['icon_yellow'], col)
    icon.data.materials.clear()
    icon.data.materials.append(mats['icon_yellow'])
    icon.data.materials.append(mats['icon_green'])
    for poly in icon.data.polygons:
        center_x = sum(icon.data.vertices[index].co.x for index in poly.vertices) / len(poly.vertices)
        poly.material_index = 0 if center_x < -0.015 else 1


def add_control_panel(prefix, center, width, height, mats, stock, col, industrial=False):
    x, y, z = center
    panel = box(prefix + '_ControlPanel', center, (width, 0.065, height), mats['panel'], col, bevel=0.018)
    front_y = y - 0.033
    box(prefix + '_DisplayBezel', (x, front_y - 0.006, z + height * 0.22),
        (width * 0.72, 0.018, height * 0.34), mats['rubber'], col, bevel=0.012)

    screen_loc = (x, front_y - 0.021, z + height * 0.22)
    stock_copy(stock['InfoScreen'], prefix + '_StockInfoScreen', screen_loc,
               (0, 0, math.pi), 1.0, mats['metal'], col)
    stock_copy(stock['ScreenNoShadow'], prefix + '_StockGreenScreen',
               (x, front_y - 0.034, z + height * 0.22), (0, 0, math.pi), 1.0, mats['screen'], col)

    switch_x = x - width * 0.31
    switch_z = z - height * 0.19
    stock_copy(stock['SwitchBaseNoShadow'], prefix + '_StockSwitchBase',
               (switch_x, front_y - 0.012, switch_z), (math.radians(90), 0, 0), 1.0,
               mats['yellow'], col)
    stock_copy(stock['SwitchOnOff'], prefix + '_StockSwitchLever',
               (switch_x, front_y - 0.025, switch_z), (math.radians(76.5), 0, 0), 1.0,
               mats['red'], col)

    button_x = x + width * 0.26
    up_z = z - height * 0.11
    down_z = z - height * 0.29
    stock_copy(stock['AutolatheActivateSquare'], prefix + '_StockTargetUpButton',
               (button_x, front_y - 0.021, up_z), (0, 0, math.pi), 0.68, mats['button_green'], col)
    stock_copy(stock['AutolatheActivateSquare'], prefix + '_StockTargetDownButton',
               (button_x, front_y - 0.021, down_z), (0, 0, math.pi), 0.68, mats['button_green'], col)
    symbol_y = front_y - 0.039
    box(prefix + '_PlusSymbolH', (button_x, symbol_y, up_z), (0.032, 0.004, 0.008), mats['white'], col, bevel=0.001)
    box(prefix + '_PlusSymbolV', (button_x, symbol_y, up_z), (0.008, 0.004, 0.032), mats['white'], col, bevel=0.001)
    box(prefix + '_MinusSymbol', (button_x, symbol_y, down_z), (0.032, 0.004, 0.008), mats['white'], col, bevel=0.001)
    text_obj(prefix + '_PanelLabel', 'TARGET TEMP', (x, front_y - 0.038, z + height * 0.42),
             0.026, mats['label'], col)

    add_bolts(prefix + '_Panel', [x - width * 0.43, x + width * 0.43],
              [z - height * 0.39, z + height * 0.39], front_y - 0.009, mats['metal'], col, radius=0.009)
    return panel


def parent_to_root(objects, root):
    for obj in objects:
        if obj != root and obj.parent is None:
            obj.parent = root


def make_materials():
    return {
        'body': mat_principled('DC_PaintedWarmWhite', (0.58, 0.62, 0.63), metallic=0.05, roughness=0.38),
        'body_light': mat_principled('DC_PaintedLightPanels', (0.72, 0.75, 0.74), metallic=0.02, roughness=0.42),
        'frame': mat_principled('DC_DarkFrame', (0.075, 0.09, 0.105), metallic=0.65, roughness=0.32),
        'panel': mat_principled('DC_ControlPanel', (0.12, 0.15, 0.17), metallic=0.35, roughness=0.38),
        'metal': mat_principled('DC_GalvanizedMetal', (0.36, 0.39, 0.40), metallic=0.78, roughness=0.25),
        'metal_dark': mat_principled('DC_DarkMetal', (0.11, 0.12, 0.13), metallic=0.82, roughness=0.27),
        'copper': mat_principled('DC_CopperPipe', (0.48, 0.16, 0.055), metallic=0.82, roughness=0.24),
        'brass': mat_principled('DC_BrassValves', (0.45, 0.28, 0.065), metallic=0.85, roughness=0.24),
        'rubber': mat_principled('DC_Rubber', (0.018, 0.022, 0.024), metallic=0.0, roughness=0.72),
        'screen': mat_principled('DC_DisplayGlassGreen', (0.005, 0.09, 0.035), metallic=0.05, roughness=0.22,
                                  emission=(0.0, 0.7, 0.16), emission_strength=1.8),
        'screen_text': mat_principled('DC_DisplayTextGreen', (0.0, 0.5, 0.10), metallic=0.0, roughness=0.4,
                                       emission=(0.0, 1.0, 0.18), emission_strength=3.5),
        'yellow': mat_principled('DC_SwitchYellow', (0.86, 0.55, 0.025), metallic=0.08, roughness=0.36),
        'red': mat_principled('DC_SwitchRed', (0.62, 0.025, 0.018), metallic=0.08, roughness=0.35),
        'white': mat_principled('DC_ButtonWhite', (0.68, 0.70, 0.68), metallic=0.05, roughness=0.36),
        'label': mat_principled('DC_LabelBlack', (0.012, 0.015, 0.016), metallic=0.0, roughness=0.5),
        'cold': mat_principled('DC_ColdBlueAccent', (0.02, 0.32, 0.75), metallic=0.25, roughness=0.33),
        'hot': mat_principled('DC_HotOrangeAccent', (0.8, 0.16, 0.025), metallic=0.2, roughness=0.36),
        'button_green': mat_principled('DC_ButtonAutolatheGreen', (0.025, 0.34, 0.045), metallic=0.05, roughness=0.38),
        'connector_gray': mat_texture('DC_StockConnectorGray', 'DC_ColorGray.png', metallic=0.35, roughness=0.36),
        'gas_pipe': mat_principled('DC_GasPipeYellow', (1.0, 0.8941177, 0.0), metallic=0.05, roughness=0.42),
        'liquid_pipe_stock': mat_texture('DC_StockLiquidPipeBlue', 'DC_ColorBlue.png', metallic=0.05, roughness=0.42),
        'icon_yellow': mat_principled('DC_PowerIconYellow', (0.95, 0.68, 0.02), metallic=0.0, roughness=0.38,
                                      emission=(0.55, 0.34, 0.0), emission_strength=0.5),
        'icon_green': mat_principled('DC_DataIconGreen', (0.02, 0.55, 0.08), metallic=0.0, roughness=0.38,
                                     emission=(0.0, 0.35, 0.04), emission_strength=0.6),
        'caution': mat_principled('DC_CautionYellow', (0.95, 0.65, 0.02), metallic=0.05, roughness=0.42),
        'fan': mat_principled('DC_FanStockWhite', (0.60, 0.63, 0.62), metallic=0.12, roughness=0.4),
    }


def build_pulse(mats, stock):
    col = collection('DeepCoolerPulseTube')
    root = bpy.data.objects.new('DeepCoolerPulseTube', None)
    col.objects.link(root)
    objs = []
    def add(obj):
        objs.append(obj)
        return obj

    add(box('PT_BaseSkid', (0, 0, 0.055), (0.92, 0.92, 0.11), mats['frame'], col, bevel=0.025))
    add(box('PT_BaseInset', (0, 0, 0.112), (0.82, 0.82, 0.035), mats['metal_dark'], col, bevel=0.012))
    for ix, x in enumerate((-0.36, 0.36)):
        for iy, y in enumerate((-0.36, 0.36)):
            add(cylinder(f'PT_RubberFoot{ix}{iy}', (x, y, 0.012), 0.065, 0.035, mats['rubber'], col,
                         vertices=24, bevel=0.006))
            add(cylinder(f'PT_FootBolt{ix}{iy}', (x, y, 0.125), 0.018, 0.025, mats['metal'], col,
                         vertices=16, bevel=0.003))

    add(box('PT_CompressorCabinet', (-0.17, 0.035, 0.46), (0.52, 0.61, 0.70), mats['body'], col, bevel=0.04))
    add(box('PT_CompressorFrontInset', (-0.17, -0.282, 0.46), (0.43, 0.025, 0.55), mats['panel'], col, bevel=0.018))
    add(box('PT_CompressorTopRail', (-0.17, 0.035, 0.825), (0.54, 0.63, 0.055), mats['frame'], col, bevel=0.012))
    for i in range(7):
        z = 0.28 + i * 0.045
        add(box(f'PT_CompressorVent{i}', (-0.435, -0.02, z), (0.012, 0.33, 0.018), mats['rubber'], col, bevel=0.003))

    add(cylinder('PT_ColdHeadLowerFlange', (0.235, -0.06, 0.20), 0.235, 0.075, mats['metal_dark'], col,
                 vertices=40, bevel=0.01))
    add(cylinder('PT_ColdHeadBody', (0.235, -0.06, 0.59), 0.185, 0.77, mats['metal'], col,
                 vertices=48, bevel=0.018))
    add(cylinder('PT_ColdHeadBandLow', (0.235, -0.06, 0.34), 0.195, 0.055, mats['copper'], col,
                 vertices=48, bevel=0.006))
    add(cylinder('PT_ColdHeadBandHigh', (0.235, -0.06, 0.83), 0.195, 0.055, mats['copper'], col,
                 vertices=48, bevel=0.006))
    add(cylinder('PT_PulseTube', (0.235, -0.06, 1.055), 0.095, 0.43, mats['metal'], col,
                 vertices=40, bevel=0.012))
    add(cylinder('PT_PulseTubeCopperNeck', (0.235, -0.06, 0.91), 0.125, 0.16, mats['copper'], col,
                 vertices=40, bevel=0.008))
    add(sphere('PT_PulseTubeCap', (0.235, -0.06, 1.255), (0.095, 0.095, 0.055), mats['metal'], col))
    for i in range(8):
        ang = i * math.tau / 8
        add(cylinder(f'PT_ColdFlangeBolt{i}', (0.235 + math.cos(ang) * 0.19, -0.06 + math.sin(ang) * 0.19, 0.245),
                     0.012, 0.018, mats['metal'], col, vertices=12, bevel=0.002))

    add(cylinder('PT_HeliumBottle', (0.22, 0.29, 0.49), 0.12, 0.63, mats['body_light'], col,
                 vertices=36, bevel=0.015))
    add(sphere('PT_HeliumBottleTop', (0.22, 0.29, 0.805), (0.12, 0.12, 0.09), mats['body_light'], col))
    add(sphere('PT_HeliumBottleBottom', (0.22, 0.29, 0.175), (0.12, 0.12, 0.06), mats['body_light'], col))
    add(box('PT_BottleClampLower', (0.22, 0.29, 0.32), (0.31, 0.055, 0.055), mats['frame'], col, bevel=0.008))
    add(box('PT_BottleClampUpper', (0.22, 0.29, 0.64), (0.31, 0.055, 0.055), mats['frame'], col, bevel=0.008))
    add(cylinder('PT_RegulatorValve', (0.22, 0.29, 0.91), 0.035, 0.09, mats['brass'], col,
                 vertices=20, bevel=0.004))
    add(cylinder('PT_RegulatorHandwheel', (0.22, 0.29, 0.964), 0.065, 0.018, mats['red'], col,
                 vertices=24, bevel=0.003))

    add(pipe('PT_CopperLineA', [(0.02, 0.19, 0.69), (0.10, 0.15, 0.79), (0.20, 0.05, 0.84), (0.235, -0.06, 0.84)],
             0.022, mats['copper'], col))
    add(pipe('PT_CopperLineB', [(-0.03, 0.25, 0.55), (0.08, 0.22, 0.62), (0.18, 0.08, 0.66), (0.235, -0.06, 0.66)],
             0.018, mats['copper'], col))
    add(pipe('PT_HeliumChargeHose', [(0.22, 0.29, 0.91), (0.12, 0.22, 0.93), (0.04, 0.07, 0.83), (0.11, -0.02, 0.74)],
             0.014, mats['rubber'], col))

    add(box('PT_HeatSinkBase', (-0.02, -0.09, 0.74), (0.21, 0.12, 0.36), mats['metal_dark'], col, bevel=0.012))
    for i in range(9):
        add(box(f'PT_HeatSinkFin{i}', (-0.02, -0.105 - i * 0.011, 0.74), (0.22, 0.006, 0.32), mats['metal'], col, bevel=0.002))

    add(stock_copy(stock['Big_Fan'], 'PT_StockCoolingFan', (-0.17, -0.307, 0.37),
                   (0, 0, math.pi), 0.68, mats['fan'], col))
    add_fan_grille('PT_FanGuard', (-0.17, -0.326, 0.37), 0.18, mats['metal_dark'], col, bar_count=6)

    panel = add_control_panel('PT', (-0.15, -0.302, 0.78), 0.49, 0.43, mats, stock, col, industrial=False)
    objs.append(panel)

    cradle_x, cradle_y = 0.25, -0.61
    add(box('PT_CanisterCradleBase', (cradle_x, cradle_y, 0.10), (0.42, 0.42, 0.08), mats['frame'], col, bevel=0.015))
    add(box('PT_CanisterCradleBack', (cradle_x, cradle_y + 0.18, 0.33), (0.42, 0.055, 0.48), mats['frame'], col, bevel=0.012))
    for side_name, side_x in [('Left', cradle_x - 0.18), ('Right', cradle_x + 0.18)]:
        for end_name, end_y in [('Front', cradle_y - 0.15), ('Rear', cradle_y + 0.15)]:
            add(cyl_between(f'PT_CanisterCradle{side_name}{end_name}Post',
                            (side_x, end_y, 0.13), (side_x, end_y, 0.39), 0.018, mats['frame'], col))
        add(cyl_between(f'PT_CanisterCradle{side_name}TopRail',
                        (side_x, cradle_y - 0.15, 0.39), (side_x, cradle_y + 0.15, 0.39), 0.018, mats['frame'], col))
        add(cyl_between(f'PT_CanisterCradle{side_name}LowRail',
                        (side_x, cradle_y - 0.15, 0.17), (side_x, cradle_y + 0.15, 0.17), 0.014, mats['frame'], col))
    add(cyl_between('PT_CradleBraceL', (0.07, -0.43, 0.12), (cradle_x - 0.18, cradle_y + 0.12, 0.34), 0.018, mats['frame'], col))
    add(cyl_between('PT_CradleBraceR', (0.43, -0.43, 0.12), (cradle_x + 0.18, cradle_y + 0.12, 0.34), 0.018, mats['frame'], col))

    for prefix, template, x, y, rot, connector_mat in [
        ('ColdGas', 'PipeConnectorGasCurved', 0.50, -0.50, -90, mats['gas_pipe']),
        ('ColdLiquid', 'PipeConnectorLiquidCurved', 0.50, 0.50, -90, mats['liquid_pipe_stock']),
        ('HotGas', 'PipeConnectorGasCurved', -0.50, -0.50, 90, mats['gas_pipe']),
        ('HotLiquid', 'PipeConnectorLiquidCurved', -0.50, 0.50, 90, mats['liquid_pipe_stock'])]:
        rotation = (0, 0, math.radians(rot))
        connector = stock_copy(stock[template], 'PT_' + prefix + 'StockConnector',
                               (x, y, 0.0), rotation, 1.0, connector_mat, col)
        assign_pipe_connector_materials(connector, connector_mat, mats['connector_gray'],
                                        0.224 if 'Gas' in prefix else 0.205)
        add(connector)
    for bx in (-0.43, 0.43):
        for by in (-0.50, 0.50):
            add(box(f'PT_ConnectorBoss{bx}{by}', (bx, by, 0.015), (0.17, 0.20, 0.23), mats['frame'], col, bevel=0.018))

    add(stock_copy(stock['PowerConnectorCurved'], 'PT_PowerDataStockConnector',
                   (0.0, -0.50, 0.0), (0, 0, math.pi), 1.0, mats['connector_gray'], col))
    add(box('PT_PowerDataStockConnectorSupportBar', (0.0, -0.54, 0.0366), (0.12, 0.20, 0.1764), mats['frame'], col, bevel=0.008))
    add_power_data_pictogram('PT', (0.0, -0.665, 0.128), mats, stock, col)

    add(box('PT_FrontCautionStrip', (0.22, -0.474, 0.16), (0.26, 0.014, 0.045), mats['caution'], col, bevel=0.003))
    for i in range(4):
        add(box(f'PT_CautionSlash{i}', (0.13 + i * 0.055, -0.483, 0.16), (0.018, 0.006, 0.05), mats['label'], col,
                bevel=0.001, rot=(0, math.radians(22), 0)))

    parent_to_root(list(col.objects), root)
    return col, root


def build_coldbox(mats, stock):
    col = collection('DeepCoolerHydrogenColdBox')
    root = bpy.data.objects.new('DeepCoolerHydrogenColdBox', None)
    col.objects.link(root)
    objs = []
    def add(obj):
        objs.append(obj)
        return obj

    add(box('CB_BaseSkid', (0, 0, 0.075), (1.90, 1.90, 0.15), mats['frame'], col, bevel=0.035))
    add(box('CB_ForkRailL', (-0.58, 0, 0.02), (0.18, 1.82, 0.10), mats['metal_dark'], col, bevel=0.015))
    add(box('CB_ForkRailR', (0.58, 0, 0.02), (0.18, 1.82, 0.10), mats['metal_dark'], col, bevel=0.015))
    for ix, x in enumerate((-0.78, 0.78)):
        for iy, y in enumerate((-0.78, 0.78)):
            add(cylinder(f'CB_LevelingFoot{ix}{iy}', (x, y, 0.0), 0.085, 0.055, mats['rubber'], col,
                         vertices=24, bevel=0.007))
            add(cylinder(f'CB_LevelingBolt{ix}{iy}', (x, y, 0.14), 0.028, 0.10, mats['metal'], col,
                         vertices=16, bevel=0.004))

    add(box('CB_VacuumColdBox', (0.0, 0.30, 0.91), (0.96, 0.82, 1.52), mats['body_light'], col, bevel=0.055))
    add(box('CB_ColdBoxFrontInset', (0.0, -0.123, 0.92), (0.82, 0.035, 1.28), mats['body'], col, bevel=0.025))
    add(box('CB_ColdBoxTopLid', (0.0, 0.30, 1.69), (1.02, 0.88, 0.10), mats['frame'], col, bevel=0.025))
    add(box('CB_ColdBoxLeftSeam', (-0.43, -0.15, 0.94), (0.022, 0.025, 1.25), mats['metal_dark'], col, bevel=0.004))
    add(box('CB_ColdBoxRightSeam', (0.43, -0.15, 0.94), (0.022, 0.025, 1.25), mats['metal_dark'], col, bevel=0.004))
    for x in (-0.36, 0.36):
        for z in (0.36, 1.49):
            add(cylinder(f'CB_ColdBoxLidBolt{x}{z}', (x, -0.154, z), 0.012, 0.016, mats['metal'], col,
                         rot=(math.radians(90), 0, 0), vertices=12, bevel=0.002))
    text_obj('CB_ColdBoxLabel', 'HYDROGEN COLD BOX', (0.0, -0.158, 1.36), 0.047, mats['label'], col)
    text_obj('CB_VacuumLabel', 'VACUUM JACKETED', (0.0, -0.158, 1.29), 0.026, mats['label'], col)

    for side, x in [('L', -0.68), ('R', 0.68)]:
        add(cylinder(f'CB_HeliumBuffer{side}', (x, 0.53, 0.89), 0.245, 1.34, mats['metal'], col,
                     vertices=48, bevel=0.018))
        add(sphere(f'CB_HeliumBufferTop{side}', (x, 0.53, 1.56), (0.245, 0.245, 0.16), mats['metal'], col))
        add(sphere(f'CB_HeliumBufferBottom{side}', (x, 0.53, 0.22), (0.245, 0.245, 0.12), mats['metal'], col))
        add(box(f'CB_BufferClampLow{side}', (x, 0.53, 0.49), (0.56, 0.08, 0.075), mats['frame'], col, bevel=0.01))
        add(box(f'CB_BufferClampHigh{side}', (x, 0.53, 1.23), (0.56, 0.08, 0.075), mats['frame'], col, bevel=0.01))
        add(cylinder(f'CB_BufferValve{side}', (x, 0.53, 1.72), 0.042, 0.12, mats['brass'], col,
                     vertices=20, bevel=0.004))
        add(cylinder(f'CB_BufferHandwheel{side}', (x, 0.53, 1.791), 0.085, 0.022, mats['red'], col,
                     vertices=24, bevel=0.004))

    for side, x in [('L', -0.55), ('R', 0.55)]:
        add(box(f'CB_CompressorSkid{side}', (x, -0.51, 0.47), (0.66, 0.67, 0.70), mats['body'], col, bevel=0.04))
        add(box(f'CB_CompressorTop{side}', (x, -0.51, 0.84), (0.68, 0.69, 0.07), mats['frame'], col, bevel=0.012))
        add(box(f'CB_CompressorFrontPanel{side}', (x, -0.86, 0.48), (0.55, 0.035, 0.51), mats['panel'], col, bevel=0.016))
        side_x = x + (-0.34 if x < 0 else 0.34)
        for i in range(6):
            add(box(f'CB_CompressorVent{side}{i}', (side_x, -0.47, 0.31 + i * 0.065),
                    (0.014, 0.36, 0.025), mats['rubber'], col, bevel=0.003))
        fan_z = 0.36 if x < 0 else 0.58
        add(stock_copy(stock['Fan'], f'CB_StockFan{side}', (x, -0.888, fan_z),
                       (0, 0, math.pi), 1.65, mats['fan'], col))
        add_fan_grille(f'CB_FanGuard{side}', (x, -0.905, fan_z), 0.115, mats['metal_dark'], col, bar_count=5)

    for side, x in [('L', -0.55), ('R', 0.55)]:
        add(pipe(f'CB_CompressorProcessLine{side}', [(x, -0.28, 0.73), (x * 0.86, -0.02, 0.95), (x * 0.55, 0.02, 1.10)],
                 0.032, mats['copper'], col))
        add(pipe(f'CB_BufferEqualizer{side}', [(x, 0.35, 0.91), (x * 0.88, 0.53, 1.06), (x + (0.03 if x < 0 else -0.03), 0.53, 1.17)],
                 0.025, mats['copper'], col))

    rear_manifold_points = [(-0.75, 0.79, 1.34), (-0.35, 0.82, 1.42), (0.35, 0.82, 1.42), (0.75, 0.79, 1.34)]
    add(pipe('CB_RearManifold', rear_manifold_points, 0.043, mats['metal'], col))
    add(pipe_end_flange('CB_RearManifoldEndCapL', rear_manifold_points[0],
                        Vector(rear_manifold_points[1]) - Vector(rear_manifold_points[0]),
                        0.058, 0.028, mats['metal_dark'], col))
    add(pipe_end_flange('CB_RearManifoldEndCapR', rear_manifold_points[-1],
                        Vector(rear_manifold_points[-1]) - Vector(rear_manifold_points[-2]),
                        0.058, 0.028, mats['metal_dark'], col))
    for x in (-0.72, 0.72):
        add(cyl_between(f'CB_ManifoldSupport{x}', (x, 0.76, 0.24), (x, 0.79, 1.31), 0.025, mats['frame'], col))
    for x in (-0.48, 0.0, 0.48):
        add(cylinder(f'CB_ManifoldFlange{x}', (x, 0.815, 1.42), 0.07, 0.035, mats['metal_dark'], col,
                     rot=(math.radians(90), 0, 0), vertices=24, bevel=0.004))

    add(box('CB_HeatExchangerFrame', (0.53, 0.05, 1.08), (0.16, 0.48, 0.62), mats['metal_dark'], col, bevel=0.015))
    for i in range(12):
        y = -0.14 + i * 0.034
        add(box(f'CB_HeatExchangerFin{i}', (0.565, y, 1.08), (0.22, 0.009, 0.55), mats['metal'], col, bevel=0.002))
    for z in (0.87, 1.29):
        add(pipe(f'CB_HeatExchangerPipe{z}', [(0.43, -0.12, z), (0.62, -0.03, z), (0.62, 0.20, z), (0.43, 0.23, z)],
                 0.018, mats['copper'], col, resolution=2))

    add(box('CB_ControlCabinet', (-0.64, -0.88, 0.95), (0.54, 0.18, 0.92), mats['body'], col, bevel=0.028))
    panel = add_control_panel('CB', (-0.64, -0.985, 1.02), 0.50, 0.58, mats, stock, col, industrial=True)
    objs.append(panel)
    text_obj('CB_ControlLabel', 'LIQUEFIER CONTROL', (-0.64, -1.031, 1.39), 0.029, mats['label'], col)

    cradle_x, cradle_y = 0.55, -1.10
    add(box('CB_CanisterCradleBase', (cradle_x, cradle_y, 0.11), (0.46, 0.43, 0.09), mats['frame'], col, bevel=0.015))
    add(box('CB_CanisterCradleBack', (cradle_x, cradle_y + 0.18, 0.28), (0.28, 0.06, 0.34), mats['frame'], col, bevel=0.012))
    for side_name, side_x in [('Left', cradle_x - 0.20), ('Right', cradle_x + 0.20)]:
        for end_name, end_y in [('Front', cradle_y - 0.16), ('Rear', cradle_y + 0.16)]:
            add(cyl_between(f'CB_CanisterCradle{side_name}{end_name}Post',
                            (side_x, end_y, 0.14), (side_x, end_y, 0.45), 0.021, mats['frame'], col))
        add(cyl_between(f'CB_CanisterCradle{side_name}TopRail',
                        (side_x, cradle_y - 0.16, 0.45), (side_x, cradle_y + 0.16, 0.45), 0.021, mats['frame'], col))
        add(cyl_between(f'CB_CanisterCradle{side_name}LowRail',
                        (side_x, cradle_y - 0.16, 0.18), (side_x, cradle_y + 0.16, 0.18), 0.016, mats['frame'], col))
    add(cyl_between('CB_CradleBraceL', (0.35, -0.88, 0.14), (cradle_x - 0.20, cradle_y + 0.12, 0.38), 0.022, mats['frame'], col))
    add(cyl_between('CB_CradleBraceR', (0.78, -0.88, 0.14), (cradle_x + 0.20, cradle_y + 0.12, 0.38), 0.022, mats['frame'], col))
    text_obj('CB_ChargeLabel', 'He CHARGE', (cradle_x, cradle_y + 0.145, 0.37), 0.033, mats['label'], col)

    for prefix, template, x, y, rot, connector_mat in [
        ('ColdGas', 'PipeConnectorGasCurved', 1.00, -0.50, -90, mats['gas_pipe']),
        ('ColdLiquid', 'PipeConnectorLiquidCurved', 1.00, 0.50, -90, mats['liquid_pipe_stock']),
        ('HotGas', 'PipeConnectorGasCurved', -1.00, -0.50, 90, mats['gas_pipe']),
        ('HotLiquid', 'PipeConnectorLiquidCurved', -1.00, 0.50, 90, mats['liquid_pipe_stock'])]:
        rotation = (0, 0, math.radians(rot))
        connector = stock_copy(stock[template], 'CB_' + prefix + 'StockConnector',
                               (x, y, 0.0), rotation, 1.0, connector_mat, col)
        assign_pipe_connector_materials(connector, connector_mat, mats['connector_gray'],
                                        0.224 if 'Gas' in prefix else 0.205)
        add(connector)
    for bx in (-0.92, 0.92):
        for by in (-0.50, 0.50):
            add(box(f'CB_ConnectorBoss{bx}{by}', (bx, by, 0.02), (0.19, 0.20, 0.24), mats['frame'], col, bevel=0.02))

    for name, x, y, mat in [
        ('ColdGas', 0.95, -0.50, mats['cold']), ('ColdLiquid', 0.95, 0.50, mats['cold']),
        ('HotGas', -0.95, -0.50, mats['hot']), ('HotLiquid', -0.95, 0.50, mats['hot'])]:
        inward = -0.12 if x > 0 else 0.12
        add(cyl_between('CB_' + name + 'StructuralPipeStub', (x, y, 0.02), (x + inward, y, 0.12),
                        0.036, mat, col, vertices=24, bevel=0.004))

    add(stock_copy(stock['PowerConnectorCurved'], 'CB_PowerDataStockConnector',
                   (0.0, -1.00, 0.0), (0, 0, math.pi), 1.0, mats['connector_gray'], col))
    add(box('CB_PowerDataStockConnectorSupportBar', (0.0, -1.04, 0.0366), (0.12, 0.20, 0.1764), mats['frame'], col, bevel=0.008))
    add_power_data_pictogram('CB', (0.0, -1.165, 0.128), mats, stock, col)

    add(box('CB_FrontCautionStrip', (0.0, -0.958, 0.16), (0.62, 0.015, 0.052), mats['caution'], col, bevel=0.003))
    for i in range(8):
        add(box(f'CB_CautionSlash{i}', (-0.25 + i * 0.07, -0.968, 0.16), (0.022, 0.006, 0.056), mats['label'], col,
                bevel=0.001, rot=(0, math.radians(22), 0)))

    for i, x in enumerate((-0.30, 0.30)):
        add(cylinder(f'CB_PressureGauge{i}', (x, -0.166, 1.12), 0.065, 0.035, mats['metal_dark'], col,
                     rot=(math.radians(90), 0, 0), vertices=28, bevel=0.005))
        add(cylinder(f'CB_PressureGaugeFace{i}', (x, -0.187, 1.12), 0.052, 0.006, mats['body_light'], col,
                     rot=(math.radians(90), 0, 0), vertices=28, bevel=0.002))
        add(cyl_between(f'CB_GaugeNeedle{i}', (x, -0.193, 1.12), (x + 0.026, -0.194, 1.145), 0.004,
                        mats['red'], col, vertices=8, bevel=0.001))

    parent_to_root(list(col.objects), root)
    return col, root


def export_collection(col, root, filename):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in col.objects:
        obj.select_set(True)
    root.select_set(True)
    bpy.context.view_layer.objects.active = root
    path = os.path.join(MODEL_OUT, filename)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options='FBX_SCALE_NONE',
                             object_types={'EMPTY', 'MESH'}, mesh_smooth_type='FACE', use_mesh_modifiers=True,
                             add_leaf_bones=False, bake_anim=False)
    return path


def look_at(obj, target):
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()


def render_model(col, root, filename, camera_loc, target, width=760, height=640):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.film_transparent = False
    scene.world.color = (0.025, 0.025, 0.025)

    for c in (bpy.data.collections.get('DeepCoolerPulseTube'), bpy.data.collections.get('DeepCoolerHydrogenColdBox')):
        if c:
            c.hide_render = c != col
    bpy.data.collections['StockTemplates'].hide_render = True

    cam_data = bpy.data.cameras.new('RenderCamera')
    cam = bpy.data.objects.new('RenderCamera', cam_data)
    scene.collection.objects.link(cam)
    cam.location = camera_loc
    cam_data.lens = 52
    look_at(cam, target)
    scene.camera = cam

    key_data = bpy.data.lights.new('KeyLight', 'AREA')
    key_data.energy = 950
    key_data.shape = 'DISK'
    key_data.size = 5.0
    key = bpy.data.objects.new('KeyLight', key_data)
    key.location = (3.5, -4.0, 5.5)
    scene.collection.objects.link(key)
    look_at(key, target)

    fill_data = bpy.data.lights.new('FillLight', 'AREA')
    fill_data.energy = 500
    fill_data.size = 4.0
    fill = bpy.data.objects.new('FillLight', fill_data)
    fill.location = (-3.0, -1.0, 3.0)
    scene.collection.objects.link(fill)
    look_at(fill, target)

    rim_data = bpy.data.lights.new('RimLight', 'AREA')
    rim_data.energy = 700
    rim_data.size = 3.0
    rim = bpy.data.objects.new('RimLight', rim_data)
    rim.location = (0.5, 4.0, 4.0)
    scene.collection.objects.link(rim)
    look_at(rim, target)

    floor_mat = mat_principled('VerificationFloorMat', (0.055, 0.06, 0.065), roughness=0.7)
    floor = box('VerificationFloor', (0, 0, -0.055), (7, 7, 0.08), floor_mat, collection('RenderHelpers'), bevel=0.0)
    floor.hide_render = False

    path = os.path.join(RENDER_OUT, filename)
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)

    for obj in (cam, key, fill, rim, floor):
        bpy.data.objects.remove(obj, do_unlink=True)
    return path


def main():
    reset_scene()
    collection('StockTemplates')
    collection('RenderHelpers')
    mats = make_materials()
    stock_names = [
        'PipeConnectorGasCurved', 'PipeConnectorLiquidCurved', 'PowerConnectorCurved',
        'HelperPowerDataNoPlus', 'SwitchBaseNoShadow', 'SwitchOnOff', 'AutolatheActivateSquare',
        'InfoScreen', 'ScreenNoShadow', 'Big_Fan', 'Fan'
    ]
    stock = {name: import_stock(name) for name in stock_names}

    pulse_col, pulse_root = build_pulse(mats, stock)
    cold_col, cold_root = build_coldbox(mats, stock)

    pulse_fbx = export_collection(pulse_col, pulse_root, 'DeepCoolerPulseTube.fbx')
    cold_fbx = export_collection(cold_col, cold_root, 'DeepCoolerHydrogenColdBox.fbx')

    pulse_png = render_model(pulse_col, pulse_root, 'DeepCoolerPulseTube.png', (2.25, -2.65, 2.0), (0, -0.05, 0.58))
    cold_png = render_model(cold_col, cold_root, 'DeepCoolerHydrogenColdBox.png', (3.8, -4.5, 3.1), (0, -0.05, 0.82), width=860, height=680)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)
    print('PULSE_FBX=' + pulse_fbx)
    print('COLD_FBX=' + cold_fbx)
    print('PULSE_RENDER=' + pulse_png)
    print('COLD_RENDER=' + cold_png)
    print('BLEND=' + BLEND_OUT)


if __name__ == '__main__':
    main()
