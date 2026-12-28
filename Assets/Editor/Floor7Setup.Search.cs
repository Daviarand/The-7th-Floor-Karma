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
        /// <summary>Ditarik ke depan; jaraknya dalam meter.</summary>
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
        public string Label, Sound = "BukaKayu";
        public (string node, Move move, float amount)[] Parts;
        /// <summary>Muka laci saat tertutup. Beberapa model dibuat dengan laci yang sedikit terbuka.</summary>
        public float Front = float.NaN;
        /// <summary>Model dibuat dengan tutup terbuka sebesar ini.</summary>
        public float AuthoredOpen;
        /// <summary>Tinggi papan tempat isi di balik pintu; kosong berarti dasar pintunya.</summary>
        public float[] Shelves;
        /// <summary>Bagian model yang dibuang karena hanya cocok untuk satu pose.</summary>
        public string Drop;
        public bool Lit;
    }

    static Opening Of(string label, string sound, params (string, Move, float)[] parts) => new Opening { Label = label, Sound = sound, Parts = parts };

    static readonly Dictionary<string, Opening> Openings = new Dictionary<string, Opening>
    {
        // Laci bawah ditarik lebih jauh, supaya isinya tidak tertutup laci di atasnya.
        ["GothicCommode_01"] = Of("bufet", "BukaKayu", ("door01", Move.Drawer, 0.16f), ("door02", Move.Drawer, 0.27f), ("door03", Move.Drawer, 0.38f)),
        ["GothicCabinet_01"] = Of("lemari", "BukaKayu", ("door1", Move.Door, 105), ("door2", Move.Door, 105), ("door3", Move.Door, 95), ("door4", Move.Door, 95)),
        ["painted_wooden_cabinet"] = new Opening
        {
            Label = "lemari", Front = 0.25f,
            Parts = new[] { ("door_01", Move.Door, 105f), ("door_02", Move.Door, 105f), ("drawer_01", Move.Drawer, 0.2f), ("drawer_02", Move.Drawer, 0.2f) }
        },
        ["painted_wooden_cabinet_02"] = new Opening { Label = "lemari", Front = 0.35f, Parts = new[] { ("door", Move.Door, 105f), ("drawer", Move.Drawer, 0.22f) } },
        ["painted_wooden_nightstand"] = Of("laci", "BukaKayu", ("drawer", Move.Drawer, 0.26f)),
        ["vintage_wooden_drawer_01"] = new Opening
        {
            Label = "laci besar", Front = 0.47f,
            Parts = new[]
            {
                ("drawer01", Move.Drawer, 0.22f), ("drawer02", Move.Drawer, 0.22f), ("drawer03", Move.Drawer, 0.22f),
                ("drawer04", Move.Drawer, 0.42f), ("drawer05", Move.Drawer, 0.42f), ("drawer06", Move.Drawer, 0.42f)
            }
        },
        ["chinese_cabinet"] = Of("lemari", "BukaKayu", ("door_01", Move.Door, 105), ("door_02", Move.Door, 105), ("drawer_01", Move.Drawer, 0.18f), ("drawer_02", Move.Drawer, 0.18f)),
        ["modern_wooden_cabinet"] = Of("lemari TV", "BukaKayu", ("door_r", Move.Slide, 1.08f)),
        ["metal_office_desk"] = Of("laci meja", "BukaLogam", ("drawer_01", Move.Drawer, 0.14f), ("drawer_02", Move.Drawer, 0.26f), ("drawer_03", Move.Drawer, 0.38f),
            ("drawer_04", Move.Drawer, 0.14f), ("drawer_05", Move.Drawer, 0.26f), ("drawer_06", Move.Drawer, 0.38f)),
        ["metal_tool_chest"] = new Opening { Label = "peti perkakas", Sound = "BukaLogam", AuthoredOpen = 90, Drop = "hinge", Parts = new[] { ("lid", Move.Lid, 100f) } },
        ["metal_toolbox"] = Of("kotak perkakas", "BukaLogam", ("lid", Move.Lid, 100)),
        ["medical_box"] = Of("kotak obat", "BukaLogam", ("lid", Move.Lid, 105)),
        ["wooden_crate_01"] = Of("peti", "BukaKayu", ("lid", Move.Lid, 75)),
        ["wooden_crate_02"] = Of("peti", "BukaKayu", ("lid", Move.Lid, 75)),
        ["old_military_crate"] = Of("peti tentara", "BukaKayu", ("lid_a", Move.Lid, 105)),
        ["kulkas"] = new Opening
        {
            Label = "kulkas", Sound = "BukaKulkas", Lit = true, Shelves = new[] { 0.38f, 0.68f, 0.96f },
            Parts = new[] { ("Pintu", Move.Door, 110f), ("Pintu Atas", Move.Door, 100f) }
        },
        ["lemari_cermin"] = new Opening { Label = "lemari cermin", Shelves = new[] { 0.03f, 0.245f }, Parts = new[] { ("Pintu", Move.Door, 110f) } },
        ["lemari_kecil"] = new Opening { Label = "lemari", Shelves = new[] { 0.11f, 0.41f }, Parts = new[] { ("Pintu Kiri", Move.Door, 105f), ("Pintu Kanan", Move.Door, 105f) } },
        ["kardus"] = Of("kardus", "BukaKardus", ("Lipat Depan", Move.Flap, 150), ("Lipat Belakang", Move.Flap, 150), ("Lipat Kiri", Move.Flap, 140), ("Lipat Kanan", Move.Flap, 140)),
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

        void MakeSearchable(string model, Transform holder, GameObject go, Vector3 center, Vector3 size)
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
            var body = nodes.First(n => !moving.Contains(n));

            var parts = new List<Searchable.Part>();
            var slots = new List<Transform>();
            var doors = new List<Bounds>();
            for (int i = 0; i < moving.Count; i++)
            {
                var (_, move, amount) = o.Parts[i];
                var node = moving[i].transform;
                // Pintu dan tutup yang dibuat setengah terbuka dirapatkan dulu.
                if ((move == Move.Door || move == Move.Lid) && node.parent == body.transform.parent) node.localRotation = body.transform.localRotation;
                var b = LocalBounds(node.gameObject, space);
                var pivot = space.InverseTransformPoint(node.position);
                if (move == Move.Drawer && !float.IsNaN(o.Front)) { node.position += space.TransformVector(0, 0, o.Front - b.max.z); b = LocalBounds(node.gameObject, space); }
                if (move == Move.Lid) pivot = new Vector3(b.center.x, b.min.y, b.min.z);
                var hinge = Group(space, "Engsel " + o.Parts[i].node, pivot);
                node.SetParent(hinge, true);
                var part = new Searchable.Part { hinge = hinge };
                switch (move)
                {
                    case Move.Door: part.turn = new Vector3(0, b.center.x > pivot.x ? -amount : amount, 0); doors.Add(b); break;
                    case Move.Slide: part.slide = new Vector3(b.center.x < 0 ? amount : -amount, 0, -0.03f); doors.Add(b); break;
                    case Move.Drawer: part.slide = new Vector3(0, 0, amount); break;
                    case Move.Lid: part.turn = new Vector3(-amount, 0, 0); break;
                    case Move.Flap:
                        part.turn = Mathf.Abs(pivot.z) > Mathf.Abs(pivot.x) ? new Vector3(pivot.z > 0 ? amount : -amount, 0, 0) : new Vector3(0, 0, pivot.x > 0 ? -amount : amount);
                        break;
                }
                if (move == Move.Lid && o.AuthoredOpen > 0) hinge.localRotation = Quaternion.Euler(o.AuthoredOpen, 0, 0);
                if (move == Move.Drawer)
                {
                    slots.Add(Group(hinge, "Isi", new Vector3(b.center.x, b.min.y + 0.03f, b.max.z - 0.13f) - pivot));
                    // Laci yang menjulur keluar tetap bisa ditatap dari atas.
                    var reach = hinge.gameObject.AddComponent<BoxCollider>();
                    reach.isTrigger = true;
                    reach.center = b.center - pivot + Vector3.up * 0.06f;
                    reach.size = b.size + Vector3.up * 0.12f;
                }
                parts.Add(part);
            }

            var inside = LocalBounds(body.gameObject, space);
            foreach (var d in doors)
                foreach (float y in (o.Shelves ?? new[] { d.min.y + 0.04f }).Where(y => y > d.min.y - 0.1f && y < d.max.y))
                    slots.Add(Group(space, "Isi", new Vector3(d.center.x, y, inside.max.z - Mathf.Min(0.2f, inside.size.z * 0.45f))));
            if (slots.Count == 0) slots.Add(Group(space, "Isi", new Vector3(inside.center.x, inside.min.y + 0.05f, inside.center.z)));

            var searchable = holder.gameObject.AddComponent<Searchable>();
            searchable.label = o.Label;
            searchable.front = space;
            searchable.frontOnly = o.Parts.All(p => p.move != Move.Lid && p.move != Move.Flap);
            searchable.parts = parts.ToArray();
            searchable.slots = slots.ToArray();
            searchable.openClip = Clip(o.Sound + ".wav");
            searchable.closeClip = Clip("TutupKayu.wav");
            searchable.audioSource = Speaker(holder, 11f);

            // Sedikit lebih besar dari collider padatnya, supaya tatapan pemain mengenainya lebih dulu.
            var s = holder.localScale;
            var area = Group(holder, "Area Tatap", new Vector3((center.x - holder.localPosition.x) / s.x, (center.y - holder.localPosition.y) / s.y, (center.z - holder.localPosition.z) / s.z));
            var box = area.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3((size.x + 0.08f) / s.x, (size.y + 0.08f) / s.y, (size.z + 0.08f) / s.z);
            IgnoreNavMesh(go);
            IgnoreNavMesh(area.gameObject);

            if (!o.Lit) return;
            searchable.inner = Group(space, "Lampu Dalam", new Vector3(0, 1.08f, 0.12f)).gameObject.AddComponent<Light>();
            searchable.inner.type = LightType.Point;
            searchable.inner.color = new Color(0.86f, 0.95f, 1f);
            searchable.inner.range = 2.6f;
            searchable.inner.intensity = 1.6f;
            searchable.inner.enabled = false;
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
        var key = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Kunci.prefab");
        int n = 0;
        foreach (var id in Openings.Keys)
            foreach (bool open in new[] { false, true })
            {
                var root = Group(stage, id);
                var sketch = new RoomSketch(root);
                sketch.Real(id == "old_military_crate" ? id + "#_a" : id, 0, 0, 0);
                var s = root.GetComponentInChildren<Searchable>();
                if (open)
                {
                    foreach (var p in s.parts) { p.hinge.localPosition += p.slide; p.hinge.localRotation *= Quaternion.Euler(p.turn); }
                    foreach (var slot in s.slots)
                    {
                        var k = (GameObject)PrefabUtility.InstantiatePrefab(key);
                        k.transform.SetPositionAndRotation(slot.position, slot.rotation);
                        k.transform.SetParent(slot, true);
                        k.GetComponent<KeyItem>().Settle();
                    }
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
        Floor7Art.Photograph("perabot-terbuka", new Vector3(5.07f, -2.9f, -10), 3.7f, 2400, 1460);
        Object.DestroyImmediate(stage.gameObject);
    }
}
