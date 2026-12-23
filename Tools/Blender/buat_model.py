"""Model khusus Lantai 7. Jalankan: blender -b -P buat_model.py -- <folder keluaran>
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

def kulkas():
    w, d, h = .72, .72, 1.88
    p = [box('badan', 'cat', (0, .03, h/2 + .02), (w, d - .08, h - .04), .02, segments=4), box('kaki', 'gelap', (0, .03, .03), (w - .06, d - .14, .06))]
    for z0, z1 in ((.07, 1.22), (1.235, h)):
        p.append(box('pintu', 'cat', (0, -d/2 + .035, (z0 + z1)/2), (w, .06, z1 - z0), .022, segments=5))
    for z0, z1 in ((.75, 1.15), (1.3, 1.55)):
        p.append(tube('gagang', 'logam', [(.29, -d/2, z0), (.29, -d/2 - .035, z0 + .03), (.29, -d/2 - .035, z1 - .03), (.29, -d/2, z1)], .011))
    p.append(box('merek', 'logam', (-.2, -d/2 + .003, 1.78), (.14, .006, .03), .002))
    join('Kulkas', p); export('kulkas')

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
    p = [lathe('tiang', 'porselen', [(0, 0), (.13, 0), (.125, .03), (.085, .08), (.075, .35), (.09, .6), (.14, .68)], (0, .06, 0), (1, .9)),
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

reset()
for f in (loker, lemari, pintu, kulkas, wastafel_dapur, wastafel, kloset, bak_mandi, kasur, lampu, puing, rantai, lift, buku, bingkai): f()
