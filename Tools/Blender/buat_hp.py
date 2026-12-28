"""HP tua yang retak dan tangan yang menggenggamnya.
Jalankan: blender -b -P buat_hp.py -- <Tools/Blender/tangan.fbx> <folder keluaran> [folder foto]
Tangannya diambil dari hasil buat_tangan.py (Human Base Meshes, CC0); jarinya dibengkokkan ke tepi HP.
Kerangka kerja: X kanan, Y atas, Z ke arah pemain, asal di tengah HP. Satuan meter."""
import bpy, bmesh, math, os, sys
import numpy as np
from mathutils import Matrix as M, Vector as V

args = sys.argv[sys.argv.index('--') + 1:]
SRC, OUT = args[0], args[1]
SHOT = args[2] if len(args) > 2 else None
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
bpy.ops.import_scene.fbx(filepath=SRC)
old = {o.name: o for o in scene.objects}
hand, arm = old['Tangan'], old['Lengan']
back = M(((1,0,0,0),(0,0,-1,0),(0,1,0,0),(0,0,0,1))).inverted()
for o in (hand, arm):
    o.data.transform(back @ o.matrix_world); o.matrix_world = M()
for n, o in old.items():
    if o not in (hand, arm): bpy.data.objects.remove(o)

W, H, D, R = .0752, .1568, .0088, .0105   # badan HP
SW, SH = .068, .14167                     # layar 0,48 : 1
SY = -.0005                               # layar sedikit di bawah tengah, dahi lebih tebal

def material(name): return bpy.data.materials.get(name) or bpy.data.materials.new(name)
def link(name, me, mat):
    o = bpy.data.objects.new(name, me); scene.collection.objects.link(o); me.materials.append(material(mat))
    for p in me.polygons: p.use_smooth = True
    return o
def apply(o):
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = me
def rounded(w, h, r, seg=10):
    pts = []
    for cx, cy, a in ((w/2-r, h/2-r, 0), (-w/2+r, h/2-r, 90), (-w/2+r, -h/2+r, 180), (w/2-r, -h/2+r, 270)):
        for i in range(seg + 1):
            t = math.radians(a + 90 * i / seg); pts.append((cx + r*math.cos(t), cy + r*math.sin(t)))
    return pts
def slab(name, mat, w, h, r, z0, z1, bevel, at=(0, 0)):
    bm = bmesh.new()
    f = bm.faces.new([bm.verts.new((x + at[0], y + at[1], z0)) for x, y in rounded(w, h, r)])
    up = [e for e in bmesh.ops.extrude_face_region(bm, geom=[f])['geom'] if isinstance(e, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=up, vec=(0, 0, z1 - z0)); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); o = link(name, me, mat)
    b = o.modifiers.new('b', 'BEVEL'); b.width = bevel; b.segments = 3; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(50)
    n = o.modifiers.new('n', 'WEIGHTED_NORMAL'); n.weight = 100
    apply(o); return o
def quad(name, mat, w, h, y, z):
    bm = bmesh.new(); uv = bm.loops.layers.uv.new('UVMap')
    f = bm.faces.new([bm.verts.new((a*w/2, y + b*h/2, z)) for a, b in ((-1,-1),(1,-1),(1,1),(-1,1))])
    for l, c in zip(f.loops, ((0,0),(1,0),(1,1),(0,1))): l[uv].uv = c
    me = bpy.data.meshes.new(name); bm.to_mesh(me); return link(name, me, mat)

parts = [slab('Badan', 'HPLogam', W, H, R, -D/2, D/2 - .0005, .0026),
         slab('Kaca', 'HPKaca', W - .003, H - .003, R - .0014, D/2 - .0012, D/2, .0004),
         slab('Corong', 'HPLogam', .011, .0011, .0005, D/2 - .0002, D/2 + .00012, .00008, (0, H/2 - .0046)),
         slab('Lensa', 'HPLogam', .0027, .0027, .0013, D/2 - .0002, D/2 + .00010, .00005, (-.0125, H/2 - .0046))]
for x, y, h in ((W/2, .030, .011), (-W/2, .040, .009), (-W/2, .027, .009)):
    parts.append(slab('Tombol', 'HPLogam', .0016, h, .0007, -.0012, .0012, .0003, (x, y)))
bpy.ops.object.select_all(action='DESELECT')
for p in parts: p.select_set(True)
bpy.context.view_layer.objects.active = parts[0]; bpy.ops.object.join(); phone = parts[0]; phone.name = 'HP'
screen = quad('Layar', 'HPLayar', SW, SH, SY, D/2 + .0002)
glass = quad('Retak', 'HPRetak', W - .003, H - .003, 0, D/2 + .0004)

# ---------- genggaman ----------
# Tangan tablet: telapak menghadap pemain, jari ke -X, jempol ke +Y. Diputar supaya jarinya agak naik.
TILT = math.radians(float(os.environ.get('TILT', '-10')))
MOVE = V([float(x) for x in os.environ.get('MOVE', '.009,-.014,-.004').split(',')])
undo = (M.Translation((.106, -.066, .010)) @ M.Rotation(math.radians(-22), 4, 'Z')).inverted()
CLOSE = math.radians(float(os.environ.get('CLOSE', '26')))   # telapak merapat ke punggung HP
base = M.Translation(V((W/2, -.018, 0)) + MOVE) @ M.Rotation(CLOSE, 4, 'Y') @ M.Rotation(TILT, 4, 'Z')
for o in (hand, arm): o.data.transform(base @ undo)

X0 = -W/2 + .004                 # mulai menggulung di sini
RIN = D/2 + .0012                # jari-jari sisi dalam gulungan: setebal HP
TURN = math.radians(176)
SHORT = float(os.environ.get('SHORT', '.72'))   # ruas jari memendek saat ditekuk

def palm(bm, start, cell=.003):
    """Tinggi sisi telapak di tiap titik (x, y): yang terdepan di sekitarnya, dihaluskan."""
    P = np.array([v.co for v in bm.verts if v.co.x < start])
    lo = P.min(0) - cell*4; n = ((P.max(0) - lo)/cell + 5).astype(int)
    g = np.full((n[0], n[1]), -np.inf)
    ij = ((P - lo)/cell).astype(int); np.maximum.at(g, (ij[:, 0], ij[:, 1]), P[:, 2])
    def grow(g, dx, dy): return np.max([np.roll(np.roll(g, i, 0), j, 1) for i in range(-dx, dx+1) for j in range(-dy, dy+1)], 0)
    f = grow(g, 1, 2); hole = ~np.isfinite(f)
    while hole.any(): w = grow(f, 1, 1); f[hole] = w[hole]; hole = ~np.isfinite(f)
    for _ in range(3): f = np.mean([np.roll(np.roll(f, i, 0), j, 1) for i in (-1, 0, 1) for j in (-1, 0, 1)], 0)
    def at(x, y):
        u, v = (x - lo[0])/cell - .5, (y - lo[1])/cell - .5; i, j = max(0, min(n[0]-2, int(u))), max(0, min(n[1]-2, int(v))); u -= i; v -= j
        return (f[i, j]*(1-u) + f[i+1, j]*u)*(1-v) + (f[i, j+1]*(1-u) + f[i+1, j+1]*u)*v
    return at

bm = bmesh.new(); bm.from_mesh(hand.data)
near = [e for e in bm.edges if min(v.co.x for v in e.verts) < X0 + .01]
bmesh.ops.subdivide_edges(bm, edges=near, cuts=1, use_grid_fill=True)
REACH = .045                     # telapak ditarik ke punggung HP mulai dari sini
back = [v for v in bm.verts if v.co.x < X0 + REACH and (v.co.x < X0 or v.co.z < -.004)]
inner = palm(bm, X0 + REACH)
print('INFO telapak', [round(inner(X0 + .04 - i*.01, -.02), 3) for i in range(13)])
target = -D/2 - .0006
for v in back:
    p = v.co; top = inner(p.x, p.y); h = top - p.z; s = X0 - p.x
    if s <= 0:
        t = 1 - (p.x - X0)/REACH; v.co.z += (target - top)*t*t*(3 - 2*t); continue
    # Panjang yang sama, lalu melingkar di tepi HP dan menempel di bingkai depan.
    s *= SHORT; h = max(-.002, h); rn = RIN + .0055; t = min(s/rn, TURN); rest = max(0, s - TURN*rn)
    c = target + RIN; rad = RIN + h
    v.co = V((X0 - rad*math.sin(t) - rest*math.cos(TURN), p.y, c - rad*math.cos(t) + rest*math.sin(TURN)))
# Pangkal jari yang ikut ditarik dihaluskan supaya tidak berundak.
soft = [v for v in bm.verts if X0 - .004 < v.co.x < X0 + .04 and v.co.z < 0]
for _ in range(6): bmesh.ops.smooth_vert(bm, verts=soft, factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
bm.to_mesh(hand.data); bm.free()
for o in (hand, arm):
    for p in o.data.polygons: p.use_smooth = True
objs = (phone, screen, glass, hand, arm)
for o in objs: print('INFO', o.name, len(o.data.polygons), [round(x, 3) for x in o.dimensions], [round(min(v.co[i] for v in o.data.vertices), 3) for i in range(3)])

if SHOT:
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); scene.collection.objects.link(c); scene.camera = c
    c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(60); c.data.clip_start = .01
    def lamp(p, e, col, size): l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'AREA')); l.data.energy = e; l.data.color = col; l.data.size = size; l.location = p; l.rotation_euler = (V((.05,-.03,-.2)) - V(p)).to_track_quat('-Z','Y').to_euler(); scene.collection.objects.link(l)
    lamp((-.3, .35, .1), 1.2, (1, .85, .7), .25); lamp((.05, 0, .05), .05, (.6, .8, 1), .1)
    e = material('HPLayar'); e.use_nodes = True; b = e.node_tree.nodes['Principled BSDF']; b.inputs['Emission Color'].default_value = (.1,.2,.3,1); b.inputs['Emission Strength'].default_value = 1
    for n, col, met in (('HPLogam', (.03,.03,.033), 1), ('HPKaca', (.004,.004,.004), 0)):
        x = material(n); x.use_nodes = True; p = x.node_tree.nodes['Principled BSDF']; p.inputs['Base Color'].default_value = (*col, 1); p.inputs['Metallic'].default_value = met; p.inputs['Roughness'].default_value = .35
    for n, col in (('Kulit', (.47,.25,.17)), ('KainLengan', (.05,.055,.065))):
        for x in bpy.data.materials:
            if x.name.startswith(n): x.use_nodes = True; x.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*col, 1)
    glass.hide_render = True
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 8; scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = 800, 450
    for name, tab in (('depan', M.Translation((.02, 0, -.2))), ('kiri', M.Translation((0, 0, -.2)) @ M.Rotation(math.radians(60), 4, 'Y')), ('belakang', M.Translation((0, 0, -.22)) @ M.Rotation(math.radians(180), 4, 'Y'))):
        for o in objs: o.matrix_world = tab
        scene.render.filepath = f'{SHOT}/hp-{name}.png'; bpy.ops.render.render(write_still=True)
    for o in objs: o.matrix_world = M()

for o in objs: o.data.transform(M(((1,0,0,0),(0,0,-1,0),(0,1,0,0),(0,0,0,1)))); o.data.update()
bpy.ops.object.select_all(action='DESELECT')
for o in objs: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=f'{OUT}/hp_tangan.fbx', use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_tspace=False)
print('INFO selesai')
