# The Drowned and the Walker with a real skeleton and keyframed actions (owner, 29 Nov 2026: "no attack animations
# from any of the monsters ... one of them looks like it flies and no mobs have animations").
# In docs/design/coastal-creatures.blend these two are authored as parts: a body, and one leg (limbs + lowerLimbs) and
# one arm (arms + forearms) that the 0.22 game placed at sockets at run time. Exporting the body alone (as the preview
# did) gave a legless torso hanging in the air. This script assembles the whole creature from its parts at the 0.22
# sockets, builds a skeleton (root, body, upper and lower bone per leg and arm), skins each part rigidly to its bone,
# keyframes walk, attack, hit and death, and exports one GLB for Godot's AnimationPlayer. Presentation only.
# Run: blender -b --python scripts/blender/rig_assembled_hostile.py -- <out-dir> <drowned|walker>
import bpy, math, os, sys
from mathutils import Vector, Matrix, Quaternion

ARGS = sys.argv[sys.argv.index('--') + 1:]
OUT = os.path.abspath(ARGS[0]); KIND = ARGS[1]
SOURCE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'docs', 'design', 'coastal-creatures.blend')

# 0.22 sockets (public/coastal-hostiles.js), in the game's y-up space: x, y (up), z (forward); side -1 turns the part 180°.
SPEC = {
    'drowned': dict(lift=.015, knee=(.015, -.19, .015), elbow=(.027, -.19, .08),
                    legs=[(-.075, .35, 0, 1, 0, 0), (.075, .35, 0, 1, 0, math.pi)],
                    arms=[(-.145, .63, 0, -1, 0, math.pi), (.145, .63, 0, 1, 0, 0)]),
    'walker': dict(lift=0, knee=(.26, -.52, .035), elbow=(.13, -.48, .1),
                   legs=[(-.22, 1.28, -.1, -1, 0, 0), (.22, 1.28, -.1, 1, 0, math.pi), (-.2, 1.28, .14, -1, .5, math.pi), (.2, 1.28, .14, 1, .5, 0)],
                   arms=[]),  # the walker's arms are not part of its 0.22 anatomy (source_anatomy.py discards them)
}[KIND]

def B(p):  # game space (x, y up, z forward) → Blender (x, -z, y up)
    return Vector((p[0], -p[2], p[1]))

bpy.ops.wm.open_mainfile(filepath=SOURCE)
parts = {}
for o in list(bpy.data.objects):
    bits = o.name.split('.')
    if o.type == 'MESH' and bits[0] == KIND and len(bits) > 1: parts.setdefault(bits[1], []).append(o)
    else: bpy.data.objects.remove(o, do_unlink=True)
print('parts', {k: len(v) for k, v in parts.items()})

def place(objs, matrix, group):
    copies = []
    for o in objs:
        c = o.copy(); c.data = o.data.copy(); bpy.context.collection.objects.link(c)
        c.matrix_world = matrix @ o.matrix_world
        for g in list(c.vertex_groups): c.vertex_groups.remove(g)
        c.vertex_groups.new(name=group).add(list(range(len(c.data.vertices))), 1.0, 'REPLACE')
        copies.append(c)
    return copies

lift = Matrix.Translation((0, 0, SPEC['lift']))
pieces = place(parts.get('body', []), lift, 'body')
chains = []  # (upper bone, lower bone, head, joint, tip, phase, is_arm)
for is_arm, sockets, upper, lower, joint in ((False, SPEC['legs'], 'limbs', 'lowerLimbs', SPEC['knee']), (True, SPEC['arms'], 'arms', 'forearms', SPEC['elbow'])):
    for i, (x, y, z, side, angle, phase) in enumerate(sockets):
        m = lift @ Matrix.Translation(B((x, y, z))) @ Matrix.Rotation(angle + (math.pi if side < 0 else 0), 4, 'Z')
        name = f"{'arm' if is_arm else 'leg'}{i}"
        pieces += place(parts.get(upper, []), m, name + '.upper')
        low = place(parts.get(lower, []), m, name + '.lower'); pieces += low
        tip = min((c.matrix_world @ v.co for c in low for v in c.data.vertices), key=lambda p: p.z) if low else m @ B(joint)
        chains.append((name + '.upper', name + '.lower', m @ Vector((0, 0, 0)), m @ B(joint), tip, phase, is_arm))
for objs in parts.values():
    for o in objs: bpy.data.objects.remove(o, do_unlink=True)

# One mesh, transforms applied, standing on the ground.
bpy.ops.object.select_all(action='DESELECT')
for c in pieces: c.select_set(True)
bpy.context.view_layer.objects.active = pieces[0]
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.object.join()
body = bpy.context.view_layer.objects.active; body.name = f'{KIND}.assembled'
# A game budget (first real-time run with rigs: 110 hostiles with a 60k-vertex walker dropped to 3-6 fps). The parts are
# skinned rigidly, so collapsing keeps each vertex's group.
BUDGET = 9000
if len(body.data.polygons) > BUDGET:
    dec = body.modifiers.new('budget', 'DECIMATE'); dec.ratio = BUDGET / len(body.data.polygons)
    bpy.ops.object.modifier_apply(modifier='budget')
zs = [v.co.z for v in body.data.vertices]; floor, height = min(zs), max(zs) - min(zs)
for v in body.data.vertices: v.co.z -= floor
chains = [(u, l, h - Vector((0, 0, floor)), j - Vector((0, 0, floor)), t - Vector((0, 0, floor)), p, a) for u, l, h, j, t, p, a in chains]
print(f'{KIND}: {len(body.data.vertices)} vertices, height {height:.2f}, feet at {floor:.3f} lifted to 0')

# Skeleton.
arm_data = bpy.data.armatures.new(f'{KIND}-rig'); rig = bpy.data.objects.new(f'{KIND}-rig', arm_data)
bpy.context.collection.objects.link(rig); bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT'); eb = arm_data.edit_bones
root = eb.new('root'); root.head = (0, 0, 0); root.tail = (0, .1, 0)
torso = eb.new('body'); torso.head = (0, 0, height * .45); torso.tail = (0, 0, height * .9); torso.parent = root
for u, l, h, j, t, _, _ in chains:
    bu = eb.new(u); bu.head = h; bu.tail = j; bu.parent = torso
    bl = eb.new(l); bl.head = j; bl.tail = t if (t - j).length > 1e-3 else j - Vector((0, 0, .05)); bl.parent = bu; bl.use_connect = True
bpy.ops.object.mode_set(mode='OBJECT')
body.parent = rig; mod = body.modifiers.new('rig', 'ARMATURE'); mod.object = rig

# Actions. Rotations are given about Blender's world axes (X across the body, -Y forward), converted to each bone's
# own frame, so every limb swings the same way whatever its rest orientation.
bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='POSE')
pb = rig.pose.bones
for p in pb: p.rotation_mode = 'QUATERNION'
rest = {b.name: b.matrix_local.to_quaternion() for b in arm_data.bones}
def key(frame, name, x=0.0, y=0.0, loc=(0, 0, 0)):
    q = Quaternion((1, 0, 0), x) @ Quaternion((0, 1, 0), y)
    r = rest[name]; pb[name].rotation_quaternion = r.inverted() @ q @ r
    pb[name].location = r.inverted() @ Vector(loc)
    pb[name].keyframe_insert('rotation_quaternion', frame=frame); pb[name].keyframe_insert('location', frame=frame)
def still(frame):
    for p in pb: key(frame, p.name)
def action(name):
    act = bpy.data.actions.new(name); rig.animation_data_create(); rig.animation_data.action = act; act.use_fake_user = True; return act
def push(act):
    track = rig.animation_data.nla_tracks.new(); track.name = act.name
    track.strips.new(act.name, int(act.frame_range[0]), act); rig.animation_data.action = None

heavy = KIND == 'walker'
legs = [c for c in chains if not c[6]]; arms = [c for c in chains if c[6]]
# Walk: 24-frame loop. Legs swing in opposite pairs and the knee folds on the way forward; arms swing against the legs;
# the body bobs twice per cycle and rolls toward the planted foot. Negative X brings a limb forward.
act = action('walk'); stride = .3 if heavy else .42
for f in range(1, 26, 3):
    ph = (f - 1) / 24 * math.tau
    for u, l, _, _, _, p, _ in legs:
        s = math.sin(ph + p); key(f, u, x=-stride * s); key(f, l, x=max(0, math.cos(ph + p)) * (.35 if heavy else .6))
    for u, l, _, _, _, p, _ in arms:
        s = math.sin(ph + p + math.pi); key(f, u, x=-.35 * s); key(f, l, x=-.25 - .15 * s)
    key(f, 'body', y=.05 * math.sin(ph), loc=(0, 0, height * .012 * abs(math.sin(ph))))
    key(f, 'root')
push(act)
# Attack (20 frames): wind up, strike forward, recover. The Drowned raises both arms and clubs down; the Walker rears
# back on its stilts and slams its body forward.
act = action('attack'); still(1)
if arms:
    for u, l, *_ in arms: key(7, u, x=-2.2); key(7, l, x=-.5); key(11, u, x=-.5); key(11, l, x=-.1)
    key(7, 'body', x=-.15, loc=(0, .02, 0)); key(11, 'body', x=.35, loc=(0, -.06, -.02))
else:
    key(8, 'body', x=-.3, loc=(0, .06, height * .04)); key(12, 'body', x=.4, loc=(0, -.12, -height * .03))
    for u, l, *_ in legs[2:]: key(8, u, x=-.5); key(8, l, x=.4); key(12, u, x=.1); key(12, l, x=0)
still(20); push(act)
# Hit (12 frames): a sharp recoil with an overshoot.
act = action('hit'); still(1)
key(3, 'body', x=-.28, y=.12, loc=(0, .05, 0)); key(6, 'body', x=.08, y=-.05)
for u, l, *_ in arms: key(3, u, x=.5)
still(12); push(act)
# Death (36 frames, holds the last pose): buckles, topples backward and lies still, limbs folded.
act = action('death'); still(1)
key(8, 'body', x=.35); key(8, 'root', x=0)
key(20, 'root', x=-1.45, loc=(0, 0, height * .05)); key(28, 'root', x=-1.6, loc=(0, 0, -height * .02)); key(36, 'root', x=-1.55, loc=(0, 0, 0))
for u, l, *_ in legs: key(20, u, x=-.6); key(20, l, x=.9); key(36, u, x=-.7); key(36, l, x=1.1)
for u, l, *_ in arms: key(20, u, x=-1.2); key(36, u, x=-1.3); key(36, l, x=-.6)
push(act)
bpy.ops.object.mode_set(mode='OBJECT')

bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); body.select_set(True)
bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, f'creature-{KIND}.glb'), export_format='GLB', use_selection=True,
                          export_animations=True, export_animation_mode='NLA_TRACKS', export_image_format='JPEG', export_jpeg_quality=88)
print(f'RIGGED {KIND}: bones', len(arm_data.bones), 'legs', len(legs), 'arms', len(arms), 'actions', [a.name for a in bpy.data.actions])
