using System.Collections.Generic;
using System.Linq;
using SeventhFloor;
using UnityEditor;
using UnityEngine;

// Perabot yang bisa dibuka: daftar bagian yang bergerak pada tiap model, engselnya, dan tempat isinya.
// Di semua model, sumbu Z mengarah ke depan sebelum perabotnya diputar.
public static partial class Floor7Setup
{
    enum Move
    {
        /// <summary>Berayun pada titik asal bagiannya.</summary>
        Door,
        /// <summary>Ditarik ke depan sejauh sebagian besar dalamnya.</summary>
        Drawer,
        /// <summary>Terangkat, berengsel di tepi belakang bawah.</summary>
        Lid,
        /// <summary>Daun kardus, berengsel di tepi luarnya.</summary>
        Flap,
        /// <summary>Bergeser ke balik pintu di sebelahnya.</summary>
        Slide
    }

    class Opening
    {
        public string Label, Sound = "BukaKayu", CloseSound = "TutupKayu";
        /// <summary>Sebutan lacinya, dan suaranya bila bukan kayu.</summary>
        public string Drawer = "laci", DrawerSound = "TarikLaci";
        public (string node, Move move, float amount)[] Parts;
        /// <summary>Sebutan bagian yang berbeda dari perabotnya.</summary>
        public Dictionary<string, string> Names = new Dictionary<string, string>();
        /// <summary>Muka laci saat tertutup. Beberapa model dibuat dengan laci yang sedikit terbuka.</summary>
        public float Front = float.NaN;
        /// <summary>Model dibuat dengan tutup terbuka sebesar ini.</summary>
        public float AuthoredOpen;
        /// <summary>Bagian model yang dibuang karena hanya cocok untuk satu pose.</summary>
        public string Drop;
        /// <summary>Bagian yang menempel di tutupnya, misalnya gerendel. Tanpa ini ia tertinggal melayang saat tutupnya dibuka.</summary>
        public string OnLid;
        /// <summary>Bagian yang menyalakan lampu dalam saat terbuka.</summary>
        public string Lit;
        /// <summary>Barang remeh di balik pintu atau tutupnya.</summary>
        public Pool Things = new Pool();
    }

    /// <summary>Barang yang tidak bisa diambil, supaya isi perabotnya terasa pernah dipakai orang.</summary>
    class Pool
    {
        public string[] Thick = { }, Flat = { };
    }

    static int clutterSeed;

    static readonly string[] Papers = { "office_notepads#a4_a", "office_notepads#a4_b", "office_notepads#note_sheet", "office_notepads#yellow_sheet", "office_notepads#sticky_sheet",
        "postcard_set_01#postcard_01", "postcard_set_01#postcard_04", "postcard_set_01#postcard_07", "postcard_set_01#postcard_11", "postcard_set_01#postcard_14" };
    static readonly Pool DrawerThings = new Pool { Thick = new[] { "office_notepads#note_stack", "office_notepads#yellow_pad", "office_notepads#sticky_stack", "cassette_player#tape", "fish_knife" }, Flat = Papers };
    static readonly Pool Cupboard = new Pool { Thick = new[] { "can_rusted", "jug_01", "ceramic_vase_01", "wooden_bowl_02", "cleaner_tin_01", "cassette_player" }, Flat = Papers };
    static readonly Pool Wardrobe = new Pool { Thick = new[] { "throw_pillows_01#pillow01", "alarm_clock_01", "carved_wooden_elephant", "wicker_basket_02", "ceramic_vase_01" }, Flat = Papers };
    static readonly Pool Food = new Pool { Thick = new[] { "can_rusted", "jug_01", "wooden_bowl_02", "plastic_bottle_gallon" } };
    static readonly Pool Cleaning = new Pool { Thick = new[] { "cleaner_tin_01", "bleach_bottle", "all_purpose_cleaner", "lubricant_spray" } };
    static readonly Pool Tools = new Pool { Thick = new[] { "pipe_wrench~", "lubricant_spray~", "oil_tin", "can_rusted" } };
    static readonly Pool Loose = new Pool { Flat = Papers };

    static Opening Of(string label, string sound, params (string, Move, float)[] parts) => new Opening { Label = label, Sound = sound, Parts = parts };

    static Opening With(Pool things, Opening o)
    {
        o.Things = things;
        return o;
    }

    static IEnumerable<(string, Move, float)> Drawers(string name, int count) => Enumerable.Range(1, count).Select(i => ($"{name}{i}", Move.Drawer, 0f));

    static readonly Dictionary<string, Opening> Openings = new Dictionary<string, Opening>
    {
        ["GothicCommode_01"] = Of("bufet", "BukaKayu", Drawers("door0", 3).ToArray()),
        ["GothicCabinet_01"] = With(Wardrobe, Of("lemari", "BukaKayu", ("door1", Move.Door, 105), ("door2", Move.Door, 105), ("door3", Move.Door, 95), ("door4", Move.Door, 95))),
        ["painted_wooden_cabinet"] = new Opening
        {
            Things = Cupboard,
            Label = "lemari", Front = 0.25f,
            Parts = new[] { ("door_01", Move.Door, 105f), ("door_02", Move.Door, 105f) }.Concat(Drawers("drawer_0", 2)).ToArray()
        },
        ["painted_wooden_cabinet_02"] = new Opening { Things = Cupboard, Label = "lemari", Front = 0.35f, Parts = new[] { ("door", Move.Door, 105f), ("drawer", Move.Drawer, 0f) } },
        ["painted_wooden_nightstand"] = Of("laci", "BukaKayu", ("drawer", Move.Drawer, 0)),
        ["vintage_wooden_drawer_01"] = new Opening { Label = "laci", Front = 0.47f, Parts = Drawers("drawer0", 6).ToArray() },
        ["chinese_cabinet"] = With(Cupboard, Of("lemari", "BukaKayu", new[] { ("door_01", Move.Door, 105f), ("door_02", Move.Door, 105f) }.Concat(Drawers("drawer_0", 2)).ToArray())),
        ["modern_wooden_cabinet"] = With(Cupboard, Of("lemari TV", "BukaKayu", ("door_r", Move.Slide, 1.08f))),
        ["metal_office_desk"] = new Opening { Label = "meja", Drawer = "laci meja", DrawerSound = "TarikLaciLogam", Parts = Drawers("drawer_0", 6).ToArray() },
        ["metal_tool_chest"] = new Opening { Things = Tools, Label = "peti perkakas", Sound = "BukaLogam", AuthoredOpen = 90, Drop = "hinge", Parts = new[] { ("lid", Move.Lid, 100f) } },
        ["metal_toolbox"] = With(Tools, Of("kotak perkakas", "BukaLogam", ("lid", Move.Lid, 100))),
        ["medical_box"] = With(Loose, Of("kotak obat", "BukaLogam", ("lid", Move.Lid, 105))),
        ["wooden_crate_01"] = new Opening { Things = Tools, Label = "peti", OnLid = "latch", Parts = new[] { ("lid", Move.Lid, 75f) } },
        ["wooden_crate_02"] = With(Tools, Of("peti", "BukaKayu", ("lid", Move.Lid, 75))),
        ["old_military_crate"] = Of("peti tentara", "BukaKayu", ("lid_a", Move.Lid, 105)),
        ["kulkas"] = new Opening
        {
            Things = Food,
            Label = "kulkas", Sound = "BukaKulkas", Lit = "Pintu", Names = { ["Pintu Atas"] = "freezer" },
            Parts = new[] { ("Pintu", Move.Door, 110f), ("Pintu Atas", Move.Door, 100f) }
        },
        ["lemari_cermin"] = With(Cleaning, Of("lemari cermin", "BukaKayu", ("Pintu", Move.Door, 110))),
        ["lemari_kecil"] = With(Cleaning, Of("lemari", "BukaKayu", ("Pintu Kiri", Move.Door, 105), ("Pintu Kanan", Move.Door, 105))),
        ["kardus"] = With(Cupboard, Of("kardus", "BukaKardus", ("Lipat Depan", Move.Flap, 150), ("Lipat Belakang", Move.Flap, 150), ("Lipat Kiri", Move.Flap, 140), ("Lipat Kanan", Move.Flap, 140))),
    };

    /// <summary>Semua bagian model buatan sendiri, pada tempatnya masing-masing.</summary>
    static GameObject Whole(string file, Transform parent)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{Floor7Art.Root}/Custom/{file}.fbx");
        var nodes = source.GetComponentsInChildren<MeshFilter>();
        if (nodes.Length == 1) return Part(file, null, parent);
        var root = Group(parent, file);
        foreach (var n in nodes) Part(file, n.name, root, source.transform.InverseTransformPoint(n.transform.position));
        return root.gameObject;
    }

    partial class RoomSketch
    {
        /// <summary>Perabot berikutnya tidak bisa dibuka, misalnya karena ada barang di atas tutupnya.</summary>
        public bool Sealed;

        class Piece
        {
            public string Node;
            public Move Move;
            public Transform Hinge;
            /// <summary>Ukurannya saat tertutup.</summary>
            public Bounds Box;
            public Searchable.Part Part;
        }

        /// <summary>
        /// Membagi perabot menjadi bagian yang dibuka sendiri-sendiri: tiap laci, tiap pasang pintu, dan tiap tutup.
        /// </summary>
        void MakeSearchable(string model, Transform holder, GameObject go, GameObject solid)
        {
            string id = model.Split('#')[0];
            bool skip = Sealed;
            Sealed = false;
            if (skip || !Openings.TryGetValue(id, out var o)) return;
            if (PrefabUtility.IsPartOfPrefabInstance(go)) PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var space = go.transform;
            var nodes = go.GetComponentsInChildren<MeshFilter>().ToList();
            if (o.Drop != null)
            {
                foreach (var n in nodes.Where(n => n.name.Contains(o.Drop))) Object.DestroyImmediate(n.gameObject);
                nodes.RemoveAll(n => n == null);
            }
            // Nama bagian adalah akhir nama simpulnya; model Blender Studio dan buatan sendiri sama-sama begitu.
            MeshFilter Node(string part) => nodes.FirstOrDefault(n => n.name == part || n.name.EndsWith("_" + part))
                ?? throw new System.InvalidOperationException($"{model}: bagian {part} tidak ada di {string.Join(", ", nodes.Select(n => n.name))}");
            var moving = o.Parts.Select(p => Node(p.node)).ToList();
            var still = nodes.Where(n => !moving.Contains(n)).ToList();
            var body = still[0];

            var pieces = new List<Piece>();
            for (int i = 0; i < moving.Count; i++)
            {
                var (name, move, amount) = o.Parts[i];
                var node = moving[i].transform;
                // Pintu dan tutup yang dibuat setengah terbuka dirapatkan dulu.
                if ((move == Move.Door || move == Move.Lid) && node.parent == body.transform.parent) node.localRotation = body.transform.localRotation;
                var b = LocalBounds(node.gameObject, space);
                var pivot = space.InverseTransformPoint(node.position);
                if (move == Move.Drawer && !float.IsNaN(o.Front)) { node.position += space.TransformVector(0, 0, o.Front - b.max.z); b = LocalBounds(node.gameObject, space); }
                if (move == Move.Lid) pivot = new Vector3(b.center.x, b.min.y, b.min.z);
                var hinge = Group(space, "Engsel " + name, pivot);
                node.SetParent(hinge, true);
                if (move == Move.Lid && o.OnLid != null)
                {
                    foreach (var n in still.Where(n => n.name.Contains(o.OnLid))) n.transform.SetParent(hinge, true);
                    still.RemoveAll(n => n.transform.parent == hinge);
                }
                var part = new Searchable.Part { hinge = hinge };
                switch (move)
                {
                    case Move.Door: part.turn = new Vector3(0, b.center.x > pivot.x ? -amount : amount, 0); break;
                    case Move.Slide: part.slide = new Vector3(b.center.x < 0 ? amount : -amount, 0, -0.03f); break;
                    case Move.Drawer: part.slide = new Vector3(0, 0, Mathf.Clamp(b.size.z * 0.62f, 0.12f, 0.42f)); break;
                    case Move.Lid: part.turn = new Vector3(-amount, 0, 0); break;
                    case Move.Flap:
                        part.turn = Mathf.Abs(pivot.z) > Mathf.Abs(pivot.x) ? new Vector3(pivot.z > 0 ? amount : -amount, 0, 0) : new Vector3(0, 0, pivot.x > 0 ? -amount : amount);
                        break;
                }
                if (move == Move.Lid && o.AuthoredOpen > 0)
                {
                    hinge.localRotation = Quaternion.Euler(o.AuthoredOpen, 0, 0);
                    b = LocalBounds(node.gameObject, space);
                }
                pieces.Add(new Piece { Node = name, Move = move, Hinge = hinge, Box = b, Part = part });
            }

            // Collider padatnya mengikuti perabot yang tertutup rapat, supaya muka tiap laci tidak tertutup olehnya.
            var closed = LocalBounds(go, space);
            solid.transform.SetPositionAndRotation(space.TransformPoint(closed.center), space.rotation);
            solid.transform.localScale = Vector3.Scale(closed.size, space.lossyScale);

            // Sepasang pintu di ketinggian yang sama membuka ruang yang sama, begitu juga semua daun kardus.
            var groups = new List<List<Piece>>();
            foreach (var p in pieces)
            {
                var g = p.Move == Move.Drawer ? null : groups.FirstOrDefault(other => other[0].Move == Move.Flap || other[0].Move != Move.Drawer
                    && Mathf.Min(other[0].Box.max.y, p.Box.max.y) - Mathf.Max(other[0].Box.min.y, p.Box.min.y) > -0.001f + 0.5f * Mathf.Min(other[0].Box.size.y, p.Box.size.y));
                if (g == null) groups.Add(g = new List<Piece>());
                g.Add(p);
            }
            var speaker = Speaker(holder, 11f);
            var surfaces = still.Select(Probe).ToList();
            foreach (var g in groups)
            {
                var first = g[0];
                bool drawer = first.Move == Move.Drawer, lid = first.Move == Move.Lid || first.Move == Move.Flap;
                var part = Group(space, first.Node).gameObject.AddComponent<Searchable>();
                foreach (var p in g) p.Hinge.SetParent(part.transform, true);
                part.label = o.Names.TryGetValue(first.Node, out var own) ? own : drawer ? o.Drawer : o.Label;
                part.body = holder;
                part.front = space;
                part.frontOnly = !lid;
                part.solid = solid.GetComponent<Collider>();
                part.parts = g.Select(p => p.Part).ToArray();
                part.seconds = drawer ? 0.5f : 0.75f;
                part.noise = drawer ? Noise.Drawer : Noise.Search;
                part.audioSource = speaker;
                part.openClip = Clip((drawer ? o.DrawerSound : o.Sound) + ".wav");
                part.closeClip = Clip((drawer ? o.DrawerSound.Replace("Tarik", "Dorong") : o.CloseSound) + ".wav");
                part.gaze = drawer ? DrawerGaze(first, closed) : lid ? LidGaze(part.transform, g, closed) : DoorGaze(part.transform, g, closed);
                var slots = drawer ? DrawerSlots(first, closed) : lid ? LidSlots(part.transform, surfaces, still, closed) : DoorSlots(part.transform, g, surfaces, closed);
                if (slots.Count == 0) throw new System.InvalidOperationException($"{model}/{first.Node}: tidak ada alas untuk isinya");
                part.slots = slots.Select(l => Clutter(part, l.slot, drawer ? DrawerThings : o.Things, l.headroom * space.lossyScale.y)).ToArray();
                if (o.Lit != first.Node) continue;
                part.inner = Group(space, "Lampu Dalam", new Vector3(0, 1.08f, 0.12f)).gameObject.AddComponent<Light>();
                part.inner.type = LightType.Point;
                part.inner.color = new Color(0.86f, 0.95f, 1f);
                part.inner.range = 2.6f;
                part.inner.intensity = 1.6f;
                part.inner.enabled = false;
            }
            foreach (var c in surfaces) Object.DestroyImmediate(c);
            IgnoreNavMesh(go);
        }

        static BoxCollider Trigger(Transform on, Bounds inSpace, Transform space)
        {
            var c = on.gameObject.AddComponent<BoxCollider>();
            c.isTrigger = true;
            c.center = on.InverseTransformPoint(space.TransformPoint(inSpace.center));
            c.size = inSpace.size;
            return c;
        }

        static Bounds Between(Vector3 min, Vector3 max)
        {
            var b = new Bounds();
            b.SetMinMax(min, max);
            return b;
        }

        // Semua daerah tatap sedikit menonjol dari collider padatnya, supaya tatapan pemain mengenainya lebih dulu.
        static BoxCollider DrawerGaze(Piece p, Bounds closed) =>
            Trigger(p.Hinge, Between(p.Box.min, new Vector3(p.Box.max.x, p.Box.max.y, Mathf.Max(p.Box.max.z, closed.max.z) + 0.015f)), p.Hinge.parent);

        static BoxCollider DoorGaze(Transform part, List<Piece> doors, Bounds closed)
        {
            var mouth = doors[0].Box;
            foreach (var p in doors)
            {
                mouth.Encapsulate(p.Box);
                // Daun pintunya ikut berayun, jadi pintu yang terbuka juga bisa ditatap untuk menutupnya.
                Trigger(p.Hinge, Between(p.Box.min, new Vector3(p.Box.max.x, p.Box.max.y, closed.max.z + 0.015f)), part);
            }
            float back = Mathf.Max(closed.min.z, closed.max.z - 0.3f);
            return Trigger(part, Between(new Vector3(mouth.min.x, mouth.min.y, back), new Vector3(mouth.max.x, mouth.max.y, closed.max.z + 0.01f)), part);
        }

        static BoxCollider LidGaze(Transform part, List<Piece> lids, Bounds closed)
        {
            foreach (var p in lids) if (p.Move == Move.Lid) Trigger(p.Hinge, LocalBounds(p.Hinge.gameObject, p.Hinge), p.Hinge);
            closed.Expand(0.08f);
            return Trigger(part, closed, part);
        }

        static MeshCollider Probe(MeshFilter mesh)
        {
            var c = mesh.gameObject.AddComponent<MeshCollider>();
            c.sharedMesh = mesh.sharedMesh;
            return c;
        }

        /// <summary>Mencari bidang datar di bawah satu titik, lalu melebarkannya selama permukaannya tetap rata.</summary>
        static (Vector3 at, Vector2 half)? Level(Transform space, List<MeshCollider> surfaces, Vector3 top, float halfX, float halfZ, float reach)
        {
            float? Height(float x, float z)
            {
                var ray = new Ray(space.TransformPoint(top.x + x, top.y, top.z + z), -space.up);
                float? best = null;
                foreach (var c in surfaces)
                    if (c.Raycast(ray, out var hit, reach * space.lossyScale.y))
                    {
                        float y = space.InverseTransformPoint(hit.point).y;
                        if (best == null || y > best) best = y;
                    }
                return best;
            }
            Physics.SyncTransforms();
            if (!(Height(0, 0) is float level)) return null;
            const int Steps = 8;
            float dx = halfX / Steps, dz = halfZ / Steps;
            int left = 0, right = 0, near = 0, far = 0;
            bool Flat(int x, int z) => Height(x * dx, z * dz) is float y && Mathf.Abs(y - level) < 0.006f;
            bool Column(int x) => Enumerable.Range(-far, far + near + 1).All(z => Flat(x, z));
            bool Row(int z) => Enumerable.Range(-left, left + right + 1).All(x => Flat(x, z));
            for (bool grown = true; grown;)
            {
                grown = false;
                if (right < Steps && Column(right + 1)) { right++; grown = true; }
                if (left < Steps && Column(-left - 1)) { left++; grown = true; }
                if (near < Steps && Row(near + 1)) { near++; grown = true; }
                if (far < Steps && Row(-far - 1)) { far++; grown = true; }
            }
            return (new Vector3(top.x + (right - left) * dx / 2, level, top.z + (near - far) * dz / 2), new Vector2((right + left) * dx, (near + far) * dz) / 2);
        }

        /// <summary>Bidang terluas pada papan teratas yang terkena dari beberapa titik awal.</summary>
        static (Vector3 at, Vector2 half)? Widest(Transform space, List<MeshCollider> surfaces, IEnumerable<Vector3> tops, float halfX, float halfZ, float reach)
        {
            var found = tops.Select(t => Level(space, surfaces, t, halfX, halfZ, reach)).Where(l => l != null).Select(l => l.Value).ToList();
            if (found.Count == 0) return null;
            float highest = found.Max(l => l.at.y);
            var wide = found.Where(l => l.half.x * l.half.y > 0.0012f).ToList();
            if (wide.Count > 0) highest = wide.Max(l => l.at.y);
            else wide = found;
            return wide.Where(l => l.at.y > highest - 0.01f).OrderByDescending(l => l.half.x * l.half.y).First();
        }

        static Searchable.Slot Place(Transform parent, Transform space, (Vector3 at, Vector2 half) level)
        {
            var point = Group(parent, "Isi");
            point.SetPositionAndRotation(space.TransformPoint(level.at), space.rotation);
            return new Searchable.Slot { point = point, space = level.half * space.lossyScale.x };
        }

        /// <summary>Dasar laci, di bagian yang terlihat setelah ditarik.</summary>
        static List<(Searchable.Slot slot, float headroom)> DrawerSlots(Piece p, Bounds closed)
        {
            var space = p.Hinge.parent;
            var probes = p.Hinge.GetComponentsInChildren<MeshFilter>().Select(Probe).ToList();
            float back = Mathf.Max(p.Box.min.z, closed.max.z - p.Part.slide.z) + 0.02f, front = p.Box.max.z - 0.02f;
            var level = Level(space, probes, new Vector3(p.Box.center.x, p.Box.max.y + 0.01f, (back + front) / 2), p.Box.extents.x, (front - back) / 2, p.Box.size.y + 0.02f);
            foreach (var c in probes) Object.DestroyImmediate(c);
            return level == null ? new List<(Searchable.Slot, float)>() : new List<(Searchable.Slot, float)> { (Place(p.Hinge, space, level.Value), p.Box.size.y * 0.65f) };
        }

        /// <summary>Semua papan di balik tiap daun pintu, dari atas ke bawah.</summary>
        static List<(Searchable.Slot slot, float headroom)> DoorSlots(Transform part, List<Piece> doors, List<MeshCollider> surfaces, Bounds closed)
        {
            var slots = new List<(Searchable.Slot, float)>();
            foreach (var d in doors)
            {
                float ceiling = d.Box.max.y, from = ceiling - 0.01f;
                // Rak bisa mulai agak ke dalam, jadi dicoba dari beberapa kedalaman.
                var insets = new[] { 0.12f, 0.17f, 0.24f, 0.32f, 0.4f }.Where(i => i < closed.size.z * 0.75f || i == 0.12f).ToArray();
                while (from > d.Box.min.y)
                {
                    if (!(Widest(part, surfaces, insets.Select(i => new Vector3(d.Box.center.x, from, closed.max.z - Mathf.Min(i, closed.size.z * 0.5f))), d.Box.extents.x - 0.02f, 0.11f, from - d.Box.min.y + 0.12f) is (Vector3, Vector2) level)) break;
                    // Celah sempit antara dua papan tidak terlihat dari luar.
                    if (ceiling - level.Item1.y > 0.1f) slots.Add((Place(part, part, level), ceiling - level.Item1.y - 0.04f));
                    ceiling = level.Item1.y;
                    from = ceiling - 0.02f;
                }
            }
            return slots;
        }

        static List<(Searchable.Slot slot, float headroom)> LidSlots(Transform part, List<MeshCollider> surfaces, List<MeshFilter> still, Bounds closed)
        {
            float top = still.Max(n => LocalBounds(n.gameObject, part).max.y);
            // Di tengah kotak perkakas ada palang pegangan, jadi dicoba juga di depan dan belakangnya.
            var tops = new[] { 0f, 0.4f, -0.4f }.Select(z => new Vector3(closed.center.x, top + 0.01f, closed.center.z + z * closed.extents.z));
            var level = Widest(part, surfaces, tops, closed.extents.x, closed.extents.z, closed.size.y + 0.1f);
            return level == null ? new List<(Searchable.Slot, float)>() : new List<(Searchable.Slot, float)> { (Place(part, part, level.Value), top - level.Value.at.y - 0.02f) };
        }

        /// <summary>
        /// Barang sehari-hari di sekitar tempat isi: yang tebal di pinggir, yang tipis menjadi alas.
        /// Tempat isinya menyempit seperlunya, jadi kunci tidak pernah menembus barang lain.
        /// </summary>
        static Searchable.Slot Clutter(Searchable part, Searchable.Slot slot, Pool things, float headroom)
        {
            var rng = new System.Random(clutterSeed++);
            var made = new List<GameObject>();
            var holder = slot.point.parent;
            void Keep(GameObject go, Vector3 at, float yaw)
            {
                go.transform.SetPositionAndRotation(at, slot.point.rotation * Quaternion.Euler(0, yaw, 0));
                go.transform.SetParent(holder, true);
                go.SetActive(false);
                made.Add(go);
            }
            for (int n = rng.Next(3); n > 0 && things.Thick.Length > 0; n--)
            {
                var go = Scrap(things.Thick[rng.Next(things.Thick.Length)]);
                if (go == null) continue;
                bool across = rng.Next(2) == 0;
                var size = RenderBounds(go).extents;
                float x = across ? size.z : size.x, z = across ? size.x : size.z;
                if (z > slot.space.y + 0.015f || slot.space.x - x < 0.1f || size.y * 2 > headroom) { Object.DestroyImmediate(go); continue; }
                float side = rng.Next(2) * 2 - 1, depth = Mathf.Max(0, slot.space.y - z) * ((float)rng.NextDouble() * 2 - 1);
                Keep(go, slot.point.position + slot.point.right * (side * (slot.space.x - x)) + slot.point.forward * depth, (across ? 90 : 0) + rng.Next(2) * 180 + rng.Next(-5, 6));
                slot.space.x -= x + 0.006f;
                slot.point.position -= slot.point.right * (side * (x + 0.006f));
            }
            for (int n = rng.Next(3), layer = 0; n > 0 && things.Flat.Length > 0; n--)
            {
                var go = Scrap(things.Flat[rng.Next(things.Flat.Length)]);
                if (go == null) continue;
                bool across = rng.Next(2) == 0;
                var size = RenderBounds(go).extents;
                float x = across ? size.z : size.x, z = across ? size.x : size.z;
                if (x > slot.space.x || z > slot.space.y) { Object.DestroyImmediate(go); continue; }
                var at = slot.point.position + slot.point.up * (0.0012f * ++layer)
                    + slot.point.right * ((slot.space.x - x) * ((float)rng.NextDouble() * 2 - 1)) + slot.point.forward * ((slot.space.y - z) * ((float)rng.NextDouble() * 2 - 1));
                Keep(go, at, (across ? 90 : 0) + rng.Next(-8, 9));
            }
            part.clutter = part.clutter.Concat(made).ToArray();
            return slot;
        }

        /// <summary>Satu benda dari model unduhan, berdiri di titik asalnya. "model#bagian" untuk model yang berisi beberapa benda, "model~" untuk merebahkannya.</summary>
        static GameObject Scrap(string model)
        {
            var name = model.TrimEnd('~').Split('#');
            var prefab = Floor7Art.Model(name[0]);
            if (prefab == null) return null;
            var root = new GameObject(model);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            if (name.Length > 1)
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>().Where(r => !r.name.Contains(name[1])))
                {
                    Object.DestroyImmediate(r.GetComponent<MeshFilter>());
                    Object.DestroyImmediate(r);
                }
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (model.EndsWith("~")) go.transform.rotation = Quaternion.Euler(90, 0, 0) * go.transform.rotation;
            var b = RenderBounds(go);
            // Kartu pos dibuat berdiri untuk ditempel di dinding; di laci gambarnya menghadap ke atas.
            if (b.size.z < 0.004f) go.transform.rotation = Quaternion.Euler(-90, 0, 0) * go.transform.rotation;
            b = RenderBounds(go);
            go.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
            return root;
        }
    }

    /// <summary>Memotret semua perabot yang bisa dibuka, tertutup dan terbuka, untuk diperiksa.</summary>
    public static void SearchPhotos()
    {
        CreatePrefabs();
        SearchPhotosOnly();
    }

    public static void SearchPhotosOnly()
    {
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        var stage = new GameObject("Pameran").transform;
        var things = new[] { "Kunci", "Koin", "Baterai", "Catatan" }.Select(t => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{t}.prefab")).ToArray();
        var rng = new System.Random(7);
        int n = 0, thing = 0;
        foreach (var id in Openings.Keys)
            foreach (bool open in new[] { false, true })
            {
                var root = Group(stage, id);
                var sketch = new RoomSketch(root);
                sketch.Real(id == "old_military_crate" ? id + "#_a" : id, 0, 0, 0);
                foreach (var s in root.GetComponentsInChildren<Searchable>())
                {
                    if (!open) continue;
                    foreach (var p in s.parts) { p.hinge.localPosition += p.slide; p.hinge.localRotation *= Quaternion.Euler(p.turn); }
                    foreach (var slot in s.slots)
                    {
                        Debug.Log($"Floor7: {id}/{s.name} \"{s.label}\" bidang {slot.space.x * 200:F0}x{slot.space.y * 200:F0} cm, tinggi {slot.point.position.y:F2} m");
                        var item = (GameObject)PrefabUtility.InstantiatePrefab(things[thing++ % things.Length]);
                        s.Put(item, rng);
                        item.SetActive(true);
                    }
                    foreach (var c in s.clutter) c.SetActive(true);
                }
                var b = RenderBounds(root.gameObject);
                root.localScale = Vector3.one * (1.15f / Mathf.Max(b.size.x, b.size.y, b.size.z));
                b = RenderBounds(root.gameObject);
                root.rotation = Quaternion.Euler(0, 180, 0);
                root.position = new Vector3(n % 8 * 1.45f, -(n / 8) * 1.45f, 0);
                n++;
            }
        stage.rotation = Quaternion.Euler(0, 0, 0);
        foreach (Transform t in stage) t.rotation = Quaternion.Euler(-24, 0, 0) * Quaternion.Euler(0, 205, 0);
        Floor7Art.Photograph("perabot-terbuka", new Vector3(5.07f, -2.55f, -10), 4.1f, 2600, 1750);
        Object.DestroyImmediate(stage.gameObject);
    }
}
