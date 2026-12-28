"""Ibu yang duduk membungkuk di tepi ranjang, berdaster dan berselendang.
Jalankan: blender -b -P buat_ibu.py -- <human_base_meshes_bundle.blend> <folder keluaran> [folder foto]
Sumber tubuh: Human Base Meshes, Blender Studio (CC0), objek GEO-body_female_realistic.
Pakaiannya hasil simulasi kain. Depan -Y, atas Z, asal di titik duduk. Satuan meter."""
import bpy, bmesh, math, os, sys
import numpy as np
from mathutils import Matrix as M, Vector as V, noise
from mathutils.bvhtree import BVHTree

args = sys.argv[sys.argv.index('--') + 1:]
SRC, OUT = args[0], args[1]
SHOT = args[2] if len(args) > 2 else None
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
deg = math.radians

def material(name): return bpy.data.materials.get(name) or bpy.data.materials.new(name)
def link(name, me, mat=None):
    o = bpy.data.objects.new(name, me); scene.collection.objects.link(o)
    if mat: me.materials.clear(); me.materials.append(material(mat))
    for p in me.polygons: p.use_smooth = True
    return o
def apply(o):
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    o.modifiers.clear(); o.data = me
    for p in me.polygons: p.use_smooth = True
def only(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o

# ---------- tubuh ----------
with bpy.data.libraries.load(SRC) as (s, d): d.objects = ['GEO-body_female_realistic']
body = d.objects[0]; scene.collection.objects.link(body); body.matrix_world = M()
for m in body.modifiers: m.levels = m.render_levels = 0
apply(body); body.name = 'Tubuh'

# Jari dirapatkan dan ditekuk ke arah telapak sebelum tulangnya dipasang.
for v in body.data.vertices:
    s = 1 if v.co.x > 0 else -1; root, way = V((.352 * s, -.02, .865)), V((.33 * s, -.10, -.93)).normalized()
    if abs(v.co.x) < .3 or v.co.z > .84: continue
    t = (v.co - root).dot(way) - .085
    if t < 0: continue
    k = min(1, t / .03); v.co.y += (root.y + way.y * (t + .085) - v.co.y) * .28 * k
    turn_ = min(1.25, t * 13); c = root + way * .085; q = v.co - c
    v.co = c + M.Rotation(turn_ * .72 * s, 3, 'Y') @ q

HIP, KNEE, ANKLE = V((.085, -.005, .865)), V((.10, -.012, .46)), V((.115, .022, .075))
SHOULDER, ELBOW, WRIST = V((.150, .022, 1.335)), V((.262, .030, 1.085)), V((.352, -.02, .865))
arm = bpy.data.objects.new('Rangka', bpy.data.armatures.new('Rangka')); scene.collection.objects.link(arm)
only(arm); bpy.ops.object.mode_set(mode='EDIT')
def bone(name, a, b, parent=None, connect=False):
    e = arm.data.edit_bones.new(name); e.head, e.tail = a, b
    if parent: e.parent = arm.data.edit_bones[parent]; e.use_connect = connect
bone('Pinggul', V((0, .0, .87)), V((0, .005, 1.0)))
bone('Perut', V((0, .005, 1.0)), V((0, .01, 1.16)), 'Pinggul', True)
bone('Dada', V((0, .01, 1.16)), V((0, .03, 1.385)), 'Perut', True)
bone('Leher', V((0, .03, 1.385)), V((0, .01, 1.475)), 'Dada', True)
bone('Kepala', V((0, .01, 1.475)), V((0, .0, 1.64)), 'Leher', True)
for s, n in ((1, 'L'), (-1, 'R')):
    f = lambda v: V((v.x * s, v.y, v.z))
    bone('Bahu' + n, f(V((.02, .0, 1.36))), f(SHOULDER), 'Dada')
    bone('Lengan' + n, f(SHOULDER), f(ELBOW), 'Bahu' + n, True)
    bone('Hasta' + n, f(ELBOW), f(WRIST), 'Lengan' + n, True)
    bone('Tapak' + n, f(WRIST), f(WRIST + V((.05, -.02, -.13))), 'Hasta' + n, True)
    bone('Paha' + n, f(HIP), f(KNEE), 'Pinggul')
    bone('Betis' + n, f(KNEE), f(ANKLE), 'Paha' + n, True)
    bone('Kaki' + n, f(ANKLE), f(ANKLE + V((.01, -.13, -.055))), 'Betis' + n, True)
bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); arm.select_set(True); bpy.context.view_layer.objects.active = arm
bpy.ops.object.parent_set(type='ARMATURE_AUTO')

P = arm.pose.bones
def turn(name, rx=0, ry=0, rz=0):
    """Memutar tulang pada sumbu dunia di pangkalnya."""
    bpy.context.view_layer.update(); b = P[name]; h = b.head.copy()
    r = M.Rotation(deg(rz), 4, 'Z') @ M.Rotation(deg(ry), 4, 'Y') @ M.Rotation(deg(rx), 4, 'X')
    b.matrix = M.Translation(h) @ r @ M.Translation(-h) @ b.matrix
# Membungkuk ke depan (-Y): rotasi X positif.
turn('Perut', 9); turn('Dada', 13); turn('Leher', 14); turn('Kepala', 17)
for s, n in ((1, 'L'), (-1, 'R')):
    turn('Paha' + n, -84, 0, 4 * s); turn('Betis' + n, 80, 0, -2 * s); turn('Kaki' + n, 3)
    turn('Bahu' + n, 0, 6 * s, -8 * s)
bpy.context.view_layer.update()
# Kedua tangan bertumpuk di pangkuan.
lap = sum((P['Paha' + n].head.lerp(P['Paha' + n].tail, .52) for n in 'LR'), V()) / 2
for s, n in ((1, 'L'), (-1, 'R')):
    t = bpy.data.objects.new('t' + n, None); scene.collection.objects.link(t); t.location = lap + V((.052 * s, -.02 if s > 0 else .012, .115 if s > 0 else .098))
    pole = bpy.data.objects.new('p' + n, None); scene.collection.objects.link(pole); pole.location = P['Lengan' + n].tail + V((.35 * s, .55, .0))
    c = P['Hasta' + n].constraints.new('IK'); c.target = t; c.pole_target = pole; c.chain_count = 2; c.pole_angle = deg(-90 if s > 0 else -90)
bpy.context.view_layer.update()
def error(n): bpy.context.view_layer.update(); return (P['Hasta' + n].head - scene.objects['p' + n].location).length
for n in 'LR':
    c = P['Hasta' + n].constraints[0]; best = min(range(-180, 180, 10), key=lambda a: (setattr(c, 'pole_angle', deg(a)), error(n))[1]); c.pole_angle = deg(best)
bpy.context.view_layer.update()
for s, n in ((1, 'L'), (-1, 'R')):
    b = P['Tapak' + n]; h = b.head.copy(); now = (b.tail - b.head).normalized(); want = V((-.86 * s, -.45, -.18)).normalized()
    b.matrix = M.Translation(h) @ now.rotation_difference(want).to_matrix().to_4x4() @ M.Translation(-h) @ b.matrix
    bpy.context.view_layer.update()
    # Telapak menghadap paha.
    b = P['Tapak' + n]; h = b.head.copy(); axis = (b.tail - b.head).normalized()
    b.matrix = M.Translation(h) @ M.Rotation(deg(float(os.environ.get('PALM', '35')) * s), 4, axis) @ M.Translation(-h) @ b.matrix
bpy.context.view_layer.update()
names = {g.index: g.name for g in body.vertex_groups}
joints = {n: P[n].head.copy() for n in ('Pinggul', 'Perut', 'Dada', 'Leher', 'Kepala')}; top = P['Kepala'].tail.copy()
apply(body); body.parent = None; body.matrix_world = M()
seat = min(v.co.z for v in body.data.vertices if v.co.y > -.12)
shift = V((0, 0, -seat - .012))                      # pantat sedikit tenggelam di kasur
body.data.transform(M.Translation(shift)); joints = {k: v + shift for k, v in joints.items()}; top += shift
knee = P['PahaL'].tail + shift; ankle = P['BetisL'].tail + shift; elbow = P['LenganL'].tail + shift; wrist = P['HastaL'].tail + shift
print('INFO sendi', {k: [round(x, 3) for x in v] for k, v in joints.items()}, 'lutut', knee[:], 'mata kaki', ankle[:], 'siku', elbow[:], 'pergelangan', wrist[:])
bpy.data.objects.remove(arm)
def belongs(v, prefix): return sum(g.weight for g in v.groups if names[g.group].startswith(prefix))
flat = lambda p: V((abs(p.x), p.y, p.z))
fore = (wrist - elbow).normalized(); reach = (wrist - elbow).length
def along(p): return (flat(p) - elbow).dot(fore) / reach
def radial(p): q = flat(p) - elbow; return (q - fore * q.dot(fore)).length

def collider(o, thick=.004, friction=20):
    m = o.modifiers.new('k', 'COLLISION'); c = o.collision; c.thickness_outer = thick; c.thickness_inner = .02; c.cloth_friction = friction; c.damping = .8
bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1, matrix=M.Translation((0, .62, -.25)) @ M.Diagonal((2.2, 1.9, .5, 1)))
me = bpy.data.meshes.new('Kasur'); bm.to_mesh(me); bed = link('Kasur', me)           # tepi depan kasur di y = -.33

# ---------- daster ----------
def smooth(a, b, x): t = max(0, min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t)
def gown():
    bm = bmesh.new(); bm.from_mesh(body.data); bm.normal_update()
    neck = joints['Leher']
    hem = ankle.z + .13
    arms = {v.index for v in body.data.vertices if belongs(v, 'Tapak') > .3 or (belongs(v, 'Hasta') > .5 and along(v.co) > .80)}
    def drop(v):
        p = v.co
        return p.z > neck.z + .02 + (.045 if p.y > neck.y else -.035) or p.z < hem - .02 or v.index in arms
    for v, n in [(v, v.normal.copy()) for v in bm.verts]: v.co += n * .016
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if drop(v)], context='VERTS')
    bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)
    # Rok: mengisi celah di antara kedua kaki.
    def block(a, b):
        bmesh.ops.create_cube(bm, size=1, matrix=M.Translation((a + b) / 2) @ M.Diagonal((*(b - a), 1)))
    block(V((-.09, knee.y + .01, knee.z - .045)), V((.09, -.05, knee.z + .05)))
    block(V((-.10, knee.y - .035, hem)), V((.10, knee.y + .075, knee.z + .03)))
    me = bpy.data.meshes.new('Daster'); bm.to_mesh(me); o = link('Daster', me, 'KainDaster')
    r = o.modifiers.new('r', 'REMESH'); r.mode = 'VOXEL'; r.voxel_size = .015
    s = o.modifiers.new('s', 'SMOOTH'); s.factor = .5; s.iterations = 14
    apply(o)
    bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update()
    cut = [f for f in bm.faces if (lambda c, n: c.z < hem + .012 or (c.z > neck.z - .01 + (.03 if c.y > neck.y else -.035) and n.z > .55 and abs(c.x) < .085)
        or (along(c) > .70 and radial(c) < .062 and along(c) < 1.1))(f.calc_center_median(), f.normal)]
    bmesh.ops.delete(bm, geom=cut, context='FACES')
    keep, todo = set(), [max(bm.verts, key=lambda v: v.co.y)]; keep.add(todo[0])
    while todo:
        for e in todo.pop().link_edges:
            for v in e.verts:
                if v not in keep: keep.add(v); todo.append(v)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in keep], context='VERTS')
    bm.to_mesh(o.data); bm.free()
    return o
daster = gown()

FRAMES = int(os.environ.get('FRAMES', '36'))
import time; clock = time.time()
def simulate(o, frames, mass, bend, shrink=0, pin=None, selfhit=.004, quality=7, tension=18):
    m = o.modifiers.new('c', 'CLOTH'); s = m.settings
    s.quality = quality; s.mass = mass; s.tension_stiffness = s.compression_stiffness = tension; s.shear_stiffness = 5; s.bending_stiffness = bend; s.air_damping = 2
    s.tension_damping = s.compression_damping = 8; s.shrink_min = shrink
    if pin: s.vertex_group_mass = pin
    c = m.collision_settings; c.collision_quality = 4; c.distance_min = .003; c.use_self_collision = True; c.self_distance_min = selfhit
    m.point_cache.frame_start, m.point_cache.frame_end = 1, frames
    scene.frame_start, scene.frame_end = 1, frames
    for f in range(1, frames + 1): scene.frame_set(f)
    apply(o); scene.frame_set(1); print('INFO detik', o.name, round(time.time() - clock))

collider(body); collider(bed)
g = daster.vertex_groups.new(name='pin')
for v in daster.data.vertices:
    w = smooth(joints['Leher'].z - .055, joints['Leher'].z - .005, v.co.z)
    if w > 0: g.add([v.index], w, 'REPLACE')
simulate(daster, FRAMES, .25, .5, shrink=-.05, pin='pin', quality=5)

# ---------- selendang ----------
def shawl():
    """Kain mulai sebagai tenda di atas kepala, lalu jatuh. Tepi depannya menempel di garis rambut."""
    W, H, nx, ny = .98, .50, 108, 55
    skull = np.array([v.co for v in body.data.vertices if v.co.z > joints['Kepala'].z - .02 and abs(v.co.x) < .12])
    front = min(p[1] for p in skull)
    bm = bmesh.new(); uv = bm.loops.layers.uv.new('UVMap'); rows = []; hold = []
    for j in range(ny + 1):
        rows.append([])
        for i in range(nx + 1):
            x, y = W * (i / nx - .5), front - .055 + H * j / ny
            z = (skull[:, 2] - 1.15 * np.hypot(skull[:, 0] - x, skull[:, 1] - y)).max() + .012 + .006 * noise.noise(V((x * 9, y * 9, 3)))
            v = bm.verts.new((x, y, z)); rows[-1].append(v)
            hold.append(max(0, 1 - max(0, abs(x) - .055) / .03) * max(0, 1 - max(0, y - top.y - .03) / .05) * max(0, min(1, (y - front) / .03)))
    for j in range(ny):
        for i in range(nx):
            f = bm.faces.new((rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]))
            for l, (a, b) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): l[uv].uv = (1.55 * W * a / nx, 1.4 * H * b / ny)
    me = bpy.data.meshes.new('Selendang'); bm.to_mesh(me); o = link('Selendang', me, 'KainSelendang'); g = o.vertex_groups.new(name='pin')
    for i, w in enumerate(hold):
        if w > 0: g.add([i], w, 'REPLACE')
    return o
selendang = shawl(); collider(daster, .004, 25)
simulate(selendang, int(FRAMES * 1.4), .2, .05, pin='pin', selfhit=.004, quality=6)
for o in (body, daster, bed): o.modifiers.clear()

# ---------- rapikan ----------
# Kulit yang tertutup kain dibuang supaya tidak menembus saat bernapas.
tree = BVHTree.FromObject(daster, bpy.context.evaluated_depsgraph_get())
bm = bmesh.new(); bm.from_mesh(body.data); bm.normal_update()
hidden = [v for v in bm.verts if v.co.z < joints['Leher'].z - .02 and (lambda h: h[0] is not None and h[3] < .09)(tree.ray_cast(v.co, v.normal))
          and (V((abs(v.co.x), v.co.y, v.co.z)) - wrist).length > .13 and v.co.z > ankle.z + .17]
bmesh.ops.delete(bm, geom=hidden, context='VERTS'); bm.to_mesh(body.data); bm.free()
for o, tris in ((body, 9000), (daster, 22000), (selendang, 20000)):
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, tris / sum(len(p.vertices) - 2 for p in o.data.polygons)); 
    if o is not body: s = o.modifiers.new('s', 'SMOOTH'); s.factor = .35; s.iterations = 2
    if o is not body: t = o.modifiers.new('t', 'SOLIDIFY'); t.thickness = .0025; t.offset = 1
    apply(o)

# Rambut: kulit kepala dijadikan material sendiri.
body.data.materials.clear(); body.data.materials.append(material('KulitIbu')); body.data.materials.append(material('RambutIbu'))
hd = joints['Kepala']; up = (top - hd).normalized(); front = (V((0, -1, 0)) - up * V((0, -1, 0)).dot(up)).normalized()
def scalp(p): q = p - hd; return q.dot(up) > .015 and q.dot(up) - .55 * q.dot(front) > .062 - .0
for p in body.data.polygons: p.material_index = 1 if scalp(p.center) else 0
for v in body.data.vertices:
    if scalp(v.co): v.co -= v.normal * .007            # rambutnya tertutup selendang, jangan sampai menembus

for o in (body, daster):
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    only(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    if o is body: bpy.ops.uv.smart_project(angle_limit=deg(60), island_margin=.01)
    else: bpy.ops.uv.cube_project(cube_size=1)
    bpy.ops.object.mode_set(mode='OBJECT')
for o in (body, daster, selendang): print('INFO', o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), [round(x, 3) for x in o.dimensions])

# ---------- tekstur kulit ----------
def skin():
    m = material('KulitIbu'); m.use_nodes = True; t = m.node_tree; N, L = t.nodes, t.links; b = N['Principled BSDF']
    co = N.new('ShaderNodeTexCoord')
    def tex(scale, detail): n = N.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = detail; L.new(co.outputs['Object'], n.inputs['Vector']); return n.outputs['Fac']
    r = N.new('ShaderNodeValToRGB'); L.new(tex(34, 5), r.inputs['Fac']); r.color_ramp.elements[0].color = (.30, .155, .10, 1); r.color_ramp.elements[1].color = (.44, .25, .17, 1); L.new(r.outputs['Color'], b.inputs['Base Color'])
skin()
scene.render.engine = 'CYCLES'; scene.cycles.samples = 4; scene.render.bake.margin = 6
img = bpy.data.images.new('ibu_kulit', 512, 512); t = material('KulitIbu').node_tree; n = t.nodes.new('ShaderNodeTexImage'); n.image = img; t.nodes.active = n
h = material('RambutIbu'); h.use_nodes = True; h.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.02, .018, .017, 1); hn = h.node_tree.nodes.new('ShaderNodeTexImage'); hn.image = img; h.node_tree.nodes.active = hn
only(body); bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}); img.filepath_raw = f'{OUT}/ibu_kulit.png'; img.file_format = 'PNG'; img.save(); t.nodes.remove(n); h.node_tree.nodes.remove(hn)

# ---------- kerangka untuk bernapas dan menoleh ----------
rig = bpy.data.objects.new('Rangka', bpy.data.armatures.new('Rangka')); scene.collection.objects.link(rig)
only(rig); bpy.ops.object.mode_set(mode='EDIT'); E = rig.data.edit_bones
chain = [('Pinggul', joints['Pinggul'], joints['Dada']), ('Dada', joints['Dada'], joints['Leher']), ('Leher', joints['Leher'], joints['Kepala']), ('Kepala', joints['Kepala'], top)]
for i, (n, a, b) in enumerate(chain):
    e = E.new(n); e.head, e.tail = a, b
    if i: e.parent = E[chain[i - 1][0]]
bpy.ops.object.mode_set(mode='OBJECT')
axis = (joints['Kepala'] - joints['Leher']).normalized()
def weights(p):
    """Bagian kain yang menempel di kepala ikut menoleh; yang menjuntai di bahu tinggal."""
    k = (p - joints['Leher']).dot(axis); far = math.hypot(p.x, p.y - joints['Leher'].y)
    head = smooth(.035, .125, k - .25 * max(0, far - .11)); neck = smooth(-.05, .06, k - .3 * max(0, far - .10)) * (1 - head)
    chest = smooth(joints['Pinggul'].z + .06, joints['Dada'].z + .06, p.z) * smooth(-.42, -.18, p.y) * (1 - head - neck)
    return {'Kepala': head, 'Leher': neck, 'Dada': chest, 'Pinggul': 1 - head - neck - chest}
for o in (body, daster, selendang):
    o.vertex_groups.clear(); G = {n: o.vertex_groups.new(name=n) for n, _, _ in chain}
    for v in o.data.vertices:
        for n, w in weights(v.co).items():
            if w > .001: G[n].add([v.index], w, 'REPLACE')
    o.parent = rig; o.modifiers.new('a', 'ARMATURE').object = rig

if SHOT:
    for n, col, rough in (('KainDaster', (.16, .07, .06), .85), ('KainSelendang', (.42, .37, .30), .9)):
        x = material(n); x.use_nodes = True; p = x.node_tree.nodes['Principled BSDF']; p.inputs['Base Color'].default_value = (*col, 1); p.inputs['Roughness'].default_value = rough
    bed.data.materials.append(material('Alas')); w = bpy.data.worlds.new('w'); scene.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.25, .28, .33, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .5
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); scene.collection.objects.link(c); scene.camera = c; c.data.angle = deg(40)
    def lamp(p, e, col, size): l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'AREA')); l.data.energy = e; l.data.color = col; l.data.size = size; l.location = p; l.rotation_euler = (V((0, 0, .4)) - V(p)).to_track_quat('-Z', 'Y').to_euler(); scene.collection.objects.link(l)
    lamp((-1.6, -1.6, 1.5), 60, (1, .75, .5), .8); lamp((1.8, 1.4, 1.6), 25, (.6, .75, 1), 1)
    scene.cycles.samples = 10; scene.cycles.use_denoising = True; scene.render.resolution_x, scene.render.resolution_y = 460, 520
    look = V((0, -.1, .33))
    for name, pos, yaw in (('belakang', (0.25, 2.0, .75), 0), ('serong', (-1.5, 1.35, .8), 0), ('samping', (2.0, -.6, .7), 0), ('depan', (-.7, -2.0, .8), 0), ('noleh', (.25, 1.5, .8), 38)):
        rig.pose.bones['Kepala'].matrix_basis = M(); bpy.context.view_layer.update()
        b = rig.pose.bones['Kepala']; hh = b.head.copy(); b.matrix = M.Translation(hh) @ M.Rotation(deg(yaw), 4, 'Z') @ M.Translation(-hh) @ b.matrix
        c.location = pos; c.rotation_euler = (look - V(pos)).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = f'{SHOT}/ibu-{name}.png'; bpy.ops.render.render(write_still=True)
    rig.pose.bones['Kepala'].matrix_basis = M()

bpy.ops.object.select_all(action='DESELECT')
for o in (rig, body, daster, selendang): o.select_set(True)
bpy.ops.export_scene.fbx(filepath=f'{OUT}/ibu.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=False, mesh_smooth_type='FACE', use_tspace=False, add_leaf_bones=False, bake_anim=False)
print('INFO selesai')
