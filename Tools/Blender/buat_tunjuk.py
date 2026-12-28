"""Tangan yang menunjuk, untuk menekan tombol lift di cutscene.
Jalankan: blender -b -P buat_tunjuk.py -- <Tools/Blender/tangan.fbx> <folder keluaran> [folder foto]
Tangannya sama dengan tangan yang memegang HP. Hasil: ujung telunjuk di titik asal, menunjuk ke -Y (+Z di Unity)."""
import bpy, bmesh, math, os, sys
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
undo = (M.Translation((.106, -.066, .010)) @ M.Rotation(math.radians(-22), 4, 'Z')).inverted()
for o in (hand, arm): o.data.transform(undo @ back @ o.matrix_world); o.matrix_world = M()
for n, o in old.items():
    if o not in (hand, arm): bpy.data.objects.remove(o)
# Kerangka kerja: jari ke -X, jempol ke +Y, telapak ke +Z.

bm = bmesh.new(); bm.from_mesh(hand.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
def clusters(x):
    """Bagian-bagian terpisah di depan x; jari dipisahkan oleh selanya."""
    left, out = {v for v in bm.verts if v.co.x < x}, []
    while left:
        seed = left.pop(); part, todo = {seed}, [seed]
        while todo:
            for e in todo.pop().link_edges:
                for v in e.verts:
                    if v in left: left.remove(v); part.add(v); todo.append(v)
        if len(part) > 60: out.append(part)
    return out
tip = min(v.co.x for v in bm.verts); cut = None
for i in range(120):
    x = tip + .002 * i; c = clusters(x)
    if len(c) >= 4 and min(min(v.co.x for v in p) for p in c) < tip + .05: cut = x
fingers = sorted(clusters(cut), key=lambda p: -sum(v.co.y for v in p) / len(p))
# Jempol bisa ikut terbawa; empat jari adalah yang ujungnya paling jauh.
fingers = sorted(sorted(fingers, key=lambda p: min(v.co.x for v in p))[:4], key=lambda p: -sum(v.co.y for v in p) / len(p))
print('INFO potong', round(cut, 3), [(len(p), round(min(v.co.x for v in p), 3), round(sum(v.co.y for v in p)/len(p), 3)) for p in fingers])

def curl(part, joints, root):
    """Menekuk jari di sepanjang garis tengahnya, dengan sudut di tiap ruas."""
    end = min(v.co.x for v in part); L = root - end; mid = sum(v.co.z for v in part) / len(part)
    soft = .007
    def angle(s): return sum(math.radians(a) * max(0, min(1, (s - at * L + soft) / (2 * soft))) for at, a in joints)
    N = 200; path = [(0., 0.)]
    for i in range(N):
        a = angle((i + .5) / N * L); x, z = path[-1]; path.append((x + math.cos(a) * L / N, z + math.sin(a) * L / N))
    for v in part:
        s = max(0, min(L, root - v.co.x)); i = min(N, round(s / L * N)); a = angle(s); h = v.co.z - mid
        extra = (root - v.co.x) - s
        x, z = path[i]
        v.co.x, v.co.z = root - (x + extra * math.cos(a) - h * math.sin(a)), mid + z + extra * math.sin(a) + h * math.cos(a)
curl(fingers[0], [(.02, 9), (.45, 13), (.75, 6)], cut)
for k, p in enumerate(fingers[1:]): curl(p, [(.0, 62 + 5*k), (.40, 92), (.72, 48)], cut)
near = [v for v in bm.verts if abs(v.co.x - cut) < .012]
for _ in range(5): bmesh.ops.smooth_vert(bm, verts=near, factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
bm.normal_update(); bm.to_mesh(hand.data)
point = min((v.co for v in fingers[0]), key=lambda c: c.x).copy(); bm.free()

# -X menjadi -Y (ke depan), telapak ke bawah sedikit miring ke dalam.
turn = M.Rotation(math.radians(32), 4, 'Y') @ M(((0,1,0,0),(1,0,0,0),(0,0,-1,0),(0,0,0,1)))
for o in (hand, arm):
    o.data.transform(turn @ M.Translation(-point)); o.data.update()
    for p in o.data.polygons: p.use_smooth = True
    print('INFO', o.name, len(o.data.polygons), [round(min(v.co[i] for v in o.data.vertices), 3) for i in range(3)], [round(max(v.co[i] for v in o.data.vertices), 3) for i in range(3)])

if SHOT:
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); scene.collection.objects.link(c); scene.camera = c; c.data.angle = math.radians(45); c.data.clip_start = .01
    look = V((0, .12, 0))
    def lamp(p, e, col, size): l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'AREA')); l.data.energy = e; l.data.color = col; l.data.size = size; l.location = p; l.rotation_euler = (look - V(p)).to_track_quat('-Z','Y').to_euler(); scene.collection.objects.link(l)
    lamp((-.3, -.2, .5), 3, (1, .85, .7), .25); lamp((.4, .3, .1), 1, (.6, .8, 1), .3)
    for n, col in (('Kulit', (.47,.25,.17)), ('KainLengan', (.05,.055,.065))):
        for x in bpy.data.materials:
            if x.name.startswith(n): x.use_nodes = True; x.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*col, 1)
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 8; scene.cycles.use_denoising = True; scene.render.resolution_x, scene.render.resolution_y = 520, 420
    for name, pos in (('atas', (0, .55, .30)), ('samping', (.5, .1, .02)), ('bawah', (-.35, -.05, -.35))):
        c.location = pos; c.rotation_euler = (look - V(pos)).to_track_quat('-Z', 'Y').to_euler(); scene.render.filepath = f'{SHOT}/tunjuk-{name}.png'; bpy.ops.render.render(write_still=True)

bpy.ops.object.select_all(action='DESELECT')
for o in (hand, arm): o.select_set(True)
bpy.ops.export_scene.fbx(filepath=f'{OUT}/tangan_tunjuk.fbx', use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_tspace=False)
print('INFO selesai')
