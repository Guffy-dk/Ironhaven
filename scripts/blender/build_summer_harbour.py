# Nordic summer harbour models for the Godot slice (owner decision, 25 Nov 2026).
# Run: blender -b --python scripts/blender/build_summer_harbour.py -- <assets-cache> <out-dir>
# Builds painted-timber and brick buildings sized to the game footprints (1 unit = 1 tile) with
# CC0 Poly Haven PBR materials, exports each as GLB, and exports the creature bases from
# docs/design/coastal-creatures.blend. Everything is generated, so it is reproducible from source.
import bpy, bmesh, math, os, sys, json
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:]
# Absolute: Blender does not resolve relative image paths against the shell's working directory on Windows.
CACHE, OUT = os.path.abspath(argv[0]), os.path.abspath(argv[1])
os.makedirs(OUT, exist_ok=True)

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

# Shared material library (29 Nov 2026): building GLBs carry no images. Each textured material is written to
# materials.json (scan surface, tint, scale, overrides) and Godot builds it from the shared textures in assets/textures,
# so 88 models no longer embed 6.6 GB of duplicate texture copies.
LIBRARY = {}

def texture_material(name, surface, tint=(1, 1, 1, 1), scale=1.0, rough=None, metal=None, saturation=1.0):
    LIBRARY[name] = {'surface': surface, 'tint': list(tint[:3]), 'scale': scale, 'rough': -1 if rough is None else rough, 'metal': -1 if metal is None else metal, 'saturation': saturation}
    mat = bpy.data.materials.new(name); mat.use_nodes = True
    nt = mat.node_tree; bsdf = nt.nodes['Principled BSDF']
    base = os.path.join(CACHE, 'textures', surface)
    coord = nt.nodes.new('ShaderNodeTexCoord'); mapping = nt.nodes.new('ShaderNodeMapping')
    mapping.inputs['Scale'].default_value = (scale, scale, scale)
    nt.links.new(coord.outputs['UV'], mapping.inputs['Vector'])
    def image(file, colour):
        node = nt.nodes.new('ShaderNodeTexImage'); node.image = bpy.data.images.load(os.path.join(base, file))
        node.image.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'
        nt.links.new(mapping.outputs['Vector'], node.inputs['Vector']); return node
    col = image('color.jpg', True)
    mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs['Factor'].default_value = 1
    source = col.outputs['Color']
    if saturation != 1.0:
        # Strip a scan's own colour cast (e.g. rust-orange stains on concrete) before tinting.
        hsv = nt.nodes.new('ShaderNodeHueSaturation'); hsv.inputs['Saturation'].default_value = saturation
        nt.links.new(source, hsv.inputs['Color']); source = hsv.outputs['Color']
    nt.links.new(source, mix.inputs['A']); mix.inputs['B'].default_value = tint
    nt.links.new(mix.outputs['Result'], bsdf.inputs['Base Color'])
    arm = image('arm.jpg', False); sep = nt.nodes.new('ShaderNodeSeparateColor')
    nt.links.new(arm.outputs['Color'], sep.inputs['Color'])
    if rough is None: nt.links.new(sep.outputs['Green'], bsdf.inputs['Roughness'])
    else: bsdf.inputs['Roughness'].default_value = rough
    # Painted surfaces are dielectric even when the scan underneath is bare metal.
    if metal is None: nt.links.new(sep.outputs['Blue'], bsdf.inputs['Metallic'])
    else: bsdf.inputs['Metallic'].default_value = metal
    nrm = image('normal.jpg', False); nmap = nt.nodes.new('ShaderNodeNormalMap')
    nt.links.new(nrm.outputs['Color'], nmap.inputs['Color']); nt.links.new(nmap.outputs['Normal'], bsdf.inputs['Normal'])
    return mat

def flat_material(name, colour, rough=.5, metal=0., emission=None):
    mat = bpy.data.materials.new(name); mat.use_nodes = True; b = mat.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = colour; b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if emission: b.inputs['Emission Color'].default_value = emission[0]; b.inputs['Emission Strength'].default_value = emission[1]
    return mat

def box(name, size, loc, mat, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = bpy.context.object; o.name = name; o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    uv_box(o); o.data.materials.append(mat); return o

def cylinder(name, r, depth, loc, mat, verts=24, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth, location=loc, vertices=verts, rotation=rot)
    o = bpy.context.object; o.name = name; uv_box(o); o.data.materials.append(mat); return o

def uv_box(o, scale=1.0):
    # World-scale box projection: texel density stays constant across buildings of any size.
    me = o.data; bm = bmesh.new(); bm.from_mesh(me); uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            v = o.matrix_world @ l.vert.co
            u, w = (v.y, v.z) if ax == 0 else (v.x, v.z) if ax == 1 else (v.x, v.y)
            l[uv].uv = (u * scale, w * scale)
    bm.to_mesh(me); bm.free()

def gable_roof(name, width, depth, base, rise, mat, overhang=.12, gable=None):
    w, d = width / 2 + overhang, depth / 2 + overhang
    verts = [(-w, -d, base), (w, -d, base), (w, d, base), (-w, d, base), (0, -d, base + rise), (0, d, base + rise)]
    faces = [(0, 1, 4), (3, 5, 2), (0, 4, 5, 3), (1, 2, 5, 4), (0, 3, 2, 1)]
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.update()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    me.materials.append(mat)
    if gable:
        # Gable ends carry the wall finish, not the roof covering.
        me.materials.append(gable); me.polygons[0].material_index = me.polygons[1].material_index = 1
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.06); bm.to_mesh(me); bm.free()
    uv_box(o, 1.6); return o

def windows(prefix, width, depth, sill, height, count, glass, trim, side_y=True):
    for i in range(count):
        x = -width / 2 + (i + .5) * width / count
        for s in (-1, 1) if side_y else (1,):
            box(f'{prefix}-trim-{i}-{s}', (.42, .05, .52), (x, s * (depth / 2 + .02), sill + height / 2), trim)
            box(f'{prefix}-glass-{i}-{s}', (.32, .05, .4), (x, s * (depth / 2 + .035), sill + height / 2), glass)

def export(name):
    for o in bpy.data.objects: o.select_set(True)
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35))
    bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, name + '.glb'), export_format='GLB', export_apply=True, export_image_format='NONE')
    path = os.path.join(OUT, 'materials.json'); known = json.load(open(path)) if os.path.exists(path) else {}
    known.update(LIBRARY); json.dump(known, open(path, 'w'), indent=1, sort_keys=True)

def bevel(o, w=.025, seg=2):
    m = o.modifiers.new('bevel', 'BEVEL'); m.width = w; m.segments = seg; m.limit_method = 'ANGLE'; return o

def bbox(name, size, loc, mat, rot=(0, 0, 0), w=.025):
    return bevel(box(name, size, loc, mat, rot), min(w, min(size) * .3))

def plinth(prefix, width, depth, height, mat, block=.55):
    # Dressed granite blocks with mortar gaps instead of one slab.
    for side in (-1, 1):
        for axis in ('x', 'y'):
            span = width if axis == 'x' else depth
            n = max(2, round(span / block))
            for i in range(n):
                c = -span / 2 + (i + .5) * span / n; l = span / n - .03
                loc = (c, side * depth / 2, height / 2) if axis == 'x' else (side * width / 2, c, height / 2)
                size = (l, .3, height) if axis == 'x' else (.3, l, height)
                bbox(f'{prefix}-{axis}{side}{i}', size, loc, mat, w=.04)
    box(f'{prefix}-core', (width - .3, depth - .3, height - .02), (0, 0, height / 2), mat)

def clad(prefix, width, depth, z0, height, wall, batten, step=.3):
    # Board-and-batten timber walls: a solid wall plus raised battens every `step`.
    bbox(f'{prefix}-wall', (width, depth, height), (0, 0, z0 + height / 2), wall, w=.015)
    for side in (-1, 1):
        n = max(2, round(width / step))
        for i in range(1, n):
            x = -width / 2 + i * width / n
            box(f'{prefix}-bx{side}{i}', (.055, .04, height), (x, side * (depth / 2 + .02), z0 + height / 2), batten)
        n = max(2, round(depth / step))
        for i in range(1, n):
            y = -depth / 2 + i * depth / n
            box(f'{prefix}-by{side}{i}', (.04, .055, height), (side * (width / 2 + .02), y, z0 + height / 2), batten)
    for sx in (-1, 1):
        for sy in (-1, 1):
            bbox(f'{prefix}-corner{sx}{sy}', (.12, .12, height + .02), (sx * width / 2, sy * depth / 2, z0 + height / 2), batten, w=.02)
    bbox(f'{prefix}-skirt', (width + .1, depth + .1, .14), (0, 0, z0 + .07), batten, w=.02)

def window(prefix, centre, axis, w, h, glass, trim, panes=(2, 2)):
    # Framed, glazing-barred, recessed window with a sill on a wall facing ±axis.
    x, y, z = centre; s = 1 if (y if axis == 'y' else x) > 0 else -1
    def put(name, size, off):
        dx, dz, out = off
        if axis == 'y': bbox(name, (size[0], size[2], size[1]), (x + dx, y + s * out, z + dz), trim, w=.01)
        else: bbox(name, (size[2], size[0], size[1]), (x + s * out, y + dx, z + dz), trim, w=.01)
    t = .07
    put(f'{prefix}-top', (w + .1, t * 1.4, .06), (0, h / 2 + t / 2, .03))
    put(f'{prefix}-sill', (w + .16, t, .1), (0, -h / 2 - t / 2, .05))
    put(f'{prefix}-l', (t, h, .05), (-w / 2, 0, .025)); put(f'{prefix}-r', (t, h, .05), (w / 2, 0, .025))
    for i in range(1, panes[0]): put(f'{prefix}-v{i}', (.025, h, .035), (-w / 2 + i * w / panes[0], 0, .01))
    for i in range(1, panes[1]): put(f'{prefix}-h{i}', (w, .025, .035), (0, -h / 2 + i * h / panes[1], .01))
    if axis == 'y': box(f'{prefix}-glass', (w, .02, h), (x, y - s * .01, z), glass)
    else: box(f'{prefix}-glass', (.02, w, h), (x - s * .01, y, z), glass)

def roof(prefix, width, depth, base, rise, cover, trim, overhang=.22, gable=None):
    gable_roof(prefix, width, depth, base, rise, cover, overhang, gable)
    half = width / 2 + overhang; slope = math.atan2(rise, half); length = math.hypot(half, rise)
    bbox(f'{prefix}-ridge', (.16, depth + 2 * overhang + .04, .1), (0, 0, base + rise + .04), trim, w=.02)
    for sy in (-1, 1):
        for sx in (-1, 1):
            bbox(f'{prefix}-barge{sx}{sy}', (length + .05, .05, .16), (sx * half / 2, sy * (depth / 2 + overhang + .02), base + rise / 2 - .02), trim, rot=(0, sx * slope, 0), w=.015)
    for sx in (-1, 1):
        bbox(f'{prefix}-fascia{sx}', (.05, depth + 2 * overhang, .14), (sx * half, 0, base - .03), trim, w=.015)
        cylinder(f'{prefix}-gutter{sx}', .055, depth + 2 * overhang, (sx * (half + .05), 0, base - .06), trim, 10, rot=(math.pi / 2, 0, 0))
        cylinder(f'{prefix}-down{sx}', .035, base - .1, (sx * (half + .05), depth / 2 + overhang - .1, (base - .1) / 2), trim, 10)

def chimney(prefix, at, w, top, brick, cap):
    x, y = at
    bbox(f'{prefix}-stack', (w, w, top), (x, y, top / 2), brick, w=.02)
    for k, z in enumerate((top - .45, top - .12)):
        bbox(f'{prefix}-band{k}', (w + .1, w + .1, .1), (x, y, z), brick, w=.02)
    cylinder(f'{prefix}-pot', w * .22, .3, (x, y, top + .15), cap, 16)

def materials():
    return {
        'red': texture_material('falu-red-timber', 'painted-wood', (0.55, 0.12, 0.08, 1), 1.1),
        'redboard': texture_material('falu-red-batten', 'painted-wood', (0.48, 0.1, 0.07, 1), 1.6),
        'ochre': texture_material('ochre-timber', 'painted-wood', (0.78, 0.55, 0.22, 1), 1.1),
        'white': texture_material('white-trim', 'painted-wood', (0.62, 0.6, 0.55, 1), 1.8),
        'brick': texture_material('harbour-brick', 'brick', scale=.9),
        'slate': texture_material('slate-roof', 'slate-roof', (0.42, 0.45, 0.5, 1), .9),
        'tin': texture_material('corrugated-roof', 'corrugated-iron', (0.62, 0.64, 0.64, 1), 1.0),
        # Type colours read from above (owner, 25 Nov 2026): every factory type has its own roof.
        'charcoal': texture_material('charcoal-slate', 'slate-roof', (0.09, 0.095, 0.11, 1), .9),
        'greentin': texture_material('green-tin', 'corrugated-iron', (0.2, 0.32, 0.24, 1), 1.0, metal=0),
        'bluetin': texture_material('blue-tin', 'corrugated-iron', (0.28, 0.36, 0.44, 1), 1.0, metal=0),
        # Level bands are worn paint: still the brightest thing on a roof, but carrying the scan's grime.
        'plate': texture_material('galvanised-plate', 'steel-plate', (0.55, 0.57, 0.58, 1), 1.3),
        'motorgrey': texture_material('motor-grey', 'concrete', (0.22, 0.24, 0.26, 1), 1.6),
        'silo': texture_material('silo-grey', 'concrete', (0.5, 0.52, 0.53, 1), 1.2),
        'chrome': flat_material('ram-chrome', (0.8, 0.8, 0.8, 1), .15, 1.0),
        'rubber': flat_material('hose-rubber', (0.03, 0.03, 0.03, 1), .7),
        'stone': texture_material('granite-plinth', 'terrain-granite', (0.7, 0.68, 0.66, 1), .8),
        'timber': texture_material('tarred-timber', 'timber', (0.5, 0.42, 0.34, 1), 1.4),
        'steel': texture_material('painted-steel', 'steel-plate', (0.32, 0.36, 0.37, 1), 1.2),
        'rust': texture_material('rusted-iron', 'rust', scale=1.2),
        # Era smelter (ART_BIBLE v1.1): rusted corrugated iron, soot, coal and glassy slag.
        'rusttin': texture_material('rusted-corrugated', 'corrugated-iron', (0.46, 0.3, 0.22, 1), 1.0, metal=0),
        'soot': flat_material('soot', (0.02, 0.018, 0.016, 1), .95),
        # 1940s poured concrete: neutral grey, the scan's rust stains desaturated away.
        'cast': texture_material('cast-concrete', 'concrete', (0.62, 0.62, 0.6, 1), .7, saturation=.12),
        # Period machinery: grey-green paint over red-lead primer (ART_BIBLE palette); dark banded ironstone.
        'machine': texture_material('machine-green', 'steel-plate', (0.31, 0.35, 0.31, 1), 1.2, metal=0, saturation=.3),
        'primer': texture_material('red-lead', 'steel-plate', (0.48, 0.2, 0.13, 1), 1.2, metal=0, saturation=.4),
        'schist': texture_material('malachite-schist', 'terrain-granite', (0.2, 0.28, 0.24, 1), .9, saturation=.3),
        'coalrock': texture_material('coal-seam', 'terrain-granite', (0.07, 0.07, 0.075, 1), 1.1, rough=.35, saturation=.1),
        'ironstone': texture_material('ironstone', 'terrain-granite', (0.36, 0.33, 0.34, 1), .9, saturation=.35),
        'mouthdark': flat_material('furnace-throat', (0.03, 0.012, 0.006, 1), .8, 0, ((1.0, .28, .05, 1), 1.6)),
        'coal': flat_material('coal-heap', (0.03, 0.03, 0.032, 1), .45),
        'slag': flat_material('glassy-slag', (0.06, 0.05, 0.045, 1), .22),
        'concrete': texture_material('lime-render', 'concrete', (0.58, 0.57, 0.54, 1), .8),
        'redrender': flat_material('red-render', (0.5, 0.06, 0.04, 1), .6),
        'glass': flat_material('window-glass', (0.05, 0.07, 0.08, 1), .05, .2),
        'lit': flat_material('lamplit-glass', (0.08, 0.07, 0.05, 1), .1, 0, ((1.0, .62, .3, 1), .7)),
        # Deep orange, not white: a furnace seen through its door, not a lit screen.
        'furnace': flat_material('furnace-glow', (0.2, 0.05, 0.01, 1), .6, 0, ((1.0, .3, .05, 1), 2.2)),
        'lamp': flat_material('lantern', (1, .93, .78, 1), .2, 0, ((1, .9, .65, 1), 8)),
        # Warehouse and lighthouse pass (ART_BIBLE palette, owner approved the hero test 29 Nov 2026):
        # tarred timber #2A2622, silvered pine #8B867E, weathered trim (no clean white), yellowed lime render,
        # a red-lead day mark, fibre-cement roofing.
        'tar': texture_material('tarred-logs', 'timber', (0.24, 0.2, 0.17, 1), 1.4, saturation=.5),
        'pine': texture_material('silvered-pine', 'timber', (0.72, 0.7, 0.65, 1), 1.6, saturation=.25),
        'oldtrim': texture_material('weathered-trim', 'painted-wood', (0.44, 0.42, 0.37, 1), 1.8, saturation=.4),
        'lime': texture_material('yellowed-lime-render', 'concrete', (0.8, 0.77, 0.68, 1), 2.2, saturation=.2),
        'daymark': texture_material('red-daymark', 'concrete', (0.5, 0.14, 0.09, 1), .8, saturation=.3),
        'fibre': texture_material('fibre-cement', 'concrete', (0.5, 0.51, 0.5, 1), 1.8, saturation=.1),
        'cast2': texture_material('cast-concrete-fine', 'concrete', (0.5, 0.5, 0.48, 1), 1.9, saturation=.1),
        'copperwire': flat_material('copper-wire', (.24, .11, .06, 1), .5, .55),
        # Turret parapets of era III (detail guide: 1940 concrete #9A968C, weathered grey, not the near-white fine cast).
        'castgrey': texture_material('weathered-concrete', 'concrete', (0.3, 0.3, 0.285, 1), .7, saturation=.12),
        'blackiron': texture_material('black-iron', 'steel-plate', (0.17, 0.17, 0.18, 1), 1.2, metal=0, saturation=.2),
    }

def era_of(level):
    # ART_BIBLE v1.1 (owner-approved 28 Nov 2026): level = era + count. Eras: 1-4 timber and stone (c. 1905),
    # 5-8 brick and riveted steel (c. 1925), 9-11 concrete and steel (c. 1945). The count of the type's
    # dominant element (smelter: stacks) is the level within the era.
    return (1, level) if level <= 4 else (2, level - 4) if level <= 8 else (3, level - 8)

def tapered(name, base, top_w, height, loc, mat):
    # A square stack that narrows toward the top, as masonry stacks were built.
    bpy.ops.mesh.primitive_cube_add(size=1, location=(loc[0], loc[1], loc[2] + height / 2))
    o = bpy.context.object; o.name = name; o.scale = (base, base, height); bpy.ops.object.transform_apply(scale=True)
    me = o.data; bm = bmesh.new(); bm.from_mesh(me)
    for v in bm.verts:
        if v.co.z > 0: v.co.x *= top_w / base; v.co.y *= top_w / base
    bm.to_mesh(me); bm.free(); uv_box(o); o.data.materials.append(mat); return bevel(o, .02)

def heap(name, at, r, h, mat, seed=3):
    # Irregular dumped heap (slag, coal, ore): a flattened, jittered sphere sunk into the ground.
    import random; random.seed(seed)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=1, location=(at[0], at[1], 0))
    o = bpy.context.object; o.name = name
    for v in o.data.vertices:
        k = 1 + random.uniform(-.18, .18); v.co.x *= r * k; v.co.y *= r * k * random.uniform(.8, 1.1); v.co.z = max(-.05, v.co.z) * h * k
    uv_box(o, 1.5); o.data.materials.append(mat); return o

def anchor(name, loc):
    # An empty the game finds by name to attach smoke, glow or moving parts (presentation only).
    e = bpy.data.objects.new(name, None); e.location = loc; bpy.context.collection.objects.link(e); return e

def smelter_stack(prefix, x, y, base, height, era, m):
    tapered(f'{prefix}', base, base * .72, height, (x, y, .3), m['brick'] if era < 3 else m['cast'])
    for k, f in enumerate((.18, .5, .8)):
        bbox(f'{prefix}-band{k}', (base * (1 - f * .28) + .06, base * (1 - f * .28) + .06, .07), (x, y, .3 + height * f), m['rust'] if era == 1 else m['steel'], w=.01)
    top = .3 + height
    bbox(f'{prefix}-crown', (base * .8, base * .8, .14), (x, y, top + .04), m['brick'] if era < 3 else m['cast'], w=.02)
    box(f'{prefix}-soot', (base * .74, base * .74, .02), (x, y, top + .12), m['soot'])
    if era >= 2:  # iron ladder up the stack
        for s in (-1, 1): box(f'{prefix}-rail{s}', (.025, .025, height * .9), (x + s * .1, y + base * .4 + .06, .3 + height * .47), m['steel'])
        for r in range(int(height / .35)): box(f'{prefix}-rung{r}', (.2, .02, .02), (x, y + base * .4 + .06, .5 + r * .35), m['steel'])
    if era == 3:  # service platform near the top
        bbox(f'{prefix}-deck', (base + .5, base + .5, .05), (x, y, top - .9), m['plate'], w=.01)
        for sx in (-1, 1):
            for sy in (-1, 1): box(f'{prefix}-post{sx}{sy}', (.03, .03, .35), (x + sx * (base / 2 + .22), y + sy * (base / 2 + .22), top - .7), m['steel'])
    anchor(f'smoke-{prefix}', (x, y, top + .2))

def smelter(level=1):
    # Smelter (3x3 tiles = 9 m). Era sets the build and materials; the number of stacks is the level within the era
    # (1-4, 1-4, 1-3). Ore enters by the hopper over the -x side (the ore belt); plates leave by the chute on +x.
    reset(); m = materials()
    era, count = era_of(level)
    if era == 1:
        # Fieldstone plinth, rubble-stone lower walls, brick above, rusted corrugated roof, timber charging bridge.
        plinth('plinth', 2.7, 2.3, .3, m['stone'])
        bbox('lower', (2.4, 2.0, .7), (0, 0, .65), m['stone'], w=.03)
        bbox('upper', (2.3, 1.9, .9), (0, 0, 1.45), m['brick'], w=.02)
        for sx in (-1, 1):
            for sy in (-1, 1): bbox(f'quoin{sx}{sy}', (.18, .18, 1.65), (sx * 1.17, sy * .97, 1.12), m['stone'], w=.03)
        roof('roof', 2.3, 1.9, 1.9, .7, m['rusttin'], m['timber'], .18, m['brick'])
        # Timber charging bridge up to the furnace top on the input side, with an ore barrow at the top.
        for i, z in enumerate((.45, .95, 1.45)):
            for sy in (-1, 1): bbox(f'trestle{i}{sy}', (.09, .09, z), (-1.25 - i * .12, sy * .32, z / 2), m['timber'], w=.01)
        bbox('bridge', (1.1, .8, .07), (-1.2, 0, 1.55), m['timber'], rot=(0, .25, 0), w=.01)
        bbox('barrow', (.3, .22, .16), (-.95, .15, 1.75), m['rust'], w=.01)
        heap('coalpile', (.9, 1.25), .5, .32, m['coal'], 5)
    elif era == 2:
        # Machine brick on a granite plinth, pilasters with iron ties, zinc roof with a vent lantern, riveted skip hoist.
        plinth('plinth', 2.8, 2.4, .32, m['stone'])
        bbox('hall', (2.5, 2.1, 1.7), (0, 0, 1.17), m['brick'], w=.02)
        for i in range(4):
            for sy in (-1, 1):
                x = -1.1 + i * .73
                bbox(f'pilaster{i}{sy}', (.16, .1, 1.72), (x, sy * 1.07, 1.18), m['brick'], w=.02)
                cylinder(f'tie{i}{sy}', .05, .03, (x, sy * 1.13, 1.7), m['rust'], 8, rot=(math.pi / 2, 0, 0))
        roof('roof', 2.5, 2.1, 2.02, .62, m['tin'], m['steel'], .2, m['brick'])
        bbox('lantern', (.5, 1.7, .3), (0, 0, 2.72), m['tin'], w=.02)
        for sy in (-1, 1): box(f'louvre{sy}', (.52, .02, .2), (0, sy * .86, 2.7), m['steel'])
        # Riveted steel skip hoist: inclined lattice from the belt side to the furnace top.
        for sy in (-1, 1):
            bbox(f'hoist-rail{sy}', (2.0, .06, .1), (-1.2, sy * .25, 1.35), m['steel'], rot=(0, .82, 0), w=.01)
            for k in range(5): box(f'hoist-brace{sy}{k}', (.04, .04, .32), (-1.85 + k * .32, sy * .25, .55 + k * .42), m['steel'])
        bbox('skip', (.3, .38, .26), (-1.5, 0, 1.0), m['rust'], rot=(0, .82, 0), w=.01)
        anchor('skip-path', (-1.5, 0, 1.0))
        heap('slag', (1.05, 1.3), .62, .45, m['slag'], 7)
    else:
        # Concrete hall with a glazing band, electrode furnace on the roof, pipe bridge to a transformer.
        bbox('base', (2.8, 2.4, .25), (0, 0, .125), m['stone'], w=.02)
        bbox('hall', (2.6, 2.2, 2.2), (0, 0, 1.35), m['cast'], w=.02)
        # Formwork joints: the horizontal lifts of a poured wall, readable as concrete at play zoom.
        for k in range(1, 4):
            for sy in (-1, 1): box(f'lift{k}{sy}', (2.62, .02, .025), (0, sy * 1.105, .25 + k * .5), m['soot'])
            for sx in (-1, 1): box(f'liftx{k}{sx}', (.02, 2.22, .025), (sx * 1.305, 0, .25 + k * .5), m['soot'])
        for sy in (-1, 1):
            box(f'glazing{sy}', (2.3, .03, .45), (0, sy * 1.1, 1.85), m['lit'] if sy < 0 else m['glass'])
            for i in range(9): box(f'mullion{sy}{i}', (.03, .05, .47), (-1.15 + i * .2875, sy * 1.11, 1.85), m['steel'])
        bbox('roofslab', (2.75, 2.35, .12), (0, 0, 2.5), m['cast'], w=.02)
        bbox('furnace-house', (1.1, 1.0, .55), (.35, 0, 2.83), m['plate'], w=.02)
        for i, y in enumerate((-.3, 0, .3)):
            cylinder(f'electrode{i}', .08, .7, (.35, y, 3.35), m['steel'], 12)
            cylinder(f'clamp{i}', .13, .08, (.35, y, 3.15), m['rust'], 12)
        for k in range(3): cylinder(f'pipe{k}', .06, 1.4, (-.3, -1.35 + k * .14, 1.3), m['steel'], 10, rot=(0, math.pi / 2, 0))
        bbox('transformer', (.6, .45, .55), (-.9, -1.3, .45), m['motorgrey'], w=.02)
        for i in range(5): box(f'fin{i}', (.02, .5, .45), (-1.18 + i * .14, -1.3, .45), m['steel'])
        for i in range(3): cylinder(f'insulator{i}', .04, .2, (-.75 + i * .1, -1.3, .82), m['slag'], 8)
        heap('slag', (1.15, 1.35), .55, .32, m['slag'], 9)
    # Ore hopper over the -x wall (the ore belt) and the plate chute on +x (the plate belt); the furnace mouth glows.
    bevel(box('hopper', (.6, .6, .4), (-1.55, 0, .95), m['rust']), .02)
    bbox('chute-in', (.35, .25, .1), (-1.6, 0, .55), m['steel'], rot=(0, .6, 0), w=.01)
    bbox('chute-out', (.5, .3, .06), (1.5, 0, .4), m['rust'], rot=(0, -.45, 0), w=.01)
    for s in (-1, 1): bbox(f'chute-cheek{s}', (.5, .03, .12), (1.5, s * .15, .45), m['rust'], rot=(0, -.45, 0), w=.005)
    # Furnace door: an iron frame, a dark throat and a small hot core, so it glows from inside instead of shining flat.
    wall = 1.21 if era < 3 else 1.31
    bbox('mouth-frame', (.1, .72, .62), (wall, -.45, .68), m['rust'], w=.02)
    box('mouth', (.05, .52, .4), (wall + .03, -.45, .64), m['mouthdark'])
    box('mouth-core', (.02, .26, .16), (wall + .05, -.45, .56), m['furnace'])
    anchor('furnace-glow', (1.5, -.45, .7))
    # Stacks: count = level within the era, spread evenly along the building so each one reads on its own.
    height = {1: 4.6, 2: 6.8, 3: 9.4}[era]; base = {1: .34, 2: .4, 3: .48}[era]
    # The row runs along local y (the ridge): smelters are turned so their hopper (-x) faces the ore belt, which puts
    # local y across the screen of a north-up camera, so every stack stands apart. Along x they would hide each other.
    span = 1.5 if count > 2 else 1.0
    ys = [(-span / 2 + i * span / (count - 1)) if count > 1 else 0 for i in range(count)]
    x = {1: .35, 2: .55, 3: -.6}[era]
    for i, y in enumerate(ys): smelter_stack(f'stack{i}', x, y, base, height, era, m)
    export(f'smelter-{level}')

def drill_head(prefix, x, y, era, m):
    # One rock drill working the bench: a tripod (era I) or a mast (era II-III) with a drill steel into the ore,
    # and an anchor `bit-*` the game turns and hammers (presentation only).
    if era == 1:
        for k, a in enumerate((0, 2.1, 4.2)):
            bbox(f'{prefix}-leg{k}', (.04, .04, .75), (x + math.cos(a) * .16, y + math.sin(a) * .16, .42), m['timber'], rot=(math.sin(a) * .35, -math.cos(a) * .35, 0), w=.005)
        cylinder(f'{prefix}-body', .07, .4, (x, y, .62), m['rust'], 12, rot=(0, .35, 0))
        cylinder(f'{prefix}-hose', .02, .7, (x - .3, y, .45), m['rubber'], 8, rot=(0, 1.2, 0))
    else:
        mast = .95 if era == 2 else 1.25
        bbox(f'{prefix}-mast', (.09, .09, mast), (x, y, .3 + mast / 2), m['machine'], rot=(0, .25, 0), w=.01)
        bbox(f'{prefix}-feed', (.16, .16, .24), (x + .08, y, .3 + mast * .7), m['machine'], rot=(0, .25, 0), w=.01)
        cylinder(f'{prefix}-motor', .07, .2, (x + .14, y, .3 + mast * .92), m['primer'], 12, rot=(0, .25, 0))
    e = anchor(f'bit-{prefix}', (x - .08, y, .28)); return e

def drill(level=1, kind='drill', rock='ironstone'):
    # Copper drills and coal mines are the same plant on their own rock (schist with malachite, coal seams).
    # Drill (3x3 tiles), ART_BIBLE v1.1: a low plant on a benched cut whose dominant line is the diagonal gallery
    # rising from the cut to a hopper over the belt on +x. Era sets the build; the number of drill heads is the
    # level within the era (1-4, 1-4, 1-3). Heads stand in a row along x at the back so each reads on screen.
    reset(); m = materials()
    era, count = era_of(level)
    # The benched cut: dark ironstone ledges and loose blocks; the ore face the drills work.
    bbox('bench-floor', (2.9, 2.9, .14), (0, 0, .07), m[rock], w=.04)
    bbox('ledge-back', (2.9, .6, .38), (0, 1.15, .19), m[rock], w=.06)
    bbox('ledge-west', (.6, 2.3, .26), (-1.15, -.15, .13), m[rock], w=.06)
    heap('loose-ore', (-.5, -1.0), .45, .22, m[rock], 11)
    xs = [(-1.0 + i * 1.6 / (count - 1)) if count > 1 else -.3 for i in range(count)]
    for i, x in enumerate(xs): drill_head(f'head{i}', x, .75, era, m)
    # The gallery: from a loading point low on -x up to the head over the belt on +x.
    rise = {1: .9, 2: 1.25, 3: 1.6}[era]; run = 2.6; slope = math.atan2(rise, run)
    if era == 1:
        bbox('chute-trough', (run * 1.02, .34, .06), (0, -.35, .35 + rise / 2), m['timber'], rot=(0, -slope, 0), w=.01)
        for s in (-1, 1): bbox(f'chute-side{s}', (run * 1.02, .03, .14), (0, -.35 + s * .17, .4 + rise / 2), m['timber'], rot=(0, -slope, 0), w=.005)
        for k in range(4):
            x = -1.0 + k * .75; h = .35 + rise * (x + 1.3) / run
            for s in (-1, 1): bbox(f'trestle{k}{s}', (.07, .07, h), (x, -.35 + s * .16, h / 2), m['timber'], w=.005)
        heap('ore-wagon-load', (-1.0, -.35), .25, .15, m[rock], 13)
        bbox('wagon', (.55, .4, .22), (-1.0, -.35, .2), m['rust'], w=.01)
    else:
        mat = m['machine'] if era == 2 else m['cast']
        if era == 2:
            # Steel carriage with a jaw crusher and flywheels at the foot of the gallery.
            bbox('carriage', (1.0, .8, .25), (-.95, -.35, .3), m['machine'], w=.02)
            for sx in (-1, 1):
                for sy in (-1, 1): cylinder(f'wheel{sx}{sy}', .11, .06, (-.95 + sx * .35, -.35 + sy * .42, .14), m['steel'], 14, rot=(math.pi / 2, 0, 0))
            bbox('crusher', (.6, .55, .5), (-.95, -.35, .68), m['primer'], w=.02)
            for s in (-1, 1): cylinder(f'flywheel{s}', .26, .05, (-.95, -.35 + s * .32, .7), m['steel'], 20, rot=(math.pi / 2, 0, 0))
            anchor('flywheel', (-.95, -.35, .7))
        else:
            bbox('pad', (2.9, 1.2, .2), (0, -.65, .2), m['cast'], w=.02)
            bbox('crusher-house', (1.0, 1.0, 1.0), (-.95, -.6, .8), m['cast'], w=.02)
            roof('crusher-roof', 1.0, 1.0, 1.3, .3, m['tin'], m['steel'], .08)
            box('crusher-window', (.02, .5, .25), (-.44, -.6, .95), m['lit'])
        # Inclined gallery: lattice (era II) or a covered, clad tube (era III) up to a head over the belt.
        if era == 2:
            for s in (-1, 1): bbox(f'gallery-chord{s}', (run, .05, .08), (.15, -.35 + s * .2, .45 + rise / 2), m['machine'], rot=(0, -slope, 0), w=.01)
            for k in range(7):
                x = -1.05 + k * .4; z = .45 + rise * (x + 1.15) / run
                box(f'gallery-strut{k}', (.04, .42, .04), (x, -.35, z), m['machine'])
                box(f'gallery-leg{k}', (.05, .05, z), (x, -.35, z / 2), m['machine']) if k % 2 == 0 else None
            bbox('gallery-belt', (run, .3, .02), (.15, -.35, .5 + rise / 2), m['rubber'], rot=(0, -slope, 0), w=.005)
        else:
            bbox('gallery', (run * .9, .5, .45), (.25, -.6, .9 + rise / 2), m['tin'], rot=(0, -slope, 0), w=.02)
            for k in range(3):
                x = -.6 + k * .85; z = .9 + rise * (x + 1.0) / run
                bbox(f'gallery-pier{k}', (.14, .14, z), (x, -.6, z / 2), m['cast'], w=.01)
        bbox('head-house', (.5, .5, .45), (1.2, -.35 if era == 2 else -.6, .45 + rise + .1), mat, w=.02)
    # Head bin and discharge chute over the belt tile on +x (the belt side).
    bbox('bin', (.45, .5, .35), (1.3, 0, .75), m['rust'] if era == 1 else m['machine'], w=.02)
    bbox('discharge', (.45, .3, .06), (1.55, 0, .5), m['rust'], rot=(0, .5, 0), w=.01)
    for s in (-1, 1): bbox(f'discharge-cheek{s}', (.45, .03, .12), (1.55, s * .15, .55), m['rust'], rot=(0, .5, 0), w=.005)
    anchor('dust', (1.55, 0, .45))
    export(f'{kind}-{level}')

def along_x(build):
    # Run `build` (which lays a roof with its ridge along y) and turn what it made 90 degrees about z, so the ridge
    # runs along x: the long eaves then face the game camera, which looks north from the south.
    before = set(bpy.data.objects); build()
    for o in set(bpy.data.objects) - before:
        x, y = o.location.x, o.location.y; o.location.x, o.location.y = -y, x; o.rotation_euler.z += math.pi / 2
    # Turn the roof covering's texture with it (swap U and V), so corrugations run down the slope, not along the ridge.
    for o in set(bpy.data.objects) - before:
        if o.type == 'MESH' and '-' not in o.name:
            for d in o.data.uv_layers.active.data: d.uv = (d.uv.y, d.uv.x)

def spaced(count, span):
    # Centres of `count` equal bays across `span`, so each counted element stands apart on screen.
    return [-span / 2 + (i + .5) * span / count for i in range(count)]

def log_walls(prefix, length, depth, z0, height, mat, log=.15):
    # Tarred log walls: courses of round logs with the ends running past the corners, side walls offset half a log.
    n = max(3, round(height / log)); step = height / n
    bbox(f'{prefix}-core', (length - .08, depth - .08, height), (0, 0, z0 + height / 2), mat, w=.01)
    for k in range(n):
        z = z0 + (k + .5) * step
        for s in (-1, 1):
            cylinder(f'{prefix}-x{s}{k}', step * .55, length + .26, (0, s * depth / 2, z), mat, 10, rot=(0, math.pi / 2, 0))
            if k < n - 1: cylinder(f'{prefix}-y{s}{k}', step * .55, depth + .26, (s * length / 2, 0, z + step / 2), mat, 10, rot=(math.pi / 2, 0, 0))

def sliding_door(prefix, x, y, w, h, z0, panel, brace, track):
    # A planked sliding door on a top track, Z-braced, slightly proud of the wall.
    bbox(f'{prefix}', (w, .05, h), (x, y - .03, z0 + h / 2), panel, w=.01)
    box(f'{prefix}-track', (w * 1.7, .04, .05), (x + w * .3, y - .05, z0 + h + .05), track)
    for k, f in enumerate((.12, .88)): bbox(f'{prefix}-rail{k}', (w * .96, .04, .07), (x, y - .07, z0 + h * f), brace, w=.008)
    bbox(f'{prefix}-brace', (.06, .04, math.hypot(w * .9, h * .76)), (x, y - .07, z0 + h / 2), brace, rot=(0, math.atan2(w * .9, h * .76), 0), w=.008)
    for sx in (-1, 1): bbox(f'{prefix}-stile{sx}', (.06, .04, h), (x + sx * (w / 2 - .03), y - .07, z0 + h / 2), brace, w=.008)

def warehouse(level=1):
    # Warehouse (5x5 tiles = 15 m), ART_BIBLE v1.1: the dominant line is horizontal, a long gable along x with its
    # eaves to the camera. Era sets the build; the count is the level within the era (1-4, 1-4, 1-3): sliding doors
    # (era I), roof lanterns on the ridge (era II), travelling rail cranes over the loading yard (era III).
    # Plates arrive by the intake on the -x wall, where the plate belt ends.
    reset(); m = materials()
    era, count = era_of(level)
    if era == 1:
        # c. 1905: a tarred log store on a fieldstone plinth under rusted corrugated iron, silvered-pine sliding doors.
        L, D, wall, z0 = 4.0, 3.0, 1.25, .28
        plinth('plinth', L + .2, D + .2, z0, m['stone'])
        log_walls('logs', L, D, z0, wall, m['tar'])
        along_x(lambda: roof('roof', D, L, z0 + wall, .95, m['rusttin'], m['tar'], .25, m['tar']))
        w = min(.85, L / count - .22)
        for i, x in enumerate(spaced(count, L)):
            sliding_door(f'door{i}', x, -D / 2 - .08, w, .95, z0, m['pine'], m['pine'], m['blackiron'])
            bbox(f'ramp{i}', (w + .12, .55, .06), (x, -D / 2 - .33, .15), m['timber'], rot=(.5, 0, 0), w=.01)
        # Intake on -x: a timber chute and hatch where the plate belt ends.
        bbox('intake-hatch', (.06, .6, .5), (-L / 2 - .1, 0, z0 + .45), m['pine'], w=.01)
        bbox('intake-chute', (.6, .44, .05), (-L / 2 - .38, 0, .4), m['pine'], rot=(0, -.35, 0), w=.01)
        for s in (-1, 1): bbox(f'intake-cheek{s}', (.6, .03, .12), (-L / 2 - .38, s * .22, .45), m['pine'], rot=(0, -.35, 0), w=.005)
        cylinder('tar-barrel', .16, .42, (L / 2 + .25, -D / 2 + .3, .21), m['tar'], 16)
        heap('firewood', (L / 2 + .2, D / 2 - .4), .35, .25, m['timber'], 7)
    elif era == 2:
        # c. 1925: a Falu-red board-and-batten hall on granite, weathered zinc roof, roof lanterns along the ridge,
        # two big loading doors on a concrete ramp.
        L, D, wall, z0, rise = 4.5, 3.3, 1.75, .32, 1.15
        plinth('plinth', L + .2, D + .2, z0, m['stone'])
        clad('hall', L, D, z0, wall, m['red'], m['redboard'])
        along_x(lambda: roof('roof', D, L, z0 + wall, rise, m['tin'], m['oldtrim'], .22, m['redboard']))
        ridge = z0 + wall + rise
        for i, x in enumerate(spaced(count, L - .6)):
            bbox(f'lantern{i}', (.48, .56, .42), (x, 0, ridge + .14), m['redboard'], w=.01)
            for s in (-1, 1):
                for k in range(3): box(f'lantern{i}-louvre{s}{k}', (.38, .03, .05), (x, s * .29, ridge + .05 + k * .1), m['oldtrim'])
            gable_roof(f'lantern{i}-cap', .48, .56, ridge + .35, .2, m['tin'], .07)
        for i, x in enumerate((-1.2, 1.2)):
            sliding_door(f'door{i}', x, -D / 2 - .04, 1.05, 1.4, z0, m['redboard'], m['oldtrim'], m['blackiron'])
        window('wmid', (0, -D / 2 - .02, z0 + 1.0), 'y', .5, .55, m['lit'], m['oldtrim'])
        for i, x in enumerate((-1.4, 0, 1.4)): window(f'wb{i}', (x, D / 2 + .02, z0 + 1.0), 'y', .5, .55, m['glass'], m['oldtrim'])
        for i, y in enumerate((-.8, .8)): window(f'ws{i}', (L / 2 + .02, y, z0 + 1.0), 'x', .5, .55, m['glass'], m['oldtrim'])
        bbox('ramp', (L - .2, .7, .3), (0, -D / 2 - .4, .15), m['concrete'], w=.03)
        # Intake on -x: a steel hatch and a short roller table from the plate belt.
        bbox('intake-hatch', (.08, .7, .6), (-L / 2 - .06, 0, z0 + .55), m['steel'], w=.01)
        bbox('intake-table', (.55, .5, .06), (-L / 2 - .32, 0, .42), m['steel'], w=.01)
        for k in range(4): cylinder(f'intake-roller{k}', .03, .46, (-L / 2 - .1 - k * .13, 0, .47), m['steel'], 8, rot=(math.pi / 2, 0, 0))
    else:
        # c. 1945: a cast-concrete store with pilasters and a glazing band under fibre cement, a covered loading dock,
        # and red-lead travelling cranes on runways over the yard in front.
        L, D, wall, yc = 4.7, 3.0, 2.3, .35
        front = yc - D / 2
        bbox('pad', (4.95, 4.95, .12), (0, 0, .06), m['cast2'], w=.02)
        bbox('hall', (L, D, wall), (0, yc, .12 + wall / 2), m['cast2'], w=.02)
        top = .12 + wall
        for i in range(7):
            x = -L / 2 + i * L / 6
            for s, y in ((-1, front), (1, yc + D / 2)): bbox(f'pilaster{i}{s}', (.16, .1, wall), (x, y + s * .05, .12 + wall / 2), m['cast2'], w=.01)
        box('glazing', (L - .3, .02, .32), (0, front - .02, top - .42), m['lit'])
        for k in range(16): box(f'mullion{k}', (.03, .03, .34), (-L / 2 + .15 + k * (L - .3) / 15, front - .04, top - .42), m['blackiron'])
        bbox('parapet', (L + .06, D + .06, .14), (0, yc, top + .07), m['cast2'], w=.01)
        along_x(lambda: gable_roof('roof', D - .1, L - .1, top + .05, .3, m['fibre'], .02))
        bpy.data.objects['roof'].location.y += yc
        bbox('dock', (L, .9, .32), (0, front - .45, .16), m['cast2'], w=.02)
        bbox('canopy', (L + .1, .62, .06), (0, front - .3, 1.28), m['fibre'], rot=(-.08, 0, 0), w=.01)
        for i, x in enumerate((-L / 4, L / 4)):
            bbox(f'shutter{i}', (.7, .05, .95), (x, front - .03, .32 + .475), m['steel'], w=.01)
            for k in range(8): box(f'shutter{i}-rib{k}', (.68, .02, .02), (x, front - .06, .38 + k * .11), m['blackiron'])
        bbox('side-door', (.32, .05, .6), (-L / 12, front - .03, .32 + .3), m['tar'], w=.01)
        # Crane runways: one beam on brackets off the wall, one on columns at the front edge.
        runway, ry = 1.7, -2.3
        box('runway-wall', (L, .1, .12), (0, front - .12, runway), m['blackiron'])
        box('runway-front', (L, .1, .12), (0, ry, runway), m['blackiron'])
        for i, x in enumerate((-L / 2 + .1, 0, L / 2 - .1)):
            bbox(f'column{i}', (.09, .09, runway), (x, ry, runway / 2), m['blackiron'], w=.01)
            box(f'bracket{i}', (.08, .2, .08), (x, front - .07, runway - .1), m['blackiron'])
        xs = {1: [0], 2: [-1.0, 1.0], 3: [-1.5, 0, 1.5]}[count]
        for i, x in enumerate(xs):
            span = front - .12 - ry
            for s in (-1, 1): bbox(f'crane{i}-girder{s}', (.12, span + .14, .3), (x + s * .12, (front - .12 + ry) / 2, runway + .2), m['primer'], w=.015)
            for s in (-1, 1): box(f'crane{i}-truck{s}', (.32, .14, .12), (x, ry if s < 0 else front - .12, runway + .06), m['primer'])
            bbox(f'crane{i}-trolley', (.42, .3, .18), (x, ry + .35, runway + .43), m['machine'], w=.01)
            cylinder(f'crane{i}-rope', .015, .75, (x, ry + .35, runway - .02), m['steel'], 6)
            bbox(f'crane{i}-load', (.5, .32, .14), (x, ry + .35, runway - .47), m['plate'], w=.01)
        # Intake on -x: a concrete conveyor house where the plate belt ends.
        bbox('intake-house', (.3, .7, .6), (-L / 2 - .1, 0, .12 + .3), m['cast2'], w=.02)
        bbox('intake-hatch', (.04, .5, .4), (-L / 2 - .26, 0, .4), m['steel'], w=.01)
    export(f'warehouse-{level}')

def tooth(name, length, y0, y1, base, h, cover, glass, ends):
    # One bay of a north-light (sawtooth) roof: a covered slope rising northward from y0 to y1 and a glazed face
    # dropping back to the eaves, so daylight comes from the north. Run along x.
    x0, x1 = -length / 2, length / 2
    verts = [(x0, y0, base), (x1, y0, base), (x1, y1, base + h), (x0, y1, base + h), (x0, y1, base), (x1, y1, base)]
    faces = [(0, 1, 2, 3), (3, 2, 5, 4), (0, 3, 4), (1, 5, 2), (0, 4, 5, 1)]
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.update()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    for mat in (cover, glass, ends): me.materials.append(mat)
    for i, k in enumerate((0, 1, 2, 2, 2)): me.polygons[i].material_index = k
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bm.to_mesh(me); bm.free()
    uv_box(o, 1.6)
    for k in range(1, 4):  # glazing bars on the north face
        box(f'{name}-bar{k}', (.03, .03, h), (x0 + k * length / 4, y1 + .015, base + h / 2), ends)
    bbox(f'{name}-ridge', (length + .04, .06, .06), (0, y1, base + h), ends, w=.01)
    return o

def assembler(level=1):
    # Assembler (3x3 tiles), the machine shop: its unique silhouette is the north-light sawtooth roof (owner, 29 Nov 2026:
    # miners, smelters, warehouses and assemblers must be told apart without clicking). Level = era + count of roof
    # bays (1-4, 1-4, 1-3), stacked front to back so the teeth read as a row of steps from the camera. Plates come in
    # by the intake on -y (the plate belt); a line-shaft flywheel and crates of finished gears stand on +x.
    reset(); m = materials()
    era, count = era_of(level)
    L, D = 2.7, 2.5
    if era == 1:
        z0, wall = .25, 1.0
        plinth('plinth', L + .1, D + .1, z0, m['stone'])
        clad('hall', L, D, z0, wall, m['tar'], m['pine'])
        cover, ends = m['rusttin'], m['tar']
    elif era == 2:
        z0, wall = .3, 1.3
        plinth('plinth', L + .1, D + .1, z0, m['stone'])
        bbox('hall', (L, D, wall), (0, 0, z0 + wall / 2), m['brick'], w=.02)
        for i in range(5):
            for s in (-1, 1): bbox(f'pilaster{i}{s}', (.14, .08, wall), (-L / 2 + i * L / 4, s * (D / 2 + .03), z0 + wall / 2), m['brick'], w=.01)
        cover, ends = m['tin'], m['brick']
    else:
        z0, wall = .12, 1.6
        bbox('pad', (2.95, 2.95, z0), (0, 0, z0 / 2), m['cast2'], w=.02)
        bbox('hall', (L, D, wall), (0, 0, z0 + wall / 2), m['cast2'], w=.02)
        box('glazing', (L - .3, .02, .3), (0, -D / 2 - .02, z0 + wall - .4), m['lit'])
        for k in range(10): box(f'mullion{k}', (.03, .03, .32), (-L / 2 + .15 + k * (L - .3) / 9, -D / 2 - .04, z0 + wall - .4), m['blackiron'])
        cover, ends = m['fibre'], m['cast2']
    top = z0 + wall
    bay = D / count; h = min(.6, .85 * bay)
    for i in range(count): tooth(f'tooth{i}', L + .1, -D / 2 + i * bay, -D / 2 + (i + 1) * bay, top, h, cover, m['glass'], ends)
    # Front: a lit workshop window and the plate intake from the belt; side door.
    if era < 3: window('wfront', (-.75, -D / 2 - .02, z0 + wall * .55), 'y', .5, min(.5, wall * .45), m['lit'], m['oldtrim'])
    bbox('intake-hatch', (.6, .08, .5), (.55, -D / 2 - .05, z0 + .3), m['steel'], w=.01)
    bbox('intake-table', (.5, .5, .06), (.55, -D / 2 - .3, .38), m['steel'], w=.01)
    for k in range(4): cylinder(f'intake-roller{k}', .03, .46, (.55, -D / 2 - .1 - k * .12, .43), m['steel'], 8, rot=(0, math.pi / 2, 0))
    bbox('door', (.06, .5, .8), (-L / 2 - .03, .5, z0 + .4), m['tar'] if era < 3 else m['steel'], w=.01)
    # The line shaft that drives the machine tools inside: a belt-driven flywheel on the +x wall.
    cylinder('flywheel', .32, .07, (L / 2 + .12, -.3, z0 + .55), m['blackiron'], 24, rot=(0, math.pi / 2, 0))
    cylinder('shaft', .04, .3, (L / 2 + .05, -.3, z0 + .55), m['steel'], 10, rot=(0, math.pi / 2, 0))
    bbox('shaft-bearing', (.12, .16, .5), (L / 2 + .04, -.3, z0 + .28), m['blackiron'], w=.01)
    # Finished gears: open crates on +x.
    for k, (y, z) in enumerate(((.55, .14), (.95, .14), (.75, .4))):
        bbox(f'crate{k}', (.34, .34, .26), (L / 2 + .25, y, z), m['timber'], w=.015)
        cylinder(f'crate{k}-gear', .12, .05, (L / 2 + .25, y, z + .14), m['steel'], 12)
    export(f'assembler-{level}')

def log_pile(prefix, x, y, m, length=1.0, r=.09):
    # Three barked logs stacked two and one, lying along y toward the saw.
    for k, (dx, dz) in enumerate(((-r, r), (r, r), (0, r * 2.7))):
        cylinder(f'{prefix}-log{k}', r, length, (x + dx, y, dz), m['timber'], 10, rot=(math.pi / 2, 0, 0))
        cylinder(f'{prefix}-end{k}', r * .82, .02, (x + dx, y - length / 2 - .005, dz), m['pine'], 10, rot=(math.pi / 2, 0, 0))

def sawmill(level=1):
    # Sawmill (3x3 tiles): an open saw shed over a carriage and circular saw, a log deck in front and a sawdust heap.
    # Its dominant mark is the open-fronted shed with logs laid toward it. Level = era + count of log piles on the deck
    # (1-4, 1-4, 1-3). Sawn wood leaves by a chute on +x (the outlet); with nothing there it goes to shared storage.
    reset(); m = materials()
    era, count = era_of(level)
    post, cover = (m['tar'], m['rusttin']) if era == 1 else (m['redboard'], m['tin']) if era == 2 else (m['cast2'], m['fibre'])
    if era == 3: bbox('pad', (2.9, 2.9, .1), (0, 0, .05), m['cast2'], w=.02)
    else: plinth('plinth', 2.2, 1.5, .2, m['stone'])
    # The shed: open toward the camera (-y), walls behind and at the ends, a roof on posts.
    h = {1: 1.15, 2: 1.35, 3: 1.5}[era]
    bbox('back-wall', (2.1, .1, h), (0, .7, .2 + h / 2), m['red'] if era == 2 else post, w=.01)
    for s in (-1, 1): bbox(f'end-wall{s}', (.1, 1.4, h), (s * 1.05, 0, .2 + h / 2), m['red'] if era == 2 else post, w=.01)
    for i, x in enumerate((-1.05, 0, 1.05)): bbox(f'post{i}', (.1, .1, h), (x, -.7, .2 + h / 2), post, w=.01)
    along_x(lambda: roof('roof', 1.7, 2.3, .2 + h, .5, cover, m['tar'] if era == 1 else m['oldtrim'], .18))
    # The saw: a carriage on rails with a log on it, and the round blade.
    for s in (-1, 1): box(f'rail{s}', (2.0, .04, .04), (0, -.1 + s * .18, .24), m['blackiron'])
    bbox('carriage', (.7, .4, .1), (-.4, -.1, .3), m['timber'], w=.01)
    cylinder('carriage-log', .11, 1.0, (-.4, -.1, .45), m['timber'], 10, rot=(0, math.pi / 2, 0))
    cylinder('blade', .32, .015, (.35, -.1, .5), m['steel'], 28, rot=(math.pi / 2, 0, 0))
    bbox('saw-frame', (.5, .5, .25), (.35, .15, .32), m['machine'] if era > 1 else m['timber'], w=.01)
    if era >= 2: cylinder('engine-flywheel', .3, .07, (.85, .45, .55), m['blackiron'], 24, rot=(math.pi / 2, 0, 0))
    # Log deck in front: one pile per level within the era.
    for i, x in enumerate(spaced(count, 2.4)): log_pile(f'pile{i}', x, -1.05, m, length=.8)
    heap('sawdust', (1.15, .9), .32, .2, m['pine'], 9)
    # Outlet chute on +x for sawn boards.
    bbox('chute', (.5, .3, .05), (1.3, -.1, .3), m['timber'], rot=(0, .35, 0), w=.01)
    for k in range(3): bbox(f'boards{k}', (.45, .2, .03), (1.0, .35, .25 + k * .04), m['pine'], w=.005)
    export(f'sawmill-{level}')

def era_set(era, m):
    # Walls, trim and roofing per era (ART_BIBLE v1.1): tar and fieldstone, brick and zinc, concrete and fibre cement.
    return {1: (m['tar'], m['stone'], m['rusttin']), 2: (m['brick'], m['stone'], m['tin']), 3: (m['cast2'], m['cast2'], m['fibre'])}[era]

def hall(prefix, width, depth, height, era, m, z0=.25):
    wall, base, cover = era_set(era, m)
    if era == 3: bbox(f'{prefix}-pad', (width + .25, depth + .25, z0), (0, 0, z0 / 2), m['cast2'], w=.02)
    else: plinth(f'{prefix}-plinth', width + .15, depth + .15, z0, base)
    bbox(f'{prefix}-walls', (width, depth, height), (0, 0, z0 + height / 2), wall, w=.02)
    return z0 + height, cover

def foundry(level=1):
    # Steel foundry (3x3): a hall with round converters standing beside it and one tall stack. Its marks are the
    # converters' fat round vessels (smelters have square stacks in a row). Level = era + count of converters.
    reset(); m = materials(); era, count = era_of(level)
    top, cover = hall('hall', 2.0, 2.2, {1: 1.2, 2: 1.5, 3: 1.8}[era], era, m)
    along_x(lambda: roof('roof', 2.2, 2.0, top, .5, cover, m['blackiron'], .15))
    for i, y in enumerate(spaced(count, 2.2)):
        cylinder(f'converter{i}', .3, .7, (1.25, y, .75), m['blackiron'], 18, rot=(0, .35, 0))
        cylinder(f'converter{i}-lip', .2, .12, (1.37, y, 1.12), m['rust'], 14, rot=(0, .35, 0))
        cylinder(f'converter{i}-trunnion', .06, .7, (1.25, y, .75), m['primer'], 10, rot=(math.pi / 2, 0, 0))
        box(f'converter{i}-glow', (.18, .18, .02), (1.39, y, 1.19), m['furnace'])
    tapered('stack', .34, .26, {1: 3.2, 2: 4.0, 3: 5.0}[era], (-.6, .6, top - .2), m['brick'] if era < 3 else m['cast2'])
    anchor('smoke-stack', (-.6, .6, top + {1: 3.2, 2: 4.0, 3: 5.0}[era]))
    anchor('furnace-glow', (1.3, 0, 1.2))
    bbox('ingots', (.5, .35, .12), (1.45, -.9, .08), m['steel'], w=.01)
    export(f'foundry-{level}')

def circuitLab(level=1):
    # Circuit assembler (3x3): a low clean workshop with a glazed clerestory along the ridge and copper cable drums
    # outside. Its mark is the long lit clerestory; level = era + count of cable drums.
    reset(); m = materials(); era, count = era_of(level)
    top, cover = hall('hall', 2.6, 2.0, {1: 1.0, 2: 1.2, 3: 1.4}[era], era, m)
    along_x(lambda: roof('roof', 2.0, 2.6, top, .35, cover, m['oldtrim'], .12))
    bbox('clerestory', (2.2, .5, .3), (0, 0, top + .45), m['lit'], w=.01)
    along_x(lambda: gable_roof('clerestory-cap', .7, 2.3, top + .6, .18, cover, .06))
    for i, x in enumerate((-.8, 0, .8)): window(f'w{i}', (x, -1.02, .25 + .55), 'y', .4, .4, m['lit'], m['oldtrim'])
    copper = flat_material('copper-cable', (.55, .27, .14, 1), .35, .9)
    for i, x in enumerate(spaced(count, 2.4)):
        cylinder(f'drum{i}', .2, .22, (x, -1.35, .2), m['timber'], 16, rot=(math.pi / 2, 0, 0))
        cylinder(f'drum{i}-cable', .14, .23, (x, -1.35, .2), copper, 16, rot=(math.pi / 2, 0, 0))
    bbox('outlet', (.4, .3, .05), (1.45, 0, .35), m['steel'], rot=(0, .3, 0), w=.01)
    export(f'circuitLab-{level}')

def componentFactory(level=1):
    # Component factory (5x5): the largest works, a long tall hall with a gantry crane over its loading yard and a row
    # of roof ventilators. Level = era + count of ventilators.
    reset(); m = materials(); era, count = era_of(level)
    top, cover = hall('hall', 4.4, 3.0, {1: 1.6, 2: 2.0, 3: 2.4}[era], era, m)
    along_x(lambda: roof('roof', 3.0, 4.4, top, .7, cover, m['blackiron'], .18))
    for i, x in enumerate(spaced(count, 3.6)):
        cylinder(f'vent{i}', .18, .35, (x, 0, top + .8), m['steel'], 16)
        cylinder(f'vent{i}-cap', .26, .06, (x, 0, top + 1.0), m['blackiron'], 16)
    for i, x in enumerate((-1.6, -.5, .6, 1.6)): window(f'w{i}', (x, -1.52, .3 + .8), 'y', .5, .55, m['lit'] if i % 2 else m['glass'], m['oldtrim'])
    for s in (-1, 1): bbox(f'gantry-leg{s}', (.1, .1, 2.0), (s * 1.9, -2.15, 1.0), m['primer'], w=.01)
    bbox('gantry-beam', (4.0, .14, .18), (0, -2.15, 2.05), m['primer'], w=.01)
    bbox('gantry-trolley', (.35, .3, .2), (.6, -2.15, 1.88), m['machine'], w=.01)
    bbox('crate', (.6, .5, .4), (.6, -2.15, .2), m['timber'], w=.015)
    export(f'componentFactory-{level}')

def generator(level=1, kind='generator'):
    # Generators (3x3): a boiler house with an engine and flywheel; the wood generator has a log stack, the coal
    # generator a coal heap and a taller chimney. Level = era + count of boilers along the side.
    reset(); m = materials(); era, count = era_of(level)
    top, cover = hall('house', 2.2, 1.8, {1: 1.1, 2: 1.35, 3: 1.6}[era], era, m)
    along_x(lambda: roof('roof', 1.8, 2.2, top, .45, cover, m['blackiron'], .14))
    stack = {1: 2.6, 2: 3.4, 3: 4.2}[era] * (1.25 if kind == 'coalGenerator' else 1)
    tapered('chimney', .3, .22, stack, (.7, .5, top - .2), m['brick'] if era < 3 else m['cast2'])
    anchor('smoke-chimney', (.7, .5, top + stack))
    for i, x in enumerate(spaced(count, 1.9)):
        cylinder(f'boiler{i}', .22, .9, (x, -1.25, .5), m['blackiron'] if era < 3 else m['steel'], 16, rot=(math.pi / 2, 0, 0))
        cylinder(f'boiler{i}-band', .23, .05, (x, -1.25, .5), m['primer'], 16, rot=(math.pi / 2, 0, 0))
    cylinder('flywheel', .42, .08, (-1.3, 0, .7), m['blackiron'], 28, rot=(0, math.pi / 2, 0))
    if kind == 'coalGenerator': heap('coal', (-1.2, 1.1), .45, .3, m['coal'], 4)
    else:
        for k in range(4): cylinder(f'log{k}', .08, .7, (-1.2 + (k % 2) * .17, 1.1, .1 + (k // 2) * .15), m['timber'], 8, rot=(math.pi / 2, 0, 0))
    export(f'{kind}-{level}')

def splitter(level=1):
    # Splitter (1x1): a steel diverter box over the belt with a turning paddle and three mouths (front, left, right).
    reset(); m = materials(); era, count = era_of(level)
    bbox('base', (.8, .8, .2), (0, 0, .1), m['cast2'] if era == 3 else m['steel'], w=.02)
    bbox('box', (.6, .6, .35), (0, 0, .38), m['machine'] if era > 1 else m['timber'], w=.02)
    cylinder('paddle-hub', .1, .12, (0, 0, .62), m['primer'], 12)
    for d, (dx, dy) in enumerate(((1, 0), (0, 1), (0, -1))): bbox(f'mouth{d}', (.12 if dx else .3, .3 if dx else .12, .2), (dx * .36, dy * .36, .3), m['blackiron'], w=.01)
    export(f'splitter-{level}')

def emplacement(prefix, era, m):
    # A ring of sandbags (era I), a brick parapet (II) or a concrete pit (III) around a 1x1 gun.
    mat = m['pine'] if era == 1 else m['brick'] if era == 2 else m['castgrey']  # weathered grey (detail guide #9A968C)
    for k in range(8):
        a = k * math.tau / 8
        bbox(f'{prefix}{k}', (.3, .18, .2), (.38 * math.cos(a), .38 * math.sin(a), .1), mat, rot=(0, 0, a + math.pi / 2), w=.03)

def turret(level=1, kind='turret'):
    # Turrets (1x1), barrels along +x (the game turns the model toward its target). Sentry: a light gun on a pivot;
    # gun turret: a shielded heavier gun; mortar: a squat steep tube; pulse turret: a coil mast with a dish.
    reset(); m = materials(); era, count = era_of(level)
    emplacement('ring', era, m)
    cylinder('pivot', .18, .25, (0, 0, .3), m['blackiron'], 16)
    if kind == 'turret':
        bbox('body', (.35, .22, .18), (.05, 0, .5), m['machine'], w=.01)
        cylinder('barrel', .035, .55, (.4, 0, .52), m['blackiron'], 10, rot=(0, math.pi / 2, 0))
    elif kind == 'gunTurret':
        bbox('shield', (.08, .45, .35), (.2, 0, .55), m['primer'], w=.01)
        bbox('body', (.4, .28, .22), (0, 0, .5), m['machine'], w=.01)
        for s in (-1, 1): cylinder(f'barrel{s}', .04, .65, (.5, s * .07, .55), m['blackiron'], 10, rot=(0, math.pi / 2, 0))
        bbox('ammo', (.2, .15, .12), (-.2, .2, .45), m['timber'], w=.01)
    elif kind == 'mortar':
        cylinder('tube', .13, .7, (.12, 0, .6), m['blackiron'], 16, rot=(0, .7, 0))
        cylinder('tube-band', .145, .06, (.18, 0, .7), m['primer'], 16, rot=(0, .7, 0))
        bbox('baseplate', (.5, .5, .06), (0, 0, .32), m['steel'], w=.01)
        for k in range(3): cylinder(f'shell{k}', .05, .2, (-.25, -.2 + k * .12, .42), m['timber'], 10)  # cased rounds (detail guide: dark casing, zinc caps)
    else:
        cylinder('mast', .06, .7, (0, 0, .7), m['steel'], 10)
        for k in range(4): cylinder(f'coil{k}', .14, .05, (0, 0, .55 + k * .1), m['copperwire'], 18)
        bpy.ops.mesh.primitive_uv_sphere_add(radius=.22, location=(.22, 0, 1.0), segments=16, ring_count=8)
        o = bpy.context.object; o.scale = (.35, 1, 1); uv_box(o); o.data.materials.append(m['steel'])
        cylinder('emitter', .05, .3, (.4, 0, 1.0), m['lit'], 10, rot=(0, math.pi / 2, 0))
    for k in range(min(count, 4)): box(f'mark{k}', (.05, .02, .05), (-.12 + k * .08, -.15, .62), m['primer'])  # stencilled tally on the body
    turret_details(kind, era, m)
    export(f'{kind}-{level}')

# ---------- turret detail pass (owner, 30 Nov 2026) ----------
# From docs/design/models/turrets-detail-guide.pdf (ChatGPT over the Blender renders in docs/design/models/
# turrets-blender, matched to ART_BIBLE): small fittings and wear added to every turret without changing its form.
# Positions follow the guide's camera (three-quarter view from the south-east; "front" = nearest the camera, which
# looks along azimuth -55 degrees): ring block 7 is front-centre, 6 left-front, 0 right-front, 5 left-rear, 1 right-rear.
RING_R, RING_OUT, BLOCK_H = .38, .47, .2

def detail_materials(m):
    # Wear colours from the guide's palette (flat: they are small, and the game keeps GLB colours it does not know).
    return {
        'lichen': flat_material('lichen', (0.07, 0.09, 0.035, 1), .95),          # #5E6A3C, in shade
        'salt': flat_material('salt-crust', (0.2, 0.21, 0.2, 1), .9),            # #8C908E, dry and chalky
        'oil': flat_material('oil-residue', (0.023, 0.019, 0.016, 1), .08),      # #2A2622, wet gloss
        'mud': flat_material('peat-mud', (0.042, 0.03, 0.022, 1), .9),           # #3A3128
        'verdigris': flat_material('verdigris-seam', (0.04, 0.09, 0.06, 1), .7),  # #4E7A68, in the shaded gaps
        'zinc': m['plate'], 'rust': flat_material('rusted-sheet', (0.15, 0.075, 0.045, 1), .7, .2), 'tar': m['tar'], 'rustflat': flat_material('rust-run', (0.15, 0.06, 0.03, 1), .7), 'iron': m['blackiron'], 'paint': m['machine'], 'primer': m['primer'],
    }

def on_block(k, name, width, height, z, mat, out=.004, along=0.):
    # A plate on ring block k's outer face: `width` along the ring, `height` up the face, centred at height z.
    a = k * math.tau / 8; r = RING_OUT + out / 2
    return box(name, (width, out, height), (r * math.cos(a) - math.sin(a) * along, r * math.sin(a) + math.cos(a) * along, z), mat, rot=(0, 0, a + math.pi / 2))

def on_crown(k, name, width, depth, mat, along=0., lift=.004):
    a = k * math.tau / 8
    return box(name, (width, depth, lift), (RING_R * math.cos(a) - math.sin(a) * along, RING_R * math.sin(a) + math.cos(a) * along, BLOCK_H + lift / 2), mat, rot=(0, 0, a + math.pi / 2))

def stud(name, at, r, mat, axis='y', h=.008):
    # A bolt or rivet head facing along an axis; 'r' faces outward from the turret's centre.
    rot = (math.pi / 2, 0, math.atan2(at[1], at[0]) + math.pi / 2) if axis == 'r' else {'x': (0, math.pi / 2, 0), 'y': (math.pi / 2, 0, 0), 'z': (0, 0, 0)}[axis]
    return cylinder(name, r, h, at, mat, 8, rot=rot)

def strap(k, name, mat, width=.05, along=0.):
    # A band over the block's crown and down its outer face.
    on_crown(k, f'{name}-crown', width, .19, mat, along)
    on_block(k, f'{name}-face', width, BLOCK_H, BLOCK_H / 2, mat, .006, along)

def ring_wear(era, d, front_band=True):
    # Era I timber blocks: iron binding straps with spike heads, lichen at the foot, a tar and salt band.
    # Era II brick: zinc repair straps, a salt run, dark contact courses. Era III concrete: a bolted repair plate,
    # casting recess pairs, lifting loops and a tide mark.
    if era == 1:
        for k in (6, 7):
            strap(k, f'bind{k}', d['iron'])
            for i, z in enumerate((.15, .08)): stud(f'spike{k}{i}', block_point(k, .009, z), .011, d['iron'], 'r')
        lichen(6, .07, .045, d); lichen(7, -.08, .04, d)
        if front_band:
            for k in (6, 7): on_block(k, f'tarband{k}', .28, .02, .012, d['tar'], .002)
    elif era == 2:
        for k in (6, 0): strap(k, f'zinc{k}', d['zinc'], .045)
        for i, (dx, h) in enumerate(((.05, .1), (.065, .07), (.08, .05))): on_block(7, f'saltrun{i}', .006, h, .19 - h / 2, d['salt'], .002, dx)
        for k in (6, 7): on_block(k, f'contact{k}', .29, .035, .018, d['mud'], .002)
    else:
        on_block(7, 'repair', .13, .08, .09, d['rust'], .006, -.05)
        for sx in (-1, 1):
            for sz in (-1, 1): stud(f'repairbolt{sx}{sz}', block_point(7, .012, .09 + sz * .028, -.05 + sx * .05), .008, d['iron'], 'r')
        for k in (6, 7, 0):
            for s in (-1, 1): stud(f'recess{k}{s}', block_point(k, .001, .16, s * .05), .009, d['mud'], 'r', .004)
        for k in (5, 1):
            a = k * math.tau / 8
            bpy.ops.mesh.primitive_torus_add(major_radius=.025, minor_radius=.006, location=(RING_R * math.cos(a), RING_R * math.sin(a), BLOCK_H + .015), rotation=(math.pi / 2, 0, a))
            o = bpy.context.object; o.name = f'loop{k}'; uv_box(o); o.data.materials.append(d['rust'])
        for k in (6, 7): on_block(k, f'tide{k}', .29, .026, .014, d['mud'], .002)

def block_point(k, out, z, along=0.):
    a = k * math.tau / 8; r = RING_OUT + out
    return (r * math.cos(a) - math.sin(a) * along, r * math.sin(a) + math.cos(a) * along, z)

def pedestal_fitting(name, w, h, z, mat, a=-55):
    # A cover on the pivot pedestal's face toward the camera (radius .18).
    t = math.radians(a)
    return box(name, (w, .012, h), (.185 * math.cos(t), .185 * math.sin(t), z), mat, rot=(0, 0, t + math.pi / 2))

def turret_details(kind, era, m):
    d = detail_materials(m)
    paint = d['iron'] if era == 1 else d['paint']
    ring_wear(era, d)
    if kind == 'turret': sentry_details(era, d, paint)
    elif kind == 'gunTurret': gun_details(era, d, paint)
    elif kind == 'mortar': mortar_details(era, d, paint)
    else: pulse_details(era, d, paint)

def sentry_details(era, d, paint):
    # Head: body box x -.125..225, y -.11..11, z .41..59; barrel root on the +x face at z .52.
    box('lid', (.19, .12, .012), (.05, 0, .596), paint)
    for s in (-1, 1): stud(f'hinge{s}', (.05 + s * .06, .058, .604), .011, d['iron'], 'x', .028)
    box('pull', (.032, .012, .012), (.05, -.055, .608), d['iron'])
    if era < 3:
        box('lapstrip', (.32 if era == 1 else .33, .006, .026), (.05, -.114, .465), paint if era == 2 else d['iron'])
        n = 4 if era == 1 else 5
        for i in range(n): stud(f'rivet{i}', (.05 - .13 + i * .26 / (n - 1), -.118, .465), .009, d['iron'])
        if era == 1:
            for i in range(4): box(f'drip{i}', (.004, .002, .03 + (i % 2) * .015), (.05 - .13 + i * .26 / 3, -.1155, .44 - (i % 2) * .008), d['rustflat'])
        else:
            for s in (-1, 1): box(f'chip{s}', (.022, .003, .014), (.05 + s * .15, -.112, .58), d['primer'])
    else:
        box('caseseam', (.34, .006, .012), (.05, -.114, .5), d['iron'])
        for i in range(5): stud(f'bolt{i}', (.05 - .14 + i * .07, -.118, .565), .008, d['iron'])
    cylinder('collar', .052, .03, (.24, 0, .52), d['iron'], 12, rot=(0, math.pi / 2, 0))
    pedestal_fitting('grease', .07, .035, .33, d['iron'] if era != 2 else d['paint'])

def gun_details(era, d, paint):
    # Receiver: x -.2..2, y -.14..14, z .39..61; shield x .16..24, y ±.225, z .375..725; barrels y ±.07 at z .55.
    box('door', (.22, .006, .12), (-.05, -.143, .5), paint)
    for s in (-1, 1): stud(f'doorhinge{s}', (-.16, -.147, .5 + s * .035), .01, d['iron'], 'z', .03)
    box('latch', (.045, .008, .012), (.065, -.148, .5), d['iron'])
    lid = (.2, .15, .012) if era < 3 else (.22, .15, .014)
    box('toplid', lid, (-.04, 0, .616), paint)
    if era == 1:
        for s in (-1, 1): stud(f'lidhinge{s}', (-.04 + s * .07, .072, .624), .01, d['iron'], 'x', .026)
    elif era == 2:
        stud('ringpull', (-.04, 0, .624), .016, d['iron'], 'z', .006)
    else:
        for sx in (-1, 1):
            for sy in (-1, 1): stud(f'platebolt{sx}{sy}', (-.04 + sx * .095, sy * .062, .624), .008, d['iron'], 'z')
        box('grab', (.012, .06, .03), (-.04, 0, .635), d['iron'])
    for s in (-1, 1): cylinder(f'barrelcollar{s}', .05, .028, (.255, s * .07, .55), d['rust'] if era == 2 else d['iron'], 12, rot=(0, math.pi / 2, 0))
    box('shieldfoot', (.012, .38, .03), (.245, 0, .395), d['iron'])
    for i in range(5):
        for s in (-1, 1): stud(f'shieldrivet{s}{i}', (.243, s * .205, .41 + i * .075), .009, d['iron'], 'x')
    for i in range(1, 4): stud(f'shieldtop{i}', (.243, -.2 + i * .1, .705), .009, d['iron'], 'x')
    band_z = .2 if era == 1 else .33
    cylinder('pedestalband', .188, .04 if era == 1 else .024, (0, 0, band_z), d['iron'], 24)
    for i in range(8):
        a = math.radians(-120 + i * 18)
        stud(f'bandrivet{i}', (.19 * math.cos(a), .19 * math.sin(a), band_z), .008, d['iron'], 'r')

def mortar_details(era, d, paint):
    # Tube: radius .13, centre (.12, 0, .6), axis (sin .7, 0, cos .7); deck .5 x .5, top at z .35; shells at x -.25.
    ax = (math.sin(.7), 0, math.cos(.7))
    def along(t, off=(0, 0, 0)): return (.12 + ax[0] * t + off[0], off[1], .6 + ax[2] * t + off[2])
    hollow_tube(along(.35), ax)
    # Rivets around the upper band (centre (.18, 0, .7)).
    for i in range(6):
        a = i * math.tau / 6
        u = (math.cos(.7) * math.cos(a), math.sin(a), -math.sin(.7) * math.cos(a))  # perpendicular to the tube axis
        stud(f'bandrivet{i}', (.18 + u[0] * .148, u[1] * .148, .7 + u[2] * .148), .011, d['rust'], 'z', .01)
    cylinder('inspect', .03, .01, along(-.17, (0, -.132, 0)), paint, 12, rot=(math.pi / 2, 0, 0))
    box('keeper', (.006, .045, .008), along(-.17, (0, -.138, 0)), d['iron'])
    for k in range(3):
        cylinder(f'shellcap{k}', .05, .012, (-.25, -.2 + k * .12, .526), d['zinc'], 12)
    box('shellstrap', (.108, .35, .028), (-.25, -.08, .43), d['iron'])
    corners = [(-.23, -.23), (.23, -.23), (.23, .23)]
    for i, (x, y) in enumerate(corners):
        for j in range(2 if era != 2 else 4):
            dx, dy = ((j % 2) * .03 - .015, (j // 2) * .03 - .015) if era == 2 else ((j - .5) * .03, 0)
            stud(f'deckbolt{i}{j}', (x + dx, y + dy, .356), .01, d['iron'], 'z')
    if era == 2:
        for i in range(9): stud(f'edgerivet{i}', (-.2 + i * .05, -.243, .356), .006, d['iron'], 'z')
    if era == 3:
        cylinder('flange', .17, .018, (.0, 0, .357), d['iron'], 24)
    oil = cylinder('oil', .045, .002, (.14, -.17, .352), d['oil'], 16); oil.scale = (1.4, .8, 1)

def hollow_tube(top, ax):
    # The mortar tube was a closed cylinder, and a soot disc on its end read as a lid: bore it out, soot inside.
    tube = bpy.data.objects.get('tube')
    if tube is None: return
    depth = .3; c = (top[0] - ax[0] * depth / 2 + ax[0] * .02, top[1], top[2] - ax[2] * depth / 2 + ax[2] * .02)
    bpy.ops.mesh.primitive_cylinder_add(radius=.105, depth=depth, location=c, vertices=24, rotation=(0, .7, 0)); cutter = bpy.context.object
    mod = tube.modifiers.new('bore', 'BOOLEAN'); mod.operation = 'DIFFERENCE'; mod.object = cutter
    bpy.context.view_layer.objects.active = tube; bpy.ops.object.modifier_apply(modifier='bore')
    bpy.data.objects.remove(cutter, do_unlink=True); uv_box(tube)
    cylinder('bore-soot', .104, .006, (top[0] - ax[0] * .26, top[1], top[2] - ax[2] * .26), m_soot(), 20, rot=(0, .7, 0))

def lichen(k, along, size, d):
    # A few small, flattened growths low on a timber block's face, not a square sticker.
    import random; random.seed(k * 7 + 1)
    for i in range(5):
        a = k * math.tau / 8; t = along + random.uniform(-size, size) * .5; z = .03 + random.uniform(0, size * .7)
        r = RING_OUT + .002
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=random.uniform(.008, .015), location=(r * math.cos(a) - math.sin(a) * t, r * math.sin(a) + math.cos(a) * t, z))
        o = bpy.context.object; o.name = f'lichen{k}{i}'; o.rotation_euler = (0, 0, a); o.scale = (.35, 1, 1); o.data.materials.append(d['lichen'])

def m_soot():
    return bpy.data.materials.get('soot') or flat_material('soot', (0.02, 0.018, 0.016, 1), .95)

def pulse_details(era, d, paint):
    # Mast r .06, z .35..1.05; coils r .14 at z .55..85; dish centre (.22, 0, 1.0), thickness .077, radius .22;
    # emitter along +x from the dish face. The guide's only structural fix: the dish now hangs on a yoke.
    box('yoke-arm', (.17, .045, .04), (.095, 0, 1.0), paint)
    box('yoke-brace', (.04, .04, .19), (.1, 0, .9), paint, rot=(0, -.55, 0))
    cylinder('yoke-collar', .075, .05, (0, 0, .92), paint, 16)
    for s in (-1, 1): stud(f'yokefoot{s}', (.075, s * .02, .9), .01, d['iron'], 'x')
    cylinder('pivot', .028, .07, (.15, 0, 1.0), d['iron'], 12, rot=(math.pi / 2, 0, 0))
    # Flex lead from the dish's back down to a gland on the pedestal's right side, in short straight runs.
    pts = [(.15, .06, .97), (.1, .1, .8), (.09, .12, .55), (.12, .15, .38)]
    for i in range(len(pts) - 1):
        a, b = Vector(pts[i]), Vector(pts[i + 1]); mid = (a + b) / 2; v = b - a
        o = cylinder(f'lead{i}', .012, v.length, tuple(mid), d['iron'] if era == 1 else m_soot(), 8)
        o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(v.normalized())
    cylinder('gland', .03, .05, (.13, .16, .36), d['rust'] if era != 2 else d['iron'], 10, rot=(math.pi / 2, 0, 0))
    for i in range(7 if era == 1 else 5 if era == 2 else 8):
        a = i * math.tau / (7 if era == 1 else 5 if era == 2 else 8)
        box(f'rib{i}', (.014, .016, .1), (.296, .125 * math.cos(a), 1.0 + .125 * math.sin(a)), paint if era == 2 else d['iron'], rot=(a - math.pi / 2, 0, 0))
    bpy.ops.mesh.primitive_torus_add(major_radius=.205, minor_radius=.012, location=(.24, 0, 1.0), rotation=(0, math.pi / 2, 0))
    o = bpy.context.object; o.name = 'dishrim'; uv_box(o); o.data.materials.append(d['iron'])
    cylinder('hubflange', .07, .012, (.3, 0, 1.0), paint, 16, rot=(0, math.pi / 2, 0))
    cylinder('sleeve', .056, .31, (.4, 0, 1.0), d['zinc'], 12, rot=(0, math.pi / 2, 0))
    for k in range(3): cylinder(f'seam{k}', .134, .014, (0, 0, .6 + k * .1), d['verdigris'], 18)
    pedestal_fitting('hatch', .1 if era == 1 else .12, .07, .3, d['iron'] if era == 1 else d['paint'])

def wall(level=1):
    # Barricade (1x1): a timber palisade (era I), a rubble-stone wall (II) or a cast-concrete block (III).
    reset(); m = materials(); era, count = era_of(level)
    if era == 1:
        for k in range(4): cylinder(f'stake{k}', .09, 1.0 + (k % 2) * .12, (-.33 + k * .22, 0, .5), m['tar'], 8)
        bbox('rail', (.95, .06, .1), (0, -.1, .65), m['timber'], w=.01)
    elif era == 2:
        bbox('wall', (.98, .5, .8), (0, 0, .4), m['stone'], w=.06)
        bbox('cap', (1.0, .55, .1), (0, 0, .85), m['brick'], w=.02)
    else:
        bbox('block', (.98, .55, .95), (0, 0, .475), m['cast2'], w=.04)
        for s in (-1, 1): bbox(f'rebar{s}', (.04, .04, .2), (s * .3, 0, 1.0), m['rust'], w=.005)
    export(f'wall-{level}')

def defence_and_works():
    for level in range(1, 12):
        drill(level, 'copperDrill', 'schist'); drill(level, 'coalMine', 'coalrock')
        foundry(level); circuitLab(level); componentFactory(level)
        generator(level, 'generator'); generator(level, 'coalGenerator'); splitter(level); wall(level)
        for kind in ('turret', 'gunTurret', 'mortar', 'pulseTurret'): turret(level, kind)

def lighthouse():
    # Stone lighthouse with a keeper's house (ART_BIBLE: no clean red and white; whites are yellowed lime render, and a
    # single red-lead day mark under the gallery). The lantern centre stays at 7.07, where the game hangs its beam.
    reset(); m = materials()
    plinth('base', 2.6, 2.6, .5, m['stone'])
    radius = lambda z: 1.0 - (z - .5) / 6.0 * .34
    cylinder('footing', 1.07, .45, (0, 0, .72), m['stone'], 40)
    bpy.ops.mesh.primitive_cone_add(radius1=1.0, radius2=.66, depth=6.0, location=(0, 0, 3.5), vertices=40)
    o = bpy.context.object; o.name = 'tower'; uv_box(o); o.data.materials.append(m['lime'])
    bpy.ops.mesh.primitive_cone_add(radius1=radius(5.0) + .012, radius2=radius(6.4) + .012, depth=1.4, location=(0, 0, 5.7), vertices=40)
    o = bpy.context.object; o.name = 'daymark'; uv_box(o); o.data.materials.append(m['daymark'])
    for k, z in enumerate((2.5, 4.4)): cylinder(f'course{k}', radius(z) + .03, .1, (0, 0, z), m['stone'], 40)
    for i, z in enumerate((1.7, 3.0, 4.2)):
        window(f'tw{i}', (0, -radius(z) - .02, z), 'y', .2, .38, m['lit'] if i == 1 else m['glass'], m['oldtrim'], (1, 2))
    bbox('door', (.4, .08, .75), (0, -1.06, .92), m['tar'], w=.01)
    bbox('door-hood', (.6, .3, .06), (0, -1.12, 1.36), m['stone'], w=.01)
    for k in range(2): bbox(f'step{k}', (.6, .22, .09), (0, -1.38 + k * .12, .55 + k * .09), m['stone'], w=.01)
    # Granite gallery on corbels, black iron railing, red-lead lantern base, glazed lantern, copper roof and vent ball.
    for k in range(16):
        a = k * math.tau / 16
        bbox(f'corbel{k}', (.14, .12, .26), (.66 * math.cos(a), .66 * math.sin(a), 6.32), m['stone'], rot=(0, 0, a), w=.01)
    cylinder('gallery', .9, .12, (0, 0, 6.56), m['stone'], 40)
    for k in range(20):
        a = k * math.tau / 20; cylinder(f'post{k}', .018, .5, (.85 * math.cos(a), .85 * math.sin(a), 6.85), m['blackiron'], 6)
    bpy.ops.mesh.primitive_torus_add(major_radius=.85, minor_radius=.025, location=(0, 0, 7.1)); o = bpy.context.object; uv_box(o); o.data.materials.append(m['blackiron'])
    cylinder('lantern-base', .5, .2, (0, 0, 6.72), m['primer'], 32)
    cylinder('lantern', .44, .62, (0, 0, 7.13), m['lamp'], 24)
    for k in range(8):
        a = k * math.tau / 8; bbox(f'mullion{k}', (.04, .04, .64), (.45 * math.cos(a), .45 * math.sin(a), 7.13), m['blackiron'], w=.01)
    cylinder('cornice', .54, .07, (0, 0, 7.47), m['primer'], 32)
    copper = flat_material('verdigris', (.29, .45, .39, 1), .6, .25)
    bpy.ops.mesh.primitive_cone_add(radius1=.54, radius2=.07, depth=.42, location=(0, 0, 7.71), vertices=32)
    o = bpy.context.object; o.name = 'roof'; uv_box(o); o.data.materials.append(copper)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=.08, location=(0, 0, 7.97), segments=12, ring_count=8); o = bpy.context.object; uv_box(o); o.data.materials.append(m['blackiron'])
    # Keeper's house: lime-rendered walls, slate roof, a brick chimney; a brick oil store beside it.
    def cottage(o): o.location.x += 2.3; o.location.y += 1.2
    before = set(bpy.data.objects)
    plinth('cplinth', 2.0, 1.5, .25, m['stone'])
    bbox('cottage', (1.9, 1.4, 1.05), (0, 0, .25 + .525), m['lime'], w=.02)
    roof('croof', 1.9, 1.4, 1.3, .6, m['slate'], m['oldtrim'], .16, m['lime'])
    window('cw', (-.45, -.71, .85), 'y', .36, .42, m['lit'], m['oldtrim'])
    window('cw2', (.45, -.71, .85), 'y', .36, .42, m['glass'], m['oldtrim'])
    bbox('cdoor', (.34, .06, .7), (0, -.72, .6), m['tar'], w=.01)
    chimney('cstack', (.5, .2), .26, 2.15, m['brick'], m['steel'])
    bbox('oilstore', (.7, .6, .7), (1.4, .2, .35), m['brick'], w=.02)
    bbox('oilstore-roof', (.8, .7, .05), (1.4, .2, .73), m['slate'], rot=(.12, 0, 0), w=.01)
    for o in set(bpy.data.objects) - before: cottage(o)
    export('lighthouse')

def creatures():
    # Every species rigged and animated (walk, attack, hit, death), each in its own Blender process (owner, 29 Nov 2026:
    # the preview exported the bare bodies: no animation at all, and the legless Drowned and Walker hung in the air).
    # Runner and guard: the scanned crab with a skeleton found from its legs. Drowned and walker: assembled from their
    # authored parts at the 0.22 sockets.
    import subprocess
    here = os.path.dirname(os.path.abspath(__file__))
    for script, kind in [('rig_shore_runner.py', 'runner'), ('rig_shore_runner.py', 'guard'), ('rig_assembled_hostile.py', 'drowned'), ('rig_assembled_hostile.py', 'walker')]:
        subprocess.run([bpy.app.binary_path, '-b', '--python', os.path.join(here, script), '--', OUT, kind], check=True)
        assert os.path.exists(os.path.join(OUT, f'creature-{kind}.glb')), kind

def conifer(pid, cards_per_tree=2600, card_size=(.7, 1.15)):
    # Game-ready conifer from a scanned tree whose needles are millions of real triangles (unusable in a
    # game, and decimation erases them). Bake a real needle spray from the scan to an alpha card, then grow
    # cards along the scanned twig surface; bark, trunk and dead branches keep their scanned geometry.
    import numpy as np, random
    reset(); random.seed(7)
    bpy.ops.import_scene.gltf(filepath=os.path.join(CACHE, 'models', pid, pid + '.gltf'))
    for o in [o for o in bpy.data.objects if o.type == 'MESH']:
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.mesh.separate(type='MATERIAL')
    twigs = [o for o in bpy.data.objects if o.type == 'MESH' and 'twig' in o.active_material.name]
    # 1. Bake: orthographic top view of a branch tip from the scan, transparent film.
    src = max(twigs, key=lambda o: len(o.data.polygons))
    n = len(src.data.polygons); centres = np.empty(n * 3, 'f4'); src.data.polygons.foreach_get('center', centres); centres = centres.reshape(n, 3)
    world = np.array(src.matrix_world); centres = centres @ world[:3, :3].T + world[:3, 3]
    z = centres[:, 2]; h = z.max(); r = np.hypot(centres[:, 0] - centres[:, 0].mean(), centres[:, 1] - centres[:, 1].mean())
    band = (z > h * .35) & (z < h * .6); pick = centres[band][np.argsort(r[band])[int(band.sum() * .8)]]
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = o is not src
    # Bake albedo, not lighting: dense needles shade each other black. Emission of the base colour, cut by alpha.
    tw = src.active_material.node_tree; pb = next(nd for nd in tw.nodes if nd.type == 'BSDF_PRINCIPLED'); outn = next(nd for nd in tw.nodes if nd.type == 'OUTPUT_MATERIAL')
    emit = tw.nodes.new('ShaderNodeEmission'); clear = tw.nodes.new('ShaderNodeBsdfTransparent'); mixn = tw.nodes.new('ShaderNodeMixShader')
    if pb.inputs['Base Color'].links: tw.links.new(pb.inputs['Base Color'].links[0].from_socket, emit.inputs['Color'])
    else: emit.inputs['Color'].default_value = pb.inputs['Base Color'].default_value
    if pb.inputs['Alpha'].links: tw.links.new(pb.inputs['Alpha'].links[0].from_socket, mixn.inputs['Fac'])
    else: mixn.inputs['Fac'].default_value = 1
    tw.links.new(clear.outputs[0], mixn.inputs[1]); tw.links.new(emit.outputs[0], mixn.inputs[2]); tw.links.new(mixn.outputs[0], outn.inputs['Surface'])
    cam_data = bpy.data.cameras.new('bake'); cam_data.type = 'ORTHO'; cam_data.ortho_scale = 1.3; cam_data.clip_start = .01; cam_data.clip_end = 1.4
    cam = bpy.data.objects.new('bake', cam_data); bpy.context.collection.objects.link(cam); cam.location = (pick[0], pick[1], pick[2] + .7)
    sc = bpy.context.scene; sc.camera = cam; sc.render.engine = 'CYCLES'; sc.cycles.samples = 32; sc.render.film_transparent = True
    sc.render.resolution_x = sc.render.resolution_y = 512; sc.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('bake'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs['Strength'].default_value = 1.1
    card_png = os.path.join(OUT, f'{pid}-needles.png'); sc.render.filepath = card_png; sc.render.image_settings.color_mode = 'RGBA'
    bpy.ops.render.render(write_still=True)
    # The albedo bake reads pale once lit from the sky; darken and enrich to a living spruce green.
    shot = bpy.data.images.load(card_png); px = np.empty(len(shot.pixels), 'f4'); shot.pixels.foreach_get(px); px = px.reshape(-1, 4)
    grey = px[:, :3].mean(axis=1, keepdims=True); px[:, :3] = np.clip((grey + (px[:, :3] - grey) * 1.35) * .62, 0, 1)
    shot.pixels.foreach_set(px.ravel()); shot.filepath_raw = card_png; shot.file_format = 'PNG'; shot.save(); bpy.data.images.remove(shot)
    # 2. Cards on the scanned twig surface, area-weighted, facing between the surface normal and the sky.
    img = bpy.data.images.load(card_png); img.alpha_mode = 'STRAIGHT'
    mat = bpy.data.materials.new(f'{pid}-needles'); mat.use_nodes = True; nt = mat.node_tree; bsdf = nt.nodes['Principled BSDF']
    tex = nt.nodes.new('ShaderNodeTexImage'); tex.image = img
    nt.links.new(tex.outputs['Color'], bsdf.inputs['Base Color']); nt.links.new(tex.outputs['Alpha'], bsdf.inputs['Alpha'])
    bsdf.inputs['Roughness'].default_value = .8; mat.blend_method = 'CLIP'; mat.use_backface_culling = False
    for t in twigs:
        m = len(t.data.polygons); c = np.empty(m * 3, 'f4'); nrm = np.empty(m * 3, 'f4'); area = np.empty(m, 'f4')
        t.data.polygons.foreach_get('center', c); t.data.polygons.foreach_get('normal', nrm); t.data.polygons.foreach_get('area', area)
        c = c.reshape(m, 3); nrm = nrm.reshape(m, 3)
        chosen = np.random.default_rng(11).choice(m, size=min(cards_per_tree, m), replace=False, p=area / area.sum())
        verts, faces, uvs = [], [], []
        for k, i in enumerate(chosen):
            up = np.array([0, 0, 1.]); nn = nrm[i] * (1 if nrm[i][2] >= 0 else -1); axis = nn * .5 + up * .5; axis /= np.linalg.norm(axis)
            a = np.cross(axis, [1, 0, 0] if abs(axis[0]) < .9 else [0, 1, 0]); a /= np.linalg.norm(a); b = np.cross(axis, a)
            spin = random.uniform(0, math.tau); u = a * math.cos(spin) + b * math.sin(spin); v = np.cross(axis, u)
            half = random.uniform(*card_size) / 2; o = c[i]
            base = len(verts)
            for su, sv in ((-1, -1), (1, -1), (1, 1), (-1, 1)): verts.append(tuple(o + (su * u + sv * v) * half))
            faces.append((base, base + 1, base + 2, base + 3)); uvs += [(0, 0), (1, 0), (1, 1), (0, 1)]
        me = bpy.data.meshes.new(t.name + '-cards'); me.from_pydata(verts, [], faces); me.update()
        layer = me.uv_layers.new(); [setattr(layer.data[i], 'uv', uv) for i, uv in enumerate(uvs)]
        me.materials.append(mat)
        cards = bpy.data.objects.new(t.name.split('.')[0] + '_cards', me); cards.matrix_world = t.matrix_world.copy()
        cards.parent = t.parent; cards.matrix_parent_inverse = t.matrix_parent_inverse.copy(); bpy.context.collection.objects.link(cards)
        bpy.data.objects.remove(t, do_unlink=True)
    bpy.data.objects.remove(cam, do_unlink=True)
    for o in [o for o in bpy.data.objects if o.type == 'MESH' and not o.name.endswith('_cards')]:
        o.hide_render = False
        if len(o.data.polygons) > 6000:
            mod = o.modifiers.new('budget', 'DECIMATE'); mod.ratio = 6000 / len(o.data.polygons)
            bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='budget')
    bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, 'nature-' + pid + '.glb'), export_format='GLB', export_image_format='AUTO')

def fir(): conifer('fir_tree_01')

def nature():
    # CC0 Poly Haven nature and harbour props, decimated to game budgets for instancing.
    budget = {'fir_sapling': 9000, 'pine_sapling_small': 6000, 'rock_moss_set_01': 6000, 'fern_02': 3000, 'wooden_crate_01': 2000,
              'wooden_barrels_01': 4000, 'boulder_01': 4000, 'tree_stump_01': 3000, 'shrub_04': 4000,
              # Full-size scanned trees, coast rock and the harbour kit (owner: "no toy art", 25 Nov 2026).
              'coast_rocks_01': 8000, 'coast_rocks_02': 8000, 'coast_land_rocks_02': 8000,
              'modular_wooden_pier': 30000, 'modular_factory_facade': 40000, 'modular_industrial_pipes_01': 20000,
              'overhead_crane': 20000, 'modular_electricity_poles': 12000, 'ship_pinnace': 30000, 'dutch_ship_medium': 40000,
              'lateral_sea_marker': 4000, 'ocean_buoy': 4000, 'shrub_02': 4000, 'street_lamp_01': 4000,
              'rollershutter_door': 4000, 'metal_jerrycan': 1500, 'propane_tank': 2000, 'modular_metal_gutter': 4000}
    for pid, target in budget.items():
        reset()
        bpy.ops.import_scene.gltf(filepath=os.path.join(CACHE, 'models', pid, pid + '.gltf'))
        for o in [o for o in bpy.data.objects if o.type == 'MESH']:
            faces = len(o.data.polygons)
            if faces > target:
                mod = o.modifiers.new('budget', 'DECIMATE'); mod.ratio = max(.01, target / faces)
                bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='budget')
        bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, 'nature-' + pid + '.glb'), export_format='GLB', export_image_format='JPEG', export_jpeg_quality=88)

only = set(argv[2:])
def levels():
    # Every building with levels covers all eleven (era + count): smelter stacks, drill heads, warehouse doors,
    # lanterns and cranes, assembler roof bays.
    for level in range(1, 12): smelter(level); drill(level); warehouse(level); assembler(level); sawmill(level)

def shops():
    # Assemblers and sawmills only, for a quick art iteration (levels builds them too).
    for level in range(1, 12): assembler(level); sawmill(level)

def turrets():
    # Only the four turret types over all levels, for a quick detail iteration (defence_and_works builds them too).
    for level in range(1, 12):
        for kind in ('turret', 'gunTurret', 'mortar', 'pulseTurret'): turret(level, kind)

for step in (levels, shops, turrets, defence_and_works, lighthouse, creatures, nature, fir):
    if (not only and step not in (shops, turrets)) or step.__name__ in only: step()
print('BUILT', sorted(os.listdir(OUT)))
