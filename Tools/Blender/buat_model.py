"""Model khusus Lantai 7. Jalankan: blender -b -P buat_model.py -- <folder keluaran> [nama model ...]
Satuan meter, depan benda menghadap -Y (menjadi +Z di Unity), alas di z=0.
Nama material dicocokkan dengan permukaan di Floor7Setup."""
import bpy, bmesh, math, random, sys, os
from mathutils import Vector, noise, Matrix

OUT = sys.argv[sys.argv.index('--') + 1]
os.makedirs(OUT, exist_ok=True)

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def material(name):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)

def add(bm, name, mat, bevel=0.0, segments=2, smooth=True):
    """bmesh menjadi objek dengan pinggir tumpul."""
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    me.materials.append(material(mat))
    if bevel > 0:
        m = o.modifiers.new('b', 'BEVEL'); m.width = bevel; m.segments = segments; m.limit_method = 'ANGLE'; m.angle_limit = math.radians(40)
    if smooth:
        for p in me.polygons: p.use_smooth = True
        w = o.modifiers.new('w', 'WEIGHTED_NORMAL'); w.weight = 100
    return o

def box(name, mat, center, size, bevel=0.004, rot=None, segments=2):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    m = Matrix.Translation(center) @ (rot.to_4x4() if rot else Matrix()) @ Matrix.Diagonal((*size, 1))
    bmesh.ops.transform(bm, matrix=m, verts=bm.verts)
    return add(bm, name, mat, min(bevel, min(size) * 0.45), segments)

def lathe(name, mat, profile, center=(0, 0, 0), scale=(1, 1), seg=36, bevel=0):
    """Memutar profil (jari-jari, tinggi) mengelilingi sumbu Z."""
    bm = bmesh.new(); rings = []
    for r, z in profile:
        if r <= 1e-5: rings.append([bm.verts.new((center[0], center[1], center[2] + z))]); continue
        rings.append([bm.verts.new((center[0] + r * scale[0] * math.cos(a), center[1] + r * scale[1] * math.sin(a), center[2] + z))
                      for a in (2 * math.pi * i / seg for i in range(seg))])
    for a, b in zip(rings, rings[1:]):
        for i in range(seg):
            j = (i + 1) % seg
            if len(a) == 1 and len(b) == 1: continue
            if len(a) == 1: bm.faces.new((a[0], b[j], b[i]))
            elif len(b) == 1: bm.faces.new((a[i], a[j], b[0]))
            else: bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return add(bm, name, mat, bevel)

def tube(name, mat, points, r, seg=12):
    c = bpy.data.curves.new(name, 'CURVE'); c.dimensions = '3D'; c.bevel_depth = r; c.bevel_resolution = 3; c.use_fill_caps = True
    s = c.splines.new('BEZIER'); s.bezier_points.add(len(points) - 1)
    for p, q in zip(s.bezier_points, points): p.co = q; p.handle_left_type = p.handle_right_type = 'AUTO'
    o = bpy.data.objects.new(name, c); bpy.context.collection.objects.link(o)
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(o)
    n = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(n)
    me.materials.clear(); me.materials.append(material(mat))
    for p in me.polygons: p.use_smooth = True
    return n

def join(name, parts, origin=(0, 0, 0)):
    """Menerapkan modifier, menggabungkan, memberi UV kotak dalam meter, dan memindahkan titik asal."""
    dg = bpy.context.evaluated_depsgraph_get(); bm = bmesh.new(); mats = []
    for o in parts:
        dg.update(); ev = o.evaluated_get(dg); me = bpy.data.meshes.new_from_object(ev)
        me.transform(o.matrix_world)
        mat = o.data.materials[0].name
        if mat not in mats: mats.append(mat)
        for p in me.polygons: p.material_index = mats.index(mat)
        bm.from_mesh(me); bpy.data.meshes.remove(me)
    for o in parts: bpy.data.objects.remove(o)
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            c = l.vert.co
            l[uv].uv = ((c.y, c.z), (c.x, c.z), (c.x, c.y))[ax]
    bmesh.ops.translate(bm, verts=bm.verts, vec=-Vector(origin))
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(material(m))
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    return o

def export(file):
    tris = sum(len(p.vertices) - 2 for o in bpy.data.objects for p in o.data.polygons)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, file + '.fbx'), use_selection=False, axis_forward='-Z', axis_up='Y',
        bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', object_types={'MESH'}, mesh_smooth_type='FACE', use_tspace=False, add_leaf_bones=False)
    print('MODEL', file, tris, 'segitiga', [tuple(round(x, 2) for x in o.dimensions) for o in bpy.data.objects])
    reset()

W, H, D, SL, SH = .75, 2.0, .65, 1.47, 1.63     # ukuran loker sama dengan collider di Unity

def loker():
    t = .02
    p = [box('b', 'loker', (0, D/2 - t/2, H/2), (W, t, H)), box('a', 'loker', (0, 0, H - t/2), (W, D, t)), box('l', 'gelap', (0, 0, .05), (W - .02, D - .02, .1))]
    for s in (-1, 1): p.append(box('s', 'loker', (s*(W/2 - t/2), 0, H/2), (t, D, H)))
    for z in (.45, 1.75): p.append(box('gantungan', 'logam', (0, D/2 - .05, z), (W - .1, .02, .03)))
    join('Badan', p)
    # Pintu: titik asal di engsel (di Unity x negatif, jadi x positif di sini)
    y = -D/2
    q = [box('bawah', 'loker', (0, y, SL/2 + .01), (W - .01, .022, SL - .02), .006), box('atas', 'loker', (0, y, (SH + H)/2), (W - .01, .022, H - SH - .01), .006)]
    for s in (-1, 1): q.append(box('tepi', 'loker', (s*(W/2 - .045), y, (SL + SH)/2), (.08, .022, SH - SL + .02), .003))
    for z0, n in ((.22, 5), (1.72, 4)):                 # lubang angin
        for i in range(n):
            q.append(box('kisi', 'loker', (0, y - .012, z0 + i*.045), (.42, .02, .022), .004, Matrix.Rotation(math.radians(35), 3, 'X')))
    q.append(box('bingkai', 'loker', (0, y - .012, .85), (.52, .008, .62), .003))
    q.append(box('dudukan', 'logam', (-(W/2 - .1), y - .014, 1.05), (.07, .012, .2), .004))
    q.append(tube('gagang', 'logam', [(-(W/2 - .1), y - .02, 1.12), (-(W/2 - .1), y - .055, 1.1), (-(W/2 - .1), y - .055, 1.0), (-(W/2 - .1), y - .02, .98)], .009))
    q.append(box('nomor', 'logam', (0, y - .016, 1.36), (.14, .006, .06), .002))
    join('Pintu', q, origin=(W/2, y, 0)); export('loker')

def lemari():
    t = .03
    p = [box('b', 'kayu', (0, D/2 - t/2, H/2), (W, t, H - .1)), box('a', 'kayu', (0, -.005, H - .06), (W, D, .04)), box('mahkota', 'kayu', (0, -.01, H - .02), (W + .04, D + .03, .05), .015),
         box('l', 'gelap', (0, 0, .1), (W - .02, D - .02, .03)), box('kaki', 'kayu', (0, -D/2 + .03, .05), (W, .03, .1), .008)]
    for s in (-1, 1):
        p.append(box('s', 'kayu', (s*(W/2 - t/2), 0, H/2), (t, D, H - .06)))
        p.append(box('k', 'kayu', (s*(W/2 - .04), D/2 - .05, .05), (.07, .07, .1), .01))
    join('Badan', p)
    y = -D/2; q = []
    for s in (-1, 1): q.append(box('tiang', 'kayu', (s*(W/2 - .05), y, H/2 + .02), (.09, .035, H - .16), .006))
    for z, h in ((.17, .14), (.95, .1), (SL - .02, .07), (SH + .02, .06), (H - .09, .07)): q.append(box('palang', 'kayu', (0, y, z), (W - .1, .033, h), .006))
    for z0, z1 in ((.22, .92), (.98, SL - .04), (SH + .04, H - .11)):
        q.append(box('panel', 'kayu', (0, y + .006, (z0 + z1)/2), (W - .16, .014, z1 - z0), .002))
        q.append(box('timbul', 'kayu', (0, y - .004, (z0 + z1)/2), (W - .27, .016, max(.03, z1 - z0 - .11)), .007))
    q.append(lathe('kenop', 'kuningan', [(0, 0), (.012, 0), (.012, .02), (.022, .03), (.024, .042), (.015, .052), (0, .055)], seg=20))
    q[-1].matrix_world = Matrix.Translation((-(W/2 - .05), y - .015, 1.05)) @ Matrix.Rotation(math.radians(90), 4, 'X')
    bpy.context.view_layer.update()
    join('Pintu', q, origin=(W/2, y, 0)); export('lemari')

def pintu():
    w, h, d = 1.16, 2.16, .045; q = []
    for s in (-1, 1): q.append(box('tiang', 'kayu', (s*(w/2 - .065), 0, h/2), (.13, d, h), .005))
    for z, k in ((.11, .22), (.98, .17), (h - .07, .14)): q.append(box('palang', 'kayu', (0, 0, z), (w - .24, d - .002, k), .005))
    for z0, z1 in ((.21, .9), (1.06, h - .13)):
        q.append(box('panel', 'kayu', (0, 0, (z0 + z1)/2), (w - .25, .018, z1 - z0), .002))
        q.append(box('timbul', 'kayu', (0, 0, (z0 + z1)/2), (w - .4, .034, z1 - z0 - .15), .012))
    kx = -(w/2 - .07)
    for s in (-1, 1):
        q.append(box('pelat', 'kuningan', (kx, s*(d/2 + .003), 1.0), (.045, .006, .2), .003))
        k = lathe('kenop', 'kuningan', [(0, 0), (.012, 0), (.012, .03), (.028, .042), (.031, .056), (.02, .07), (0, .073)], seg=22)
        k.matrix_world = Matrix.Translation((kx, s*(d/2), 1.03)) @ Matrix.Rotation(math.radians(90 if s < 0 else -90), 4, 'X'); q.append(k)
    bpy.context.view_layer.update()
    join('Pintu', q, origin=(w/2, 0, 0))
    # kusen untuk lubang 1,2 x 2,2 m, tebal dinding 0,2 m
    p = []
    for s in (-1, 1):
        p.append(box('jamb', 'kayu', (s*.592, 0, 1.1), (.016, .21, 2.2), .003))
        for f in (-1, 1): p.append(box('lis', 'kayu', (s*.65, f*.108, 1.125), (.1, .018, 2.25), .006))
    p.append(box('ambang', 'kayu', (0, 0, 2.192), (1.2, .21, .016), .003))
    for f in (-1, 1): p.append(box('lis atas', 'kayu', (0, f*.11, 2.25), (1.44, .022, .11), .006))
    join('Kusen', p); export('pintu')

def rongga(w, d, h, t, mat, shelves=(), z=0.0):
    """Badan lemari berongga: punggung di +Y, muka terbuka di -Y."""
    p = [box('punggung', mat, (0, d/2 - t/2, z + h/2), (w, t, h), .003)]
    for s in (-1, 1): p.append(box('sisi', mat, (s*(w/2 - t/2), 0, z + h/2), (t, d, h), .004))
    for y in (z + t/2, z + h - t/2): p.append(box('datar', mat, (0, 0, y), (w - t, d, t), .004))
    for y in shelves: p.append(box('papan', mat, (0, .02, z + y), (w - 2*t, d - .05, .014), .002))
    return p

def kulkas():
    w, d, h = .72, .72, 1.88; split = 1.23; f = -d/2 + .06          # f = muka badan, tempat pintu menempel
    p = [box('kaki', 'gelap', (0, .03, .03), (w - .06, d - .14, .06))]
    for o in rongga(w, d - .06, split - .05, .035, 'cat', (.32, .62, .9), .05): o.location.y += .03; p.append(o)
    for o in rongga(w, d - .06, h - split, .035, 'cat', (.3,), split): o.location.y += .03; p.append(o)
    bpy.context.view_layer.update(); join('Badan', p)
    for name, z0, z1, g0, g1 in (('Pintu', .07, split - .008, .75, 1.15), ('Pintu Atas', split + .008, h, 1.3, 1.55)):
        q = [box('pintu', 'cat', (0, f - .03, (z0 + z1)/2), (w, .055, z1 - z0), .022, segments=5),
             box('karet', 'gelap', (0, f, (z0 + z1)/2), (w - .06, .012, z1 - z0 - .06), .003),
             tube('gagang', 'logam', [(.29, f - .057, g0), (.29, f - .095, g0 + .03), (.29, f - .095, g1 - .03), (.29, f - .057, g1)], .011)]
        if name == 'Pintu': q.append(box('rak', 'cat', (0, f + .05, .35), (w - .14, .07, .09), .01))
        else: q.append(box('merek', 'logam', (-.2, f - .059, 1.78), (.14, .006, .03), .002))
        join(name, q, origin=(-w/2, f, 0)).location = (-w/2, f, 0)
    export('kulkas')

def daun(name, w, z0, z1, y, side, mat, panel, knob=True):
    """Daun pintu lemari kecil; side -1 berengsel di x negatif."""
    cx = side * w/2; q = []
    for s in (-1, 1): q.append(box('tiang', mat, (cx + s*(w/2 - .032), y, (z0 + z1)/2), (.06, .02, z1 - z0), .004))
    for z in (z0 + .03, z1 - .03): q.append(box('palang', mat, (cx, y, z), (w - .1, .019, .06), .004))
    q.append(box('isi', panel, (cx, y + .002, (z0 + z1)/2), (w - .1, .01, z1 - z0 - .1), .002))
    if knob:
        k = lathe('kenop', 'kuningan', [(0, 0), (.007, 0), (.007, .012), (.014, .02), (.012, .03), (0, .033)], seg=16)
        k.matrix_world = Matrix.Translation((cx - side*(w/2 - .032), y - .01, (z0 + z1)/2)) @ Matrix.Rotation(math.radians(90), 4, 'X'); q.append(k)
    bpy.context.view_layer.update(); return q

def lemari_cermin():
    w, d, h = .52, .15, .68
    join('Badan', rongga(w, d, h, .018, 'cat', (.23, .45)))
    join('Pintu', daun('Pintu', w, 0, h, -d/2 - .011, 1, 'cat', 'cermin'), origin=(0, -d/2, 0))
    bpy.data.objects['Pintu'].location = (-w/2, -d/2, 0)          # engsel di tepi kiri
    export('lemari_cermin')

def lemari_kecil():
    w, d, h, leg = .62, .36, .74, .08
    p = rongga(w, d, h - leg, .02, 'cat', (.32,), leg)
    p.append(box('atas', 'kayu', (0, -.005, h + .012), (w + .03, d + .03, .026), .006))
    for sx in (-1, 1):
        for sy in (-1, 1): p.append(box('kaki', 'cat', (sx*(w/2 - .03), sy*(d/2 - .03), leg/2), (.045, .045, leg), .005))
    join('Badan', p)
    for name, s in (('Pintu Kiri', 1), ('Pintu Kanan', -1)):
        join(name, daun(name, w/2 - .003, leg + .01, h - .01, -d/2 - .011, s, 'cat', 'cat'), origin=(0, -d/2, 0))
        bpy.data.objects[name].location = (-s*w/2, -d/2, 0)
    export('lemari_kecil')

def kardus():
    w, d, h, t = .6, .46, .42, .006
    p = [box('alas', 'kardus', (0, 0, t/2), (w, d, t), .001)]
    for s in (-1, 1):
        p.append(box('sisi', 'kardus', (s*(w/2 - t/2), 0, h/2), (t, d, h), .0015)); p.append(box('muka', 'kardus', (0, s*(d/2 - t/2), h/2), (w, t, h), .0015))
    p.append(box('lakban', 'lakban', (0, -d/2 - .0006, h - .06), (.055, .0012, .12), .0002))
    join('Badan', p)
    for name, s in (('Lipat Depan', -1), ('Lipat Belakang', 1)):
        q = [box('daun', 'kardus', (0, -s*d/4, 0), (w, d/2 - .002, t*.7), .001)]
        if s < 0: q.append(box('lakban', 'lakban', (0, d/4, .0028), (.055, d/2 - .01, .0012), .0002))
        join(name, q); bpy.data.objects[name].location = (0, s*d/2, h + .006)
    for name, s in (('Lipat Kiri', -1), ('Lipat Kanan', 1)):
        join(name, [box('daun', 'kardus', (-s*.1, 0, 0), (.2, d - .012, t*.7), .001)]); bpy.data.objects[name].location = (s*w/2, 0, h)
    export('kardus')

def keran(x, y, z, s=1.0):
    return [lathe('pangkal', 'logam', [(0, 0), (.028*s, 0), (.026*s, .012), (.014*s, .02), (.014*s, .06)], (x, y, z), seg=20),
            tube('leher', 'logam', [(x, y, z + .05), (x, y, z + .2*s), (x, y - .07*s, z + .25*s), (x, y - .14*s, z + .2*s), (x, y - .14*s, z + .16*s)], .011*s),
            tube('tuas', 'logam', [(x + .06*s, y, z), (x + .06*s, y, z + .05), (x + .09*s, y - .03, z + .06)], .008*s)]

def wastafel_dapur():
    w, d, h = .74, .72, .88
    p = [box('kabinet', 'kayu', (0, .01, .4), (w, d - .06, .8), .004), box('tendangan', 'gelap', (0, .03, .04), (w - .02, d - .1, .08))]
    for s in (-1, 1):
        p.append(box('pintu', 'kayu', (s*.183, -d/2 + .035, .45), (.355, .022, .64), .006)); p.append(box('panel', 'kayu', (s*.183, -d/2 + .023, .45), (.24, .012, .52), .008))
        p.append(tube('gagang', 'logam', [(s*.05, -d/2 + .022, .55), (s*.05, -d/2 - .005, .56), (s*.05, -d/2 - .005, .66), (s*.05, -d/2 + .022, .67)], .006))
    # permukaan meja berlubang untuk bak cuci
    for x, y, a, b in ((0, -.29, w, .14), (0, .27, w, .18), (-.31, -.02, .12, .42), (.31, -.02, .12, .42)): p.append(box('meja', 'logam', (x, y, h - .03), (a, b, .035), .004))
    for x, y, a, b in ((0, -.215, .5, .012), (0, .175, .5, .012), (-.245, -.02, .012, .4), (.245, -.02, .012, .4)): p.append(box('dinding bak', 'logam', (x, y, h - .13), (a, b, .2), .003))
    p.append(box('dasar', 'logam', (0, -.02, h - .22), (.5, .4, .012), .003)); p += keran(0, .25, h - .012)
    join('Wastafel', p); export('wastafel_dapur')

def wastafel():
    p = [lathe('tiang', 'porselen', [(0, 0), (.13, 0), (.125, .03), (.085, .08), (.075, .35), (.09, .6), (.14, .68), (0, .68)], (0, .06, 0), (1, .9)),
         lathe('mangkuk', 'porselen', [(.05, .64), (.16, .66), (.25, .72), (.285, .79), (.295, .82), (.285, .835), (.262, .83), (.235, .77), (.15, .72), (0, .71)], (0, 0, 0), (1, .82)),
         box('belakang', 'porselen', (0, .22, .8), (.5, .12, .09), .02, segments=4), lathe('saringan', 'logam', [(0, .714), (.022, .714), (.022, .72), (0, .72)], seg=16)]
    p += keran(0, .2, .84, .85); join('Wastafel', p); export('wastafel')

def kloset():
    p = [lathe('kaki', 'porselen', [(0, 0), (.15, 0), (.145, .04), (.11, .12), (.12, .22), (.17, .32), (.2, .38), (.2, .4), (.165, .4), (.13, .3), (.05, .22), (0, .21)], (0, -.09, 0), (.95, 1.25)),
         box('sambungan', 'porselen', (0, .2, .24), (.22, .3, .3), .05, segments=5), box('tangki', 'porselen', (0, .29, .62), (.42, .18, .38), .03, segments=5),
         box('tutup tangki', 'porselen', (0, .285, .82), (.45, .21, .035), .012, segments=3), box('tombol', 'logam', (.12, .19, .74), (.06, .02, .02), .005)]
    p.append(lathe('dudukan', 'cat', [(.13, .4), (.21, .4), (.215, .412), (.205, .425), (.14, .425), (.13, .415), (.13, .4)], (0, -.09, 0), (.95, 1.22)))
    t = lathe('tutup', 'cat', [(0, 0), (.2, 0), (.21, .01), (.2, .02), (0, .025)], (0, 0, 0), (.95, 1.2))
    t.matrix_world = Matrix.Translation((0, .17, .64)) @ Matrix.Rotation(math.radians(96), 4, 'X'); p.append(t); bpy.context.view_layer.update()
    join('Kloset', p); export('kloset')

def bak_mandi():
    # sisi panjang sejajar Y, sama dengan collider 0,8 x 1,5 m
    prof = [(.0, .10), (.62, .10), (.80, .16), (.93, .40), (.97, .52), (1.0, .55), (1.03, .55), (1.045, .535), (1.0, .46), (.9, .2), (.8, .1), (0, .06)]
    bm = bmesh.new(); seg = 56; rings = []
    for r, z in prof:
        ring = []
        for i in range(seg):
            a = 2*math.pi*i/seg; c, s = math.cos(a), math.sin(a); e = .42
            ring.append(bm.verts.new((.375*r*abs(c)**e*math.copysign(1, c), .72*r*abs(s)**e*math.copysign(1, s), z)) if r > 0 else None)
        rings.append(ring if r > 0 else [bm.verts.new((0, 0, z))])
    for a, b in zip(rings, rings[1:]):
        for i in range(seg):
            j = (i+1) % seg
            if len(a) == 1: bm.faces.new((a[0], b[i], b[j]))
            elif len(b) == 1: bm.faces.new((a[i], a[j], b[0]))
            else: bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    p = [add(bm, 'bak', 'porselen')]
    for x in (-.26, .26):
        for y in (-.52, .52): p.append(lathe('kaki', 'kuningan', [(0, 0), (.035, 0), (.03, .03), (.02, .06), (.04, .14)], (x, y, 0), seg=16))
    p += keran(0, .69, .53, .9); join('Bak', p); export('bak_mandi')

def cloth(name, mat, x0, x1, y0, y1, z, drop, seed, amp=.012, n=46):
    """Selimut: rata di atas, jatuh di sisi, dengan kerutan."""
    bm = bmesh.new(); grid = []
    for i in range(n + 1):
        row = []
        for j in range(n + 1):
            u = (i/n*2 - 1)*1.0; w = (x1 - x0)/2; full = w + drop; s = u*full; x = max(-w, min(w, s)); over = abs(s) - w
            y = y0 + (y1 - y0)*j/n; k = noise.noise(Vector((s*5 + seed, y*4, seed)))
            zz = z + amp*k + amp*1.4*noise.noise(Vector((s*14, y*3 + seed, 2)))
            if over > 0: zz = z - over; x += math.copysign(.018 + .02*abs(noise.noise(Vector((y*7, seed, 1)))) * over/drop, s)
            row.append(bm.verts.new(((x0 + x1)/2 + x, y, zz)))
        grid.append(row)
    for i in range(n):
        for j in range(n): bm.faces.new((grid[i][j], grid[i+1][j], grid[i+1][j+1], grid[i][j+1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if sum(f.normal.z for f in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    o = add(bm, name, mat); m = o.modifiers.new('tebal', 'SOLIDIFY'); m.thickness = .012; m.offset = 1
    return o

def bantal(x, y, z, a, b, h, seed):
    bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=24, y_segments=18, size=.5)
    top = bm.faces[:]; ret = bmesh.ops.duplicate(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:]); low = {v for v in ret['geom'] if isinstance(v, bmesh.types.BMVert)}
    for v in bm.verts:
        u, w = v.co.x*2, v.co.y*2; f = ((1 - u**4)*(1 - w**4))**.45 if abs(u) < 1 and abs(w) < 1 else 0
        v.co = (x + v.co.x*a*(1 - .06*w*w), y + v.co.y*b*(1 - .06*u*u), z + (h/2)*f*(-1 if v in low else 1) + .008*noise.noise(Vector((u*3, w*3, seed))))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.002); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return add(bm, 'bantal', 'seprai')

def kasur():
    # kepala ranjang di +Y (menempel dinding), collider 1,2 x 2,1 m
    p = [box('kepala', 'kayu', (0, 1.02, .5), (1.2, .05, 1.0), .015), box('ujung', 'kayu', (0, -1.02, .3), (1.2, .05, .6), .015), box('hias', 'kayu', (0, .99, .72), (.9, .02, .3), .01)]
    for s in (-1, 1): p.append(box('sisi', 'kayu', (s*.575, 0, .25), (.04, 2.0, .16), .006))
    for x in (-.57, .57):
        for y in (-1.02, 1.02): p.append(box('kaki', 'kayu', (x, y, .1), (.07, .07, .2), .008))
    p.append(box('matras', 'seprai', (0, 0, .4), (1.08, 1.94, .2), .05, segments=5)); p.append(bantal(0, .74, .57, .7, .42, .15, 3))
    p.append(cloth('selimut', 'selimut', -.55, .55, -.99, .45, .515, .24, 7)); join('Kasur', p); export('kasur')

def lampu():
    p = [box('rumah', 'cat', (0, 0, -.02), (.72, .27, .04), .012, segments=3)]
    for s in (-1, 1): p.append(box('ujung', 'cat', (s*.345, 0, -.05), (.03, .25, .06), .008))
    join('Rumah', p)
    bm = bmesh.new(); n = 14; rows = []
    for x in (-.33, .33): rows.append([bm.verts.new((x, -.11*math.cos(math.pi*i/n), -.035 - .045*math.sin(math.pi*i/n))) for i in range(n+1)])
    for i in range(n): bm.faces.new((rows[0][i], rows[0][i+1], rows[1][i+1], rows[1][i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if sum(f.normal.z for f in bm.faces) > 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    join('Kaca', [add(bm, 'kaca', 'lampu')]); export('lampu')

def batu(rng, r, c):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=r); s = rng.random()*50
    planes = [Vector((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 1))).normalized() for _ in range(9)]
    for v in bm.verts:
        for n in planes:                              # dipangkas bidang acak supaya bersudut seperti pecahan
            d = v.co.dot(n) - r*.62
            if d > 0: v.co -= n*d
        v.co += v.co.normalized()*r*.12*noise.noise(v.co/r*2 + Vector((s, 0, 0)))
    v = Matrix.Translation(c) @ Matrix.Rotation(rng.random()*6, 4, (rng.random(), rng.random(), rng.random() + .1)) @ Matrix.Diagonal((1.2, .9, .75, 1))
    bmesh.ops.transform(bm, matrix=v, verts=bm.verts); return add(bm, 'batu', 'batu', smooth=False)

def puing():
    for k in range(3):
        rng = random.Random(40 + k); p = []
        for i in range(16):
            r = .17*(1 - i/22)*rng.uniform(.6, 1.1); a = rng.random()*6.28; dist = (rng.random()**.6)*(.18 + i*.022)
            p.append(batu(rng, r, (math.cos(a)*dist*1.3, abs(math.sin(a))*dist*-.8 + .1, r*.45)))
        join('Puing', p); export(f'puing_{"abc"[k]}')

def rantai():
    p = []; r, R, L = .006, .022, .03
    for i in range(18):
        pts = 20; bm = bmesh.new(); rings = []
        for j in range(pts):
            a = 2*math.pi*j/pts; c = Vector((R*.62*math.cos(a), 0, R*math.sin(a) + math.copysign(L*.35, math.sin(a)) if abs(math.sin(a)) > .01 else R*math.sin(a)))
            nrm = Vector((math.cos(a), 0, math.sin(a))); rings.append([bm.verts.new(c + (nrm*math.cos(b) + Vector((0, 1, 0))*math.sin(b))*r) for b in (2*math.pi*q/8 for q in range(8))])
        for a, b in zip(rings, rings[1:] + rings[:1]):
            for q in range(8): bm.faces.new((a[q], a[(q+1) % 8], b[(q+1) % 8], b[q]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bmesh.ops.transform(bm, matrix=Matrix.Translation((0, 0, -.03 - i*.056)) @ Matrix.Rotation(math.radians(90*(i % 2) + 6*i), 4, 'Z'), verts=bm.verts)
        p.append(add(bm, 'mata', 'logam'))
    p.append(tube('kait', 'logam', [(0, 0, -1.03), (0, 0, -1.1), (.05, 0, -1.17), (0, 0, -1.22), (-.05, 0, -1.18)], .009)); join('Rantai', p); export('rantai')

def lift():
    w, h = .79, 2.18; p = [box('daun', 'logam', (0, 0, h/2 + .01), (w, .05, h), .004)]
    for f in (-1, 1):
        for x in (-.2, 0, .2): p.append(box('alur', 'logam', (x, f*.027, h/2 + .01), (.15, .008, h - .24), .003))
    join('Daun Lift', p); export('daun_lift')

def buku():
    # deretan buku untuk rak, menghadap -Y
    rng = random.Random(9); p = []; x = -.3
    while x < .3:
        w, h, d = rng.uniform(.018, .05), rng.uniform(.17, .25), rng.uniform(.13, .17); tilt = rng.choice((0, 0, 0, 0, .12))
        p.append(box('buku', rng.choice(('buku_a', 'buku_b', 'buku_c')), (x + w/2, 0, h/2), (w, d, h), .003, Matrix.Rotation(tilt, 3, 'Y'))); x += w + .002 + tilt*.18
    join('Buku', p); export('buku')

def bingkai():
    # foto keluarga; bidang 'foto' memakai UV 0-1
    w, h = .5, .62; p = []
    for s in (-1, 1):
        p.append(box('b', 'kayu', (s*(w/2 - .02), 0, h/2), (.045, .035, h), .008)); p.append(box('b', 'kayu', (0, 0, h/2 + s*(h/2 - .02)), (w - .04, .035, .045), .008))
    p.append(box('punggung', 'gelap', (0, .008, h/2), (w - .04, .01, h - .04)))
    join('Bingkai', p)
    me = bpy.data.meshes.new('Foto'); a, b = w/2 - .04, h/2 - .04
    me.from_pydata([(-a, 0, h/2 - b), (a, 0, h/2 - b), (a, 0, h/2 + b), (-a, 0, h/2 + b)], [], [(0, 1, 2, 3)]); uv = me.uv_layers.new()
    for l, c in zip(uv.data, ((0, 0), (1, 0), (1, 1), (0, 1))): l.uv = c
    me.materials.append(material('foto')); o = bpy.data.objects.new('Foto', me); bpy.context.collection.objects.link(o); export('bingkai')

def kabin():
    """Bagian dalam lift untuk cutscene: 1,7 x 1,6 x 2,25 m, pintu di depan (-Y), asal di tengah lantai."""
    w, d, h, dw, dh = 1.7, 1.6, 2.25, 1.1, 2.05; p = []
    for i in range(3):
        x = (i - 1) * w / 3; p.append(box('b', 'lift', (x, d/2 + .03, h/2), (w/3 - .012, .06, h - .2), .008))
        for s in (-1, 1): p.append(box('s', 'lift', (s*(w/2 + .03), (i - 1)*d/3, h/2), (.06, d/3 - .012, h - .2), .008))
    p.append(box('celah', 'gelap', (0, d/2 + .06, h/2), (w, .04, h)))
    for s in (-1, 1):
        p.append(box('celah', 'gelap', (s*(w/2 + .06), 0, h/2), (.04, d + .1, h)))
        p.append(box('lis', 'logam', (s*(w/2 - .004), 0, .05), (.012, d, .1), .003))
        p.append(box('tiang', 'lift', (s*(w/2 - (w - dw)/4), -d/2 - .02, h/2), ((w - dw)/2, .06, h), .006))
        p.append(box('kusen', 'logam', (s*(dw/2 + .012), -d/2 - .02, dh/2), (.024, .1, dh), .004))
    p += [box('lis', 'logam', (0, d/2 - .004, .05), (w, .012, .1), .003), box('ambang', 'lift', (0, -d/2 - .02, (dh + h)/2), (dw, .06, h - dh), .006), box('kusen', 'logam', (0, -d/2 - .02, dh + .012), (dw + .048, .1, .024), .004)]
    join('Dinding', p)
    q = [box('alas', 'lantai_lift', (0, -.03, -.03), (w, d + .16, .06), .002), box('rel', 'logam', (0, -d/2 - .03, .002), (dw, .05, .006), .002)]
    join('Lantai', q)
    q = [box('atap', 'lift', (0, 0, h + .03), (w + .1, d + .16, .06), .004)]
    for s in (-1, 1): q += [box('r', 'logam', (s*.44, 0, h - .012), (.03, .72, .03), .004), box('r', 'logam', (0, s*.36, h - .012), (.91, .03, .03), .004)]
    join('Plafon', q)
    join('Lampu', [box('kaca', 'lampu', (0, 0, h - .008), (.85, .69, .012), .003)])
    q = [tube('pegangan', 'logam', [(-w/2 + .12, d/2 - .075, .92), (w/2 - .12, d/2 - .075, .92)], .019)]
    for x in (-.6, 0, .6): q.append(tube('siku', 'logam', [(x, d/2 - .075, .92), (x, d/2, .90)], .011))
    for s in (-1, 1):
        q.append(tube('pegangan', 'logam', [(s*(w/2 - .075), -d/2 + .35, .92), (s*(w/2 - .075), d/2 - .16, .92)], .019))
        for y in (-.35, .5): q.append(tube('siku', 'logam', [(s*(w/2 - .075), y, .92), (s*(w/2), y, .90)], .011))
    join('Pegangan', q)
    # Panel tombol di tiang kanan (dilihat dari dalam, menghadap pintu), menghadap ke dalam (+Y).
    x0, y0 = -(w/2 - (w - dw)/4), -d/2 + .012
    q = [box('pelat', 'logam', (x0, y0, 1.22), (.2, .014, .62), .005), box('layar', 'gelap', (x0, y0 + .007, 1.46), (.13, .006, .06), .002)]
    for x, z in ((-.07, .95), (.07, .95), (-.07, 1.49), (.07, 1.49)): q.append(sekrup(x0 + x, y0 + .007, z))
    join('Panel', q)
    for i in range(6): join(f'Tombol{i + 1}', tombol(x0 + (.038 if i % 2 == 0 else -.038), y0 + .007, 1.18 + (i//2)*.082))
    join('TombolLD', tombol(x0, y0 + .007, 1.085))
    # Kotak angka di atas pintu, sedikit menunduk ke penumpang.
    join('Angka', [box('kotak', 'logam', (0, -d/2 + .03, dh + .11), (.34, .06, .13), .008), box('kaca', 'gelap', (0, -d/2 + .062, dh + .11), (.29, .004, .095), .001)])
    lw, lh = dw/2 + .006, dh + .012; q = [box('daun', 'logam', (0, 0, lh/2), (lw, .035, lh), .003)]
    for f in (-1, 1):
        for x in (-.14, .14): q.append(box('alur', 'logam', (x, f*.019, lh/2), (.24, .006, lh - .2), .003))
    join('Daun', q); export('kabin')

def sekrup(x, y, z):
    o = lathe('sekrup', 'gelap', ((0, .003), (.005, .003), (.006, 0)), seg=10); o.matrix_world = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(-90), 4, 'X'); return o

def tombol(x, y, z):
    ring = lathe('cincin', 'logam', ((.0205, .0), (.0215, .006), (.0255, .006), (.0265, 0)), seg=32); cap = lathe('tutup', 'tombol', ((0, .0085), (.0165, .0085), (.0195, .006), (.0195, 0)), seg=32)
    for o in (ring, cap): o.matrix_world = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(-90), 4, 'X')
    return [ring, cap]

def jendela():
    """Kusen untuk bukaan 1,5 x 1,3 m; asal di tengah bawah bukaan."""
    w, h, t = 1.5, 1.3, .16; p = []
    for s in (-1, 1): p.append(box('t', 'kayu_gelap', (s*(w/2 - .03), 0, h/2), (.06, t, h), .006))
    p += [box('a', 'kayu_gelap', (0, 0, h - .03), (w, t, .06), .006), box('b', 'kayu_gelap', (0, .03, .02), (w + .14, t + .12, .04), .01)]
    for x in (-w/4, w/4): p.append(box('m', 'kayu_gelap', (x, .02, h/2), (.032, .045, h - .1), .005))
    p += [box('m', 'kayu_gelap', (0, .02, h/2), (.075, .055, h - .1), .006), box('m', 'kayu_gelap', (0, .02, h*.68), (w - .1, .045, .032), .005)]
    join('Kusen', p); export('jendela')

def tirai():
    """Satu lembar tirai 0,62 x 2 m yang menggantung, dengan lipatan melebar ke bawah; asal di tengah atas."""
    def lembar(name, seed, width):
        bm = bmesh.new(); nx, nz, H = 150, 40, 2.0; rows = []; rng = random.Random(seed); ph = [rng.uniform(0, 6.28) for _ in range(4)]
        for j in range(nz + 1):
            v = j / nz; rows.append([])
            for i in range(nx + 1):
                u = i / nx; amp = .028 + .022 * v; k = u * 2 * math.pi
                y = amp * (math.sin(k * 7 + ph[0] + .5 * math.sin(v * 2.2 + ph[1])) + .35 * math.sin(k * 11.5 + ph[2] + v * 1.3))
                x = (u - .5) * width * (1 + .10 * v) + .012 * math.sin(k * 7 + ph[3]) + .02 * v * v * math.sin(ph[1])
                rows[-1].append(bm.verts.new((x, y, -H * v)))
        for a, b in zip(rows, rows[1:]):
            for i in range(nx): bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
        o = add(bm, name, 'tirai'); s = o.modifiers.new('s', 'SOLIDIFY'); s.thickness = .003; return o
    join('Kiri', [lembar('a', 3, .62)]); join('Kanan', [lembar('b', 8, .50)])
    q = [tube('batang', 'logam', [(-1.02, 0, .03), (1.02, 0, .03)], .012)]
    for x in (-1.03, 1.03): q.append(lathe('bola', 'logam', ((0, .0), (.016, .008), (.022, .024), (.016, .04), (0, .048)), (x, 0, .006), seg=16))
    for x in (-.93, .93): q.append(tube('kait', 'logam', [(x, 0, .02), (x, .12, .02)], .008))
    join('Batang', q); export('tirai')

def hidangan():
    """Makan malam yang sudah disiapkan: piring bertutup tudung saji, gelas, dan obat."""
    join('Piring', [lathe('p', 'porselen', ((0, .006), (.07, .006), (.085, .012), (.125, .024), (.128, .021), (.088, .006), (.07, 0), (0, 0)), seg=48),
                    lathe('nasi', 'nasi', ((0, .046), (.02, .045), (.045, .036), (.062, .018), (.066, .006)), (.02, .01, 0), seg=28)])
    ring = [(.182, 0), (.19, .004), (.19, .014), (.182, .018)]
    dome = [(.18*math.cos(a), .016 + .125*math.sin(a)) for a in (math.radians(5 + 85*i/14) for i in range(15))]
    q = [lathe('tepi', 'rotan_tua', ring + [ring[0]], seg=56), lathe('kubah', 'rotan', dome, seg=56), lathe('pegangan', 'rotan_tua', ((0, .172), (.011, .170), (.016, .160), (.009, .150), (.013, .141), (0, .139)), seg=20)]
    for i in range(12):
        a = 2*math.pi*i/12; q.append(tube('rusuk', 'rotan_tua', [((r + .002)*math.cos(a), (r + .002)*math.sin(a), z + .001) for r, z in dome[::2]], .0016, 6))
    join('Tudung', q)
    join('Gelas', [lathe('g', 'kaca', ((.026, .003), (.028, 0), (.034, .11), (.0318, .11), (.0262, .006), (0, .006)), seg=36)])
    join('Air', [lathe('a', 'air', ((0, .078), (.0305, .078), (.0265, .007), (0, .007)), seg=30)])
    q = [lathe('botol', 'amber', ((0, 0), (.021, 0), (.0235, .003), (.0235, .052), (.017, .061), (.0155, .066), (0, .066)), seg=30), lathe('tutup', 'cat', ((.0175, .064), (.0185, .066), (.0185, .081), (.0165, .083), (0, .083)), seg=24),
         lathe('label', 'cat', ((.0239, .014), (.0239, .044)), seg=30)]
    q.append(box('strip', 'logam', (.075, -.012, .002), (.075, .032, .0015), .0006, Matrix.Rotation(.5, 3, 'Z')))
    for i in range(10):
        v = Matrix.Rotation(.5, 3, 'Z') @ Vector((-.029 + (i % 5)*.0145, -.0075 + (i//5)*.015, 0)); q.append(lathe('pil', 'cat', ((0, .0035), (.0035, .003), (.0048, .0005), (.0048, 0)), (.075 + v.x, -.012 + v.y, .0027), seg=12))
    join('Obat', q); export('hidangan')

def baterai():
    """Satu baterai senter yang rebah di sepanjang sumbu X."""
    r, L, e = .019, .07, .0022
    turn = Matrix.Translation((-L/2, 0, r)) @ Matrix.Rotation(math.radians(90), 4, 'Y')
    q = [lathe('badan', 'baterai', ((0, .0006), (r*.86, .0006), (r - e, .0002), (r, e), (r, L*.70)), seg=40),
         lathe('cincin', 'baterai_cincin', ((r + .00025, L*.70), (r + .00025, L - .006), (r - e, L - .0035), (r*.80, L - .0032)), seg=40),
         lathe('tutup', 'logam', ((r*.80, L - .0036), (r*.42, L - .0036), (r*.40, L - .001), (r*.36, L), (0, L)), seg=32),
         lathe('alas', 'logam', ((0, 0), (r*.72, 0), (r*.80, .0012)), seg=32)]
    for o in q: o.matrix_world = turn
    bpy.context.view_layer.update()
    join('Baterai', q); export('baterai')

reset()
ALL = (loker, lemari, pintu, kulkas, lemari_cermin, lemari_kecil, kardus, wastafel_dapur, wastafel, kloset, bak_mandi, kasur, lampu, puing, rantai, lift, buku, bingkai, kabin, jendela, tirai, hidangan, baterai)
only = sys.argv[sys.argv.index('--') + 2:]                       # nama model tertentu saja, kalau disebut
for f in ALL:
    if not only or f.__name__ in only: f()
