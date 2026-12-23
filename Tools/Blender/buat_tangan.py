"""Tablet peta dan tangan yang memegangnya.
Jalankan: blender -b -P buat_tangan.py -- <human_base_meshes_bundle.blend> <folder keluaran> [folder foto]
Sumber tangan: Human Base Meshes, Blender Studio (CC0), objek GEO-body_male_realistic.
Kerangka kerja: X kanan, Y atas, Z ke arah pemain, asal di tengah tablet. Satuan meter."""
import bpy, bmesh, math, os, sys
from mathutils import Matrix as M, Vector as V, noise

args = sys.argv[sys.argv.index('--') + 1:]
SRC, OUT = args[0], args[1]
SHOT = args[2] if len(args) > 2 else None
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

W, H, D, R = .184, .252, .0072, .015      # badan tablet
SW, SH = .1674, .2232                     # layar 3:4

def material(name): return bpy.data.materials.get(name) or bpy.data.materials.new(name)

def link(name, me, mat=None, smooth=True):
    o = bpy.data.objects.new(name, me); scene.collection.objects.link(o)
    if mat: me.materials.append(material(mat))
    for p in me.polygons: p.use_smooth = smooth
    return o

def apply(o):
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    o.modifiers.clear(); o.data = me

# ---------- tablet ----------
def rounded(w, h, r, seg=10):
    pts = []
    for cx, cy, a in ((w/2-r, h/2-r, 0), (-w/2+r, h/2-r, 90), (-w/2+r, -h/2+r, 180), (w/2-r, -h/2+r, 270)):
        for i in range(seg + 1):
            t = math.radians(a + 90 * i / seg); pts.append((cx + r*math.cos(t), cy + r*math.sin(t)))
    return pts

def slab(name, mat, w, h, r, z0, z1, bevel):
    bm = bmesh.new()
    f = bm.faces.new([bm.verts.new((x, y, z0)) for x, y in rounded(w, h, r)])
    up = [e for e in bmesh.ops.extrude_face_region(bm, geom=[f])['geom'] if isinstance(e, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=up, vec=(0, 0, z1 - z0)); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); o = link(name, me, mat)
    b = o.modifiers.new('b', 'BEVEL'); b.width = bevel; b.segments = 3; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(50)
    n = o.modifiers.new('n', 'WEIGHTED_NORMAL'); n.weight = 100
    apply(o); return o

parts = [slab('Badan', 'TabletLogam', W, H, R, -D/2, D/2 - .0004, .0022),
         slab('Kaca', 'TabletKaca', W - .0036, H - .0036, R - .0016, D/2 - .001, D/2, .0003)]
for x, y, w, h in ((W/2, .07, .0016, .014), (W/2, .05, .0016, .014), (-.06, H/2, .012, .0016)):
    parts.append(slab('Tombol', 'TabletLogam', w, h, .0007, -.0011, .0011, .0003)); parts[-1].data.transform(M.Translation((x, y, 0)))
bm = bmesh.new(); bmesh.ops.create_circle(bm, cap_ends=True, segments=20, radius=.0016, matrix=M.Translation((0, H/2 - .0076, D/2 + .00005)))
me = bpy.data.meshes.new('Kamera'); bm.to_mesh(me); parts.append(link('Kamera', me, 'TabletLogam'))
bpy.ops.object.select_all(action='DESELECT')
for p in parts: p.select_set(True)
bpy.context.view_layer.objects.active = parts[0]; bpy.ops.object.join(); tablet = parts[0]; tablet.name = 'Tablet'

bm = bmesh.new(); uv = bm.loops.layers.uv.new('UVMap')
f = bm.faces.new([bm.verts.new((x*SW/2, y*SH/2, D/2 + .00025)) for x, y in ((-1,-1),(1,-1),(1,1),(-1,1))])
for l, c in zip(f.loops, ((0,0),(1,0),(1,1),(0,1))): l[uv].uv = c
me = bpy.data.meshes.new('Layar'); bm.to_mesh(me); screen = link('Layar', me, 'TabletLayar')

# ---------- tangan ----------
with bpy.data.libraries.load(SRC) as (s, d): d.objects = ['GEO-body_male_realistic']
body = d.objects[0]; scene.collection.objects.link(body); body.matrix_world = M()
for m in body.modifiers: m.levels = m.render_levels = m.total_levels
apply(body)
bm = bmesh.new(); bm.from_mesh(body.data); bpy.data.objects.remove(body)
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.x > -.27 or v.co.z > 1.06 or v.co.z < .62 or (v.co.x > -.33 and v.co.z < .85)], context='VERTS')
seed = min(bm.verts, key=lambda v: v.co.y if v.co.z < .85 else 9)
keep, todo = {seed}, [seed]
while todo:
    for e in todo.pop().link_edges:
        for v in e.verts:
            if v not in keep: keep.add(v); todo.append(v)
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in keep], context='VERTS')
# Ujung jari menunjuk ke -X, jempol ke +Y, telapak menghadap pemain; asal di sela jempol.
bm.transform(M(((0,0,1,0),(0,-1,0,0),(1,0,0,0),(0,0,0,1))) @ M.Translation((.3695, .125, -.845)))

WRIST, CUFF, END = .055, .075, .205
def fold(p):
    """Lipatan kain lengan baju."""
    n = noise.noise(V((p.x*34, p.y*16, p.z*16))) + .5*noise.noise(V((p.x*70+9, p.y*30, p.z*30)))
    return .0085 + .0045*n + .012*max(0, min(1, (p.x - CUFF)/.12))
sleeve = bm.copy()
bmesh.ops.delete(sleeve, geom=[v for v in sleeve.verts if v.co.x < CUFF], context='VERTS')
sleeve.normal_update()
for v, n in [(v, v.normal.copy()) for v in sleeve.verts]: v.co += n * fold(v.co)
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.x > CUFF + .03], context='VERTS')

def mesh(b, name, mat, tris):
    me = bpy.data.meshes.new(name); b.to_mesh(me); me.materials.clear(); me.uv_layers and [me.uv_layers.remove(l) for l in list(me.uv_layers)]
    o = link(name, me, mat)
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, tris / (2*len(me.polygons)))
    apply(o)
    for p in o.data.polygons: p.use_smooth = True
    return o
hand = mesh(bm, 'Tangan', 'Kulit', 16000)
arm = mesh(sleeve, 'Lengan', 'KainLengan', 7000)
s = arm.modifiers.new('s', 'SOLIDIFY'); s.thickness = .0028; s.offset = -1; apply(arm)

place = M.Translation((.106, -.066, .010)) @ M.Rotation(math.radians(-22), 4, 'Z')
for o in (hand, arm):
    o.data.transform(place)
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.01); bpy.ops.object.mode_set(mode='OBJECT')

# ---------- tekstur yang dipanggang ----------
def skin():
    m = material('Kulit'); m.use_nodes = True; t = m.node_tree; N, L = t.nodes, t.links; b = N['Principled BSDF']
    def tex(scale, detail): n = N.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = detail; co = N.get('co') or N.new('ShaderNodeTexCoord'); co.name = 'co'; L.new(co.outputs['Object'], n.inputs['Vector']); return n
    def ramp(src, stops):
        r = N.new('ShaderNodeValToRGB'); L.new(src, r.inputs['Fac']); e = r.color_ramp.elements
        for i, (p, c) in enumerate(stops):
            x = e[i] if i < 2 else e.new(p); x.position = p; x.color = (*c, 1)
        return r.outputs['Color']
    def mix(kind, fac, a, c): n = N.new('ShaderNodeMix'); n.data_type = 'RGBA'; n.blend_type = kind; n.inputs['Factor'].default_value = fac; L.new(a, n.inputs['A']); L.new(c, n.inputs['B']); return n.outputs['Result']
    base = ramp(tex(38, 4).outputs['Fac'], [(.3, (.40, .205, .135)), (.7, (.53, .30, .205))])
    blotch = ramp(tex(120, 5).outputs['Fac'], [(.35, (.86, .80, .78)), (.65, (1, 1, 1))])
    crease = ramp(N.new('ShaderNodeNewGeometry').outputs['Pointiness'], [(.44, (.50, .36, .32)), (.52, (1, 1, 1))])
    color = mix('MULTIPLY', .8, mix('MULTIPLY', .9, base, blotch), crease)
    L.new(color, b.inputs['Base Color'])
    v = N.new('ShaderNodeTexVoronoi'); v.inputs['Scale'].default_value = 900; L.new(N['co'].outputs['Object'], v.inputs['Vector'])
    bump = N.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = .35; bump.inputs['Distance'].default_value = .0005
    L.new(v.outputs['Distance'], bump.inputs['Height']); L.new(bump.outputs['Normal'], b.inputs['Normal'])

def cloth():
    m = material('KainLengan'); m.use_nodes = True; t = m.node_tree; N, L = t.nodes, t.links; b = N['Principled BSDF']
    co = N.new('ShaderNodeTexCoord'); n = N.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 60; n.inputs['Detail'].default_value = 6; L.new(co.outputs['Object'], n.inputs['Vector'])
    r = N.new('ShaderNodeValToRGB'); L.new(n.outputs['Fac'], r.inputs['Fac']); r.color_ramp.elements[0].color = (.030, .034, .042, 1); r.color_ramp.elements[1].color = (.075, .082, .098, 1); L.new(r.outputs['Color'], b.inputs['Base Color'])
    w = N.new('ShaderNodeTexWave'); w.inputs['Scale'].default_value = 420; w.bands_direction = 'DIAGONAL'; L.new(co.outputs['Object'], w.inputs['Vector'])
    bump = N.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = .5; bump.inputs['Distance'].default_value = .0006; L.new(w.outputs['Color'], bump.inputs['Height']); L.new(bump.outputs['Normal'], b.inputs['Normal'])
skin(); cloth()

scene.render.engine = 'CYCLES'; scene.cycles.samples = 4
def bake(o, file, kind, size):
    img = bpy.data.images.new(file, size, size); 
    if kind == 'NORMAL': img.colorspace_settings.name = 'Non-Color'
    t = o.data.materials[0].node_tree; n = t.nodes.new('ShaderNodeTexImage'); n.image = img; t.nodes.active = n
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    scene.render.bake.margin = 6
    if kind == 'DIFFUSE': bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'})
    else: bpy.ops.object.bake(type=kind)
    img.filepath_raw = f'{OUT}/{file}.png'; img.file_format = 'PNG'; img.save(); t.nodes.remove(n)
bake(hand, 'tangan_warna', 'DIFFUSE', 1024); bake(hand, 'tangan_normal', 'NORMAL', 1024)
bake(arm, 'lengan_warna', 'DIFFUSE', 512); bake(arm, 'lengan_normal', 'NORMAL', 512)
for o in (tablet, screen, hand, arm): print('INFO', o.name, len(o.data.polygons), [round(x, 3) for x in o.dimensions])

if SHOT:
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); scene.collection.objects.link(c); scene.camera = c
    c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(60); c.data.clip_start = .01
    def lamp(p, e, col, size): l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'AREA')); l.data.energy = e; l.data.color = col; l.data.size = size; l.location = p; l.rotation_euler = (V((.17,-.08,-.42)) - V(p)).to_track_quat('-Z','Y').to_euler(); scene.collection.objects.link(l)
    lamp((-.4, .5, -.1), 1.5, (1, .8, .6), .3); lamp((.1, -.02, -.3), .12, (.6, .8, 1), .1)
    e = material('TabletLayar'); e.use_nodes = True; e.node_tree.nodes['Principled BSDF'].inputs['Emission Color'].default_value = (.1,.2,.3,1); e.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 1
    for n, col, met in (('TabletLogam', (.05,.05,.055), 1), ('TabletKaca', (.004,.004,.004), 0)):
        x = material(n); x.use_nodes = True; p = x.node_tree.nodes['Principled BSDF']; p.inputs['Base Color'].default_value = (*col, 1); p.inputs['Metallic'].default_value = met; p.inputs['Roughness'].default_value = .3
    tab = M.Translation((.17, -.062, -.40)) @ M.Rotation(math.radians(-10), 4, 'X') @ M.Rotation(math.radians(-12), 4, 'Y')
    for o in (tablet, screen, hand, arm): o.matrix_world = tab
    scene.cycles.samples = 24; scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = 1280, 720; scene.render.filepath = f'{SHOT}/w.png'; bpy.ops.render.render(write_still=True)
    for o in (tablet, screen, hand, arm): o.matrix_world = M()

# Kerangka kerja menjadi kerangka model lain: depan -Y, atas Z.
for o in (tablet, screen, hand, arm): o.data.transform(M(((1,0,0,0),(0,0,-1,0),(0,1,0,0),(0,0,0,1)))); o.data.update()
bpy.ops.object.select_all(action='DESELECT')
for o in (tablet, screen, hand, arm): o.select_set(True)
bpy.ops.export_scene.fbx(filepath=f'{OUT}/tablet_tangan.fbx', use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_tspace=False)
print('INFO selesai')
