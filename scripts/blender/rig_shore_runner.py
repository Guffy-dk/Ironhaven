# Shore Runner with a real skeleton and keyframed actions (owner, 28 Nov 2026: "monsters with real skeletal
# animation: walk, attack, hit, death"). The scanned CC0 crab body (docs/design/coastal-creatures.blend) is one
# mesh with no rig, so this script builds one from the geometry:
#   1. find the legs: outer, low vertices clustered by angle around the body;
#   2. give each leg a two-bone chain (hip → knee → tip) under a body bone;
#   3. skin by distance to the nearest bones (heat weighting fails on a 60k-vertex scan);
#   4. keyframe walk (alternating tripod gait), attack (front legs rear up and strike), hit (recoil) and
#      death (topple, legs curl);
#   5. export GLB with the actions for Godot's AnimationPlayer. Presentation only: the simulation never reads it.
# Run: blender -b --python scripts/blender/rig_shore_runner.py -- <out-dir> [runner|guard]
import bpy, bmesh, math, os, sys
import numpy as np
from mathutils import Vector

ARGS = sys.argv[sys.argv.index('--') + 1:]
OUT = os.path.abspath(ARGS[0])
KIND = ARGS[1] if len(ARGS) > 1 else 'runner'  # runner or guard: the same scanned crab, the guard larger
SOURCE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'docs', 'design', 'coastal-creatures.blend')
LEGS = 8

bpy.ops.wm.open_mainfile(filepath=SOURCE)
body = bpy.data.objects[f'{KIND}.body.crab']
for o in list(bpy.data.objects):
    if o != body: bpy.data.objects.remove(o, do_unlink=True)
bpy.context.view_layer.objects.active = body; body.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

# Decimate to a game budget first (skinning and export stay fast; the 0.22 runner used a similar budget).
mod = body.modifiers.new('budget', 'DECIMATE'); mod.ratio = 14000 / max(1, len(body.data.polygons))
bpy.ops.object.modifier_apply(modifier='budget')

co = np.empty(len(body.data.vertices) * 3, 'f4'); body.data.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
centre = co.mean(axis=0); centre[2] = co[:, 2].min()
rel = co - centre
height = co[:, 2].max() - co[:, 2].min(); radial = np.hypot(rel[:, 0], rel[:, 1]); rmax = radial.max()

# 1. Legs: low, outer vertices, binned by angle; the farthest vertex in each busy sector is a tip.
low = (rel[:, 2] < height * .45) & (radial > rmax * .55)
angles = np.arctan2(rel[low, 1], rel[low, 0])
bins = np.linspace(-math.pi, math.pi, 25)
counts, _ = np.histogram(angles, bins)
sectors = sorted(np.argsort(counts)[-LEGS:])
tips = []
for s in sectors:
    sel = (angles >= bins[s]) & (angles < bins[s + 1])
    idx = np.where(low)[0][sel]
    far = idx[np.argmax(radial[idx])]
    tips.append(co[far])
print('legs found', len(tips))

# 2. Armature: root → body; each leg hip (on the shell edge) → knee (raised) → tip.
arm_data = bpy.data.armatures.new(f'{KIND}-rig'); rig = bpy.data.objects.new(f'{KIND}-rig', arm_data)
bpy.context.collection.objects.link(rig); bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT')
eb = arm_data.edit_bones
root = eb.new('root'); root.head = Vector((centre[0], centre[1], 0)); root.tail = Vector((centre[0], centre[1] + .1, 0))
torso = eb.new('body'); torso.head = Vector((centre[0], centre[1], height * .35)); torso.tail = Vector((centre[0], centre[1], height * .8)); torso.parent = root
legs = []
for i, tip in enumerate(tips):
    d = tip - centre; d2 = np.array([d[0], d[1], 0]); d2 /= np.linalg.norm(d2) or 1
    hip = centre + d2 * rmax * .38 + np.array([0, 0, height * .45])
    knee = centre + d2 * rmax * .72 + np.array([0, 0, height * .75])
    upper = eb.new(f'leg{i}.upper'); upper.head = Vector(hip); upper.tail = Vector(knee); upper.parent = torso
    lower = eb.new(f'leg{i}.lower'); lower.head = Vector(knee); lower.tail = Vector(tip); lower.parent = upper; lower.use_connect = True
    legs.append((f'leg{i}.upper', f'leg{i}.lower', math.atan2(d[1], d[0])))
bpy.ops.object.mode_set(mode='OBJECT')

# 3. Skin: each vertex to its two nearest bone segments (inverse-distance), the body bone for the shell core.
segments = []
for b in arm_data.bones:
    if b.name == 'root': continue
    segments.append((b.name, np.array(b.head_local), np.array(b.tail_local)))
def seg_dist(p, a, b):
    ab = b - a; t = np.clip(((p - a) @ ab) / max(1e-9, ab @ ab), 0, 1)
    return np.linalg.norm(p - (a + t[:, None] * ab), axis=1)
D = np.stack([seg_dist(co, a, b) for _, a, b in segments], axis=1)
body_i = [n for n, _, _ in segments].index('body')
D[:, body_i] *= np.where(radial < rmax * .45, .35, 1.4)  # the shell core follows the body
for o in list(body.vertex_groups): body.vertex_groups.remove(o)
groups = {n: body.vertex_groups.new(name=n) for n, _, _ in segments}
order = np.argsort(D, axis=1)[:, :2]
for v in range(len(co)):
    a, b = order[v]; da, db = D[v, a] + 1e-4, D[v, b] + 1e-4
    wa, wb = 1 / da, 1 / db; s = wa + wb
    groups[segments[a][0]].add([v], wa / s, 'REPLACE'); groups[segments[b][0]].add([v], wb / s, 'REPLACE')
body.parent = rig
m = body.modifiers.new('rig', 'ARMATURE'); m.object = rig

# 4. Actions. Bones rotate about their own axes: X lifts a leg, Z swings it forward and back.
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='POSE')
pb = rig.pose.bones
for p in pb: p.rotation_mode = 'XYZ'
def key(frame, name, rot=None, loc=None):
    p = pb[name]
    if rot is not None: p.rotation_euler = rot; p.keyframe_insert('rotation_euler', frame=frame)
    if loc is not None: p.location = loc; p.keyframe_insert('location', frame=frame)
def rest(frame):
    for p in pb: key(frame, p.name, rot=(0, 0, 0), loc=(0, 0, 0))
def new_action(name):
    act = bpy.data.actions.new(name); rig.animation_data_create(); rig.animation_data.action = act
    act.use_fake_user = True; return act
def push(act):
    track = rig.animation_data.nla_tracks.new(); track.name = act.name
    track.strips.new(act.name, int(act.frame_range[0]), act); rig.animation_data.action = None

front = sorted(range(len(legs)), key=lambda i: math.sin(legs[i][2]))[:2]  # the two legs nearest -y (the front)

# Walk: a 24-frame loop; alternating tripod groups lift, swing and plant; the body bobs twice per cycle.
act = new_action('walk')
for f in (1, 7, 13, 19, 25):
    phase = (f - 1) / 24 * 2 * math.pi
    for i, (u, l, a) in enumerate(legs):
        g = 0 if (i % 2 == 0) else math.pi
        swing = .32 * math.sin(phase + g); lift = max(0, math.sin(phase + g)) * .45
        key(f, u, rot=(lift, 0, swing)); key(f, l, rot=(-lift * .7, 0, 0))
    key(f, 'body', loc=(0, 0, .015 * abs(math.sin(2 * phase))), rot=(0, .04 * math.sin(phase), 0))
push(act)

# Attack: rear up on the back legs, front legs strike down, recover (20 frames).
act = new_action('attack'); rest(1)
for i in front:
    u, l, _ = legs[i]
    key(8, u, rot=(1.1, 0, 0)); key(8, l, rot=(-.9, 0, 0))
    key(12, u, rot=(-.35, 0, 0)); key(12, l, rot=(.45, 0, 0))
key(8, 'body', rot=(-.28, 0, 0), loc=(0, .03, .05)); key(12, 'body', rot=(.18, 0, 0), loc=(0, -.05, -.01))
rest(20); push(act)

# Hit: a sharp recoil with a small overshoot, then settle (12 frames).
act = new_action('hit'); rest(1)
key(3, 'body', rot=(.22, .12, 0), loc=(0, .06, .02)); key(6, 'body', rot=(-.08, -.05, 0), loc=(0, -.02, 0))
for u, l, _ in legs: key(3, u, rot=(.25, 0, 0)); key(3, l, rot=(-.2, 0, 0))
rest(12); push(act)

# Death: rolls over onto its back, legs curl up, rocks once and settles (36 frames, holds the last pose).
# Pass 1 stopped on its side, which reads as a thin sliver from the game camera; a crab on its back reads as dead.
act = new_action('death'); rest(1)
key(10, 'root', rot=(0, 1.3, 0), loc=(0, 0, height * .45)); key(20, 'root', rot=(0, 3.25, 0), loc=(0, 0, height * .7))
key(28, 'root', rot=(0, 3.05, 0), loc=(0, 0, height * .62)); key(36, 'root', rot=(0, 3.14, 0), loc=(0, 0, height * .62))
for u, l, _ in legs: key(20, u, rot=(.9, 0, 0)); key(20, l, rot=(-1.4, 0, 0)); key(36, u, rot=(1.0, 0, 0)); key(36, l, rot=(-1.6, 0, 0))
push(act)
bpy.ops.object.mode_set(mode='OBJECT')

# 5. Export with every action as a named animation.
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); body.select_set(True)
bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, f'creature-{KIND}.glb'), export_format='GLB', use_selection=True,
                          export_animations=True, export_animation_mode='NLA_TRACKS', export_image_format='JPEG', export_jpeg_quality=88)
print(f'RIGGED {KIND}: legs', len(legs), 'vertices', len(co), 'actions', [a.name for a in bpy.data.actions])
