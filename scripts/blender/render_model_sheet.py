# Close-up, high-resolution renders of game models on a transparent background, for the owner to mark up details
# (owner, 30 Nov 2026: "I need a high-res image of each model separately ... transparent ... close-up ... wouldn't it be
# easier from the Blender model?"). Each building GLB is imported and given the same scanned materials the game applies
# (godot/assets/models/materials.json over assets-cache/textures), lit by a low warm sun and a soft sky, and rendered in
# Cycles with a shadow catcher so its own ground shadow stays. Review only; nothing here goes into the game.
# Run: blender -b --python scripts/blender/render_model_sheet.py -- <out-dir> <size> kind-level [kind-level ...]
import bpy, json, math, os, sys
from mathutils import Vector

ARGS = sys.argv[sys.argv.index('--') + 1:]
OUT = os.path.abspath(ARGS[0]); SIZE = int(ARGS[1]); MODELS = ARGS[2:]
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
LIB = json.load(open(os.path.join(ROOT, 'godot', 'assets', 'models', 'materials.json')))
TEX = os.path.join(ROOT, 'assets-cache', 'textures')
os.makedirs(OUT, exist_ok=True)

def library_material(name):
    e = LIB.get(name)
    if e is None: return None
    m = bpy.data.materials.new(name + '-lib'); m.use_nodes = True
    nt = m.node_tree; n = nt.nodes; l = nt.links
    bsdf = n['Principled BSDF']
    uv = n.new('ShaderNodeTexCoord'); mp = n.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (e['scale'],) * 3
    l.new(uv.outputs['UV'], mp.inputs['Vector'])
    def tex(file, colour):
        t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(TEX, e['surface'], file), check_existing=True)
        t.image.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'; l.new(mp.outputs['Vector'], t.inputs['Vector']); return t
    col = tex('color.jpg', True)
    hsv = n.new('ShaderNodeHueSaturation'); hsv.inputs['Saturation'].default_value = e['saturation']; l.new(col.outputs['Color'], hsv.inputs['Color'])
    mul = n.new('ShaderNodeMix'); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'; mul.inputs['Factor'].default_value = 1
    # Blender's Mix node has float, vector and colour sockets that share the names A/B/Result: pick the colour ones.
    sock = lambda socks, ident: next(s for s in socks if s.identifier == ident)
    l.new(hsv.outputs['Color'], sock(mul.inputs, 'A_Color')); sock(mul.inputs, 'B_Color').default_value = (*e['tint'], 1)
    l.new(sock(mul.outputs, 'Result_Color'), bsdf.inputs['Base Color'])
    arm = tex('arm.jpg', False); sep = n.new('ShaderNodeSeparateColor'); l.new(arm.outputs['Color'], sep.inputs['Color'])
    if e['rough'] >= 0: bsdf.inputs['Roughness'].default_value = e['rough']
    else: l.new(sep.outputs['Green'], bsdf.inputs['Roughness'])
    if e['metal'] >= 0: bsdf.inputs['Metallic'].default_value = e['metal']
    else: l.new(sep.outputs['Blue'], bsdf.inputs['Metallic'])
    nm = n.new('ShaderNodeNormalMap'); l.new(tex('normal.jpg', False).outputs['Color'], nm.inputs['Color']); l.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
    return m

for model in MODELS:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    bpy.ops.import_scene.gltf(filepath=os.path.join(ROOT, 'godot', 'assets', 'models', f'{model}.glb'))
    meshes = [o for o in sc.objects if o.type == 'MESH']
    for o in meshes:
        for slot in o.material_slots:
            if slot.material and (lib := library_material(slot.material.name)): slot.material = lib
    pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    centre = (lo + hi) / 2; radius = (hi - lo).length / 2
    # Ground shadow on a catcher, so the model stands on something while the background stays transparent.
    bpy.ops.mesh.primitive_plane_add(size=radius * 8, location=(centre.x, centre.y, lo.z)); bpy.context.object.is_shadow_catcher = True
    # The game's light: a low warm sun from the south-west and a soft blue-grey sky.
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun)
    sun.data.energy = 4.2; sun.data.color = (1, .9, .76); sun.data.angle = math.radians(2); sun.rotation_euler = (math.radians(58), 0, math.radians(-40))
    world = bpy.data.worlds.new('sky'); sc.world = world; world.use_nodes = True
    world.node_tree.nodes['Background'].inputs['Color'].default_value = (.62, .7, .82, 1); world.node_tree.nodes['Background'].inputs['Strength'].default_value = .9
    # Three-quarter view from above (about the game camera's pitch), framed close.
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.lens = 85; dist = radius / math.tan(cam.data.angle / 2) * 1.08
    d = Vector((math.cos(math.radians(-55)) * math.cos(math.radians(38)), math.sin(math.radians(-55)) * math.cos(math.radians(38)), math.sin(math.radians(38))))
    cam.location = centre + d * dist; cam.rotation_euler = (centre - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 160; sc.cycles.use_denoising = True
    try:
        prefs = bpy.context.preferences.addons['cycles'].preferences; prefs.compute_device_type = 'OPTIX'; prefs.get_devices()
        for dev in prefs.devices: dev.use = True
        sc.cycles.device = 'GPU'
    except Exception as ex: print('cpu render', ex)
    sc.render.film_transparent = True; sc.render.resolution_x = sc.render.resolution_y = SIZE
    sc.view_settings.view_transform = 'AgX'; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'
    sc.render.filepath = os.path.join(OUT, f'{model}.png'); bpy.ops.render.render(write_still=True)
    print('RENDERED', model)
