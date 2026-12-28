using System;
using System.Collections.Generic;
using System.Linq;
using SeventhFloor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Perabot yang menempel di dinding tanpa pintu. Titik asal di kaki dinding, X di sepanjang dinding,
// Z ke arah ruangan. Lebar paling banyak 2 m dan tebal 0,8 m supaya sudut ruangan tetap bisa dicapai.
public static partial class Floor7Setup
{
    /// <summary>Punggung benda menempel ke dinding.</summary>
    const float Wall = float.NaN;

    partial class RoomSketch
    {
        /// <summary>
        /// Benda dengan ukuran aslinya; mengembalikan tinggi bagian atasnya. Nama boleh diberi "#bagian"
        /// untuk model yang berisi beberapa benda.
        /// </summary>
        public float Real(string model, float x, float y, float z, float yaw = 0f, float scale = 1f, bool solid = true) =>
            Real(model, x, y, z, Quaternion.Euler(0, yaw, 0), scale, solid);

        public float Real(string model, float x, float y, float z, Quaternion turn, float scale = 1f, bool solid = true, string note = "")
        {
            var name = model.Split('#');
            var holder = Group(root, model + note, new Vector3(x, y, 0));
            GameObject go;
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{Floor7Art.Root}/Custom/{name[0]}.fbx") != null) go = Whole(name[0], holder);
            else
            {
                var prefab = Floor7Art.Model(name[0]);
                if (prefab == null) { UnityEngine.Object.DestroyImmediate(holder.gameObject); return y; }
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
            }
            if (name.Length > 1)
            {
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>().Where(r => !r.name.Contains(name[1])))
                {
                    UnityEngine.Object.DestroyImmediate(r.GetComponent<MeshFilter>());
                    UnityEngine.Object.DestroyImmediate(r);
                }
            }
            go.transform.localRotation = turn;
            go.transform.localScale *= scale;
            var b = LocalBounds(go, holder);
            // Kotak benda miring harus dihitung dari titik-titiknya, kalau tidak benda itu mengambang di atas alasnya.
            if ((turn * Vector3.up).y < 0.999f)
            {
                var points = go.GetComponentsInChildren<MeshFilter>().SelectMany(f => f.sharedMesh.vertices.Select(p => holder.InverseTransformPoint(f.transform.TransformPoint(p)))).ToArray();
                b = new Bounds(points[0], Vector3.zero);
                foreach (var p in points) b.Encapsulate(p);
            }
            float touching = b.size.z / 2 + 0.03f;
            if (float.IsNaN(z) || againstWall && z < touching) z = touching;
            // Kertas yang persis setinggi alasnya akan berkedip bergantian dengan alas itu.
            holder.localPosition = new Vector3(x, b.size.y < 0.005f ? y + 0.002f : y, z);
            go.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);

            float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
            var renderers = go.GetComponentsInChildren<Renderer>();
            // Benda kecil tidak perlu bayangan, dan tidak perlu digambar dari jauh.
            if (size < 0.45f)
            {
                foreach (var r in renderers) r.shadowCastingMode = ShadowCastingMode.Off;
                var lod = holder.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(size < 0.25f ? 0.035f : 0.028f, renderers) });
                lod.RecalculateBounds();
            }
            var box = solid ? Hidden(Box(furniture, model, new Vector3(x, y + b.size.y / 2, z), b.size, DarkWood)) : null;
            Remember(holder, box);
            if (solid) MakeSearchable(model, holder, go, box);
            return y + b.size.y;
        }

        /// <summary>Hiasan tanpa collider dengan ukuran asli.</summary>
        public float Small(string model, float x, float y, float z, float yaw = 0f, float scale = 1f) => Real(model, x, y, z, yaw, scale, false);

        /// <summary>Wajan yang digantung pada paku di dinding, gagangnya di atas.</summary>
        public void Pan(float x, float y)
        {
            float top = y;
            Hang(() => top = Real("brass_pan_01", x, y, Wall, Quaternion.Euler(90, 0, 0), 1f, false));
            var nail = Box(root, "Paku", new Vector3(x, top - 0.012f, 0.02f), new Vector3(0.007f, 0.007f, 0.04f), Mat("Gelap", 0x0E0C0B));
            UnityEngine.Object.DestroyImmediate(nail.GetComponent<Collider>());
        }

        /// <summary>Benda panjang yang tergeletak, dimiringkan sedikit supaya kedua ujungnya menyentuh alas.</summary>
        public void Lie(string model, float x, float y, float z, float yaw = 0f, float scale = 1f)
        {
            var prefab = Floor7Art.Model(model);
            if (prefab == null) return;
            var points = prefab.GetComponentsInChildren<MeshFilter>().SelectMany(f => f.sharedMesh.vertices.Select(f.transform.TransformPoint)).ToArray();
            float best = 90f, least = float.MaxValue;
            for (float a = 80f; a <= 100f; a += 0.25f)
            {
                var turned = points.Select(p => Quaternion.Euler(a, 0, 0) * p).ToArray();
                float min = turned.Min(p => p.z), max = turned.Max(p => p.z), third = (max - min) / 3f;
                float gap = Mathf.Abs(turned.Where(p => p.z < min + third).Min(p => p.y) - turned.Where(p => p.z > max - third).Min(p => p.y));
                if (gap < least) (best, least) = (a, gap);
            }
            Real(model, x, y, z, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(best, 0, 0), scale, false);
        }

        /// <summary>Benda panjang yang bersandar ke dinding.</summary>
        public void Lean(string model, float x, float z, float tilt = -12f, float yaw = 0f, float scale = 1f) =>
            Real(model, x, 0, z, Quaternion.Euler(tilt, yaw, 0), scale, false, " (sandar)");

        /// <summary>Lembaran di dinding (berdiri) atau di lantai (rebah).</summary>
        public void Sheet(Material m, float x, float y, float z, float w, float h, float roll = 0f, bool floor = false)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Lembaran";
            quad.transform.SetParent(root, false);
            quad.transform.localPosition = new Vector3(x, y, z);
            quad.transform.localRotation = floor ? Quaternion.Euler(90, roll, 0) : Quaternion.Euler(0, 180, roll);
            quad.transform.localScale = new Vector3(w, h, 1);
            UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
            var r = quad.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        public void Drawing(int i, float x, float y, float z, float roll = 0f, bool floor = false, float scale = 1f) =>
            Sheet(Picture($"Gambar{i}", $"Assets/Art/Surfaces/gambar/gambar_{i}.jpg"), x, y, z, 0.24f * scale, 0.32f * scale, roll, floor);

        public AccentLight Glow(float x, float y, float z, int rgb, float range, float intensity, float flicker = 0.15f, float speed = 5f)
        {
            var l = Group(root, "Cahaya Kecil", new Vector3(x, y, z)).gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            var a = l.gameObject.AddComponent<AccentLight>();
            a.flicker = flicker;
            a.flickerSpeed = speed;
            return a;
        }

        /// <summary>Lampu minyak yang menyala; mengembalikan tinggi atasnya.</summary>
        public void OilLamp(float x, float y, float z)
        {
            Small("vintage_oil_lamp", x, y, z, 0, 0.62f);
            Glow(x, y + 0.42f, z + 0.1f, 0xFFA850, 3.2f, 1.1f, 0.2f, 6f);
        }

        /// <summary>TV yang menyala tanpa siaran, menghadap -Z.</summary>
        public void Screen(float x, float y, float z)
        {
            var glow = Glow(x, y + 0.3f, z - 0.55f, 0x9FC4E8, 4.5f, 1.6f, 0.45f, 11f);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Layar TV";
            quad.transform.SetParent(root, false);
            quad.transform.localPosition = new Vector3(x, y + 0.31f, z - 0.235f);
            quad.transform.localScale = new Vector3(0.36f, 0.27f, 1);
            UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
            var r = quad.GetComponent<Renderer>();
            r.sharedMaterial = Unlit("LayarTv", 0x8FB4D8);
            r.shadowCastingMode = ShadowCastingMode.Off;
            glow.glow = r;
        }

        /// <summary>Beberapa lembar kertas yang jatuh berserakan.</summary>
        public void Papers(float x, float z, int seed, int count = 5)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < count; i++)
                Small("office_notepads#" + (i % 3 == 2 ? "yellow_sheet" : "a4_a"), x + (float)rng.NextDouble() * 1.1f - 0.55f, 0.004f + i * 0.001f, z + (float)rng.NextDouble() * 0.9f - 0.45f, rng.Next(360));
        }

        /// <summary>Mengisi rak dengan barang. y dari tiap papan dibaca dari modelnya, jadi barang tidak melayang.</summary>
        public void Shelf(string model, float x, float z, float yaw, float scale, string[] goods, int seed, int perBoard = 3)
        {
            var rng = new System.Random(seed);
            Real(model, x, 0, z, yaw, scale);
            var holder = root.GetChild(root.childCount - 1);
            var b = LocalBounds(holder.gameObject, holder);
            foreach (float y in Boards(holder))
            {
                if (y > b.max.y - 0.05f && y > 1.6f || y < 0.02f) continue;
                for (int i = 0; i < perBoard; i++)
                {
                    if (rng.NextDouble() < 0.18) continue;
                    float along = ((i + 0.5f) / perBoard - 0.5f) * 0.82f, turn = yaw + rng.Next(-20, 20);
                    var side = Quaternion.Euler(0, yaw, 0) * Vector3.right * (along * Mathf.Max(b.size.x, b.size.z));
                    Fit(goods[rng.Next(goods.Length)], holder.localPosition.x + side.x, y, holder.localPosition.z + side.z, turn, 0.27f);
                }
            }
        }

        // Benda yang lebih tinggi atau lebar dari ruang antar papan dikecilkan.
        void Fit(string model, float x, float y, float z, float yaw, float limit)
        {
            Real(model, x, y, z, yaw, 1f, false);
            var holder = root.GetChild(root.childCount - 1);
            var size = LocalBounds(holder.gameObject, holder).size;
            float most = Mathf.Max(size.x, size.y, size.z);
            if (most > limit) holder.localScale = Vector3.one * (limit / most);
        }

        /// <summary>Tinggi semua papan pada rak yang terakhir diletakkan, dari bawah.</summary>
        public List<float> Levels()
        {
            var shelf = placed[placed.Count - 1].thing;
            var levels = Boards(shelf).Select(y => shelf.localPosition.y + y * shelf.localScale.y).ToList();
            Debug.Log($"Floor7: tinggi papan {root.name}/{shelf.name}: {string.Join(" ", levels.Select(y => y.ToString("F2")))}");
            return levels;
        }

        /// <summary>Ketinggian papan datar yang luas pada model rak.</summary>
        static List<float> Boards(Transform holder)
        {
            var area = new SortedDictionary<int, float>();
            foreach (var f in holder.GetComponentsInChildren<MeshFilter>())
            {
                var v = f.sharedMesh.vertices.Select(p => holder.InverseTransformPoint(f.transform.TransformPoint(p))).ToArray();
                var t = f.sharedMesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    var n = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]) / 2;
                    if (n.y < n.magnitude * 0.95f || n.y <= 0) continue;
                    int key = Mathf.RoundToInt(v[t[i]].y * 50);
                    area[key] = (area.TryGetValue(key, out float a) ? a : 0) + n.y;
                }
            }
            var boards = new List<float>();
            foreach (var pair in area)
                if (pair.Value > 0.12f && (boards.Count == 0 || pair.Key / 50f - boards[boards.Count - 1] > 0.15f)) boards.Add(pair.Key / 50f);
            Debug.Log($"Floor7: papan {holder.name}: {string.Join(" ", boards)}");
            return boards;
        }

        /// <summary>Sebaris buku berdiri; x adalah tengahnya.</summary>
        public void Books(float x, float y, float z, float scale = 1f, float yaw = 0f) => Small("buku", x, y, z, yaw, scale);
    }

    static Material Picture(string name, string path)
    {
        var mat = Mat(name, 0xFFFFFF, 0, 0.1f);
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        return mat;
    }

    static WallSet Set(string name, Action<RoomSketch> build) => SavePart("Set " + name, root =>
    {
        var sketch = new RoomSketch(root, true);
        build(sketch);
        sketch.Settle();
        var b = RenderBounds(root.gameObject);
        var set = root.gameObject.AddComponent<WallSet>();
        set.width = 2f * Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
        set.depth = b.max.z;
        set.height = b.max.y;
        if (set.width > 2f || set.depth > 0.8f || b.min.z < -0.02f)
            Debug.LogError($"Floor7: Set {name} terlalu besar: lebar {set.width:F2} tebal {set.depth:F2} belakang {b.min.z:F2}");
    }).GetComponent<WallSet>();

    static readonly string[] StorageGoods = { "cardboard_box_01", "cardboard_box_01", "can_rusted", "oil_tin", "metal_toolbox", "russian_food_cans_01", "cleaner_tin_01", "medical_box" };
    static readonly string[] ToolGoods = { "metal_toolbox", "Drill_01", "oil_tin", "lubricant_spray", "can_rusted", "cardboard_box_01" };
    static readonly string[] HomeGoods = { "ceramic_vase_01", "carved_wooden_elephant", "jug_01", "standing_picture_frame_01", "concrete_cat_statue", "alarm_clock_01", "cassette_player", "wooden_candlestick" };
    static readonly string[] ToyGoods = { "carved_wooden_elephant", "rubber_duck_toy", "football#inflated", "cassette_player", "alarm_clock_01", "football#deflated" };

    static WallSet[] SetsFor(RoomType type)
    {
        switch (type)
        {
            case RoomType.Lobi: return new[]
            {
                Set("Lobi Kursi Tunggu", r =>
                {
                    r.Real("GreenChair_01", -0.57f, 0, Wall, 8, 0.95f); r.Real("GreenChair_01", 0.57f, 0, Wall, -6, 0.95f);
                    float t = r.Real("side_table_tall_01", 0, 0, 0.27f); r.Small("antique_ceramic_vase_01", 0, t, 0.27f, 0, 0.7f);
                }),
                Set("Lobi Meja Konsol", r =>
                {
                    float t = r.Real("ClassicConsole_01", 0, 0, Wall);
                    r.Small("brass_vase_02", -0.5f, t, 0.3f, 20, 0.8f); r.Small("clipboard", 0.1f, t, 0.36f, 25);
                    r.Small("standing_picture_frame_01", 0.5f, t, 0.25f, -14); r.Small("office_notepads#stack", 0.2f, t, 0.24f, 0, 0.5f);
                }),
                Set("Lobi Bangku", r =>
                {
                    r.Real("painted_wooden_bench", -0.28f, 0, Wall); r.Real("vintage_suitcase#_01", 0.6f, 0, 0.3f, 82, 0.8f);
                }),
                Set("Lobi Telepon", r =>
                {
                    r.Hang(() => r.Small("vintage_telephone_wall_clock", 0, 1.3f, Wall));
                    r.Real("wooden_stool_01", 0.55f, 0, 0.35f); r.Real("metal_trash_can#rust", -0.6f, 0, 0.36f, 0, 0.8f);
                }),
                Set("Lobi Rak Pajangan", r =>
                {
                    r.Shelf("wooden_display_shelves_01", 0, Wall, 0, 1f, HomeGoods, 1);
                    r.Real("concrete_cat_statue", 0.8f, 0, 0.32f, -20, 1.4f);
                    float t = r.Small("cardboard_box_01", -0.25f, 1.56f, 0.21f, 90, 0.62f); r.Small("ceramic_vase_01", 0.28f, t - (t - 1.56f), 0.2f, 0, 0.8f);
                }),
                Set("Lobi Papan Tulis", r =>
                {
                    r.Real("standing_chalkboard_01", -0.35f, 0, 0.36f, 0, 0.88f); r.Real("WetFloorSign_01", 0.62f, 0, 0.35f, 24);
                }),
                Set("Lobi Barang Titipan", r =>
                {
                    float t = r.Real("cardboard_box_01", -0.55f, 0, 0.3f, 4); r.Real("cardboard_box_01", -0.52f, t, 0.3f, 14, 0.85f);
                    r.Real("vintage_suitcase#_02", 0.05f, 0, 0.32f, 0, 0.75f); r.Real("cardboard_box_01", 0.68f, 0, 0.3f, 90, 0.9f);
                    r.Lean("wooden_broom", 0.35f, 0.14f);
                }),
            };
            case RoomType.KamarAnak: return new[]
            {
                Set("Anak Lemari Mainan", r =>
                {
                    float t = r.Real("painted_wooden_cabinet", -0.2f, 0, Wall, 0, 0.88f);
                    r.Small("carved_wooden_elephant", -0.5f, t, 0.3f, 40, 1.6f); r.Small("alarm_clock_01", 0.12f, t, 0.3f, -15); r.Small("rubber_duck_toy", -0.15f, t, 0.35f, 20, 0.6f);
                    r.Real("football#inflated", 0.62f, 0, 0.3f); r.Drawing(0, 0.62f, 1.35f, 0.02f, 4); r.Drawing(2, 0.7f, 0.92f, 0.02f, -7);
                }),
                Set("Anak Peti Mainan", r =>
                {
                    r.Sealed = true; float t = r.Real("wooden_crate_01", -0.15f, 0, Wall, 0, 1.15f);
                    r.Small("throw_pillows_01#pillow01", -0.35f, t, 0.3f, 10, 0.7f); r.Small("cassette_player", 0.2f, t, 0.28f, 30);
                    r.Real("football#deflated", 0.62f, 0, 0.36f); r.Lean("baseball_bat", -0.86f, 0.13f, -9);
                    r.Drawing(1, -0.25f, 1.2f, 0.02f, -3, false, 1.2f); r.Drawing(0, 0.15f, 1.32f, 0.02f, 6);
                }),
                Set("Anak Rak Buku", r =>
                {
                    r.Shelf("wooden_display_shelves_01", 0, Wall, 0, 1f, ToyGoods, 2);
                    r.Small("carved_wooden_elephant", 0.3f, 1.56f, 0.2f, 30, 1.7f); r.Books(-0.15f, 1.56f, 0.2f, 0.9f);
                    r.Real("plastic_crate_02", 0.75f, 0, 0.32f, 90, 0.8f); r.Small("rubber_duck_toy", 0.75f, 0.08f, 0.32f, 60, 0.8f);
                }),
                Set("Anak Pojok Musik", r =>
                {
                    r.Real("throw_pillows_01", -0.35f, 0, 0.36f, 0, 0.9f); r.Real("painted_wooden_stool", 0.58f, 0, 0.32f, 12);
                    r.Lean("Ukulele_01", 0.18f, 0.12f, -13); r.Small("cassette_player", 0.58f, 0.58f, 0.32f, -20);
                    r.Drawing(3, -0.5f, 1.25f, 0.02f, 3); r.Drawing(2, -0.12f, 1.34f, 0.02f, -5, false, 1.15f); r.Drawing(3, 0.26f, 1.2f, 0.02f, 8);
                }),
                Set("Anak Meja Gambar", r =>
                {
                    float t = r.Real("painted_wooden_nightstand", -0.3f, 0, Wall, 0, 1.05f); r.Real("painted_wooden_chair_01", 0.4f, 0, 0.36f, -28, 0.85f);
                    r.Drawing(2, -0.3f, t + 0.004f, 0.3f, 18, true); r.Drawing(0, -0.45f, 1.2f, 0.02f, -4); r.Drawing(1, -0.08f, 1.26f, 0.02f, 5);
                    r.Drawing(3, 0.1f, 0.006f, 0.55f, 60, true);
                }),
                Set("Anak Rak Dinding", r =>
                {
                    r.Real("painted_wooden_shelves", -0.3f, 0, Wall, 0, 1.05f); r.Small("rubber_duck_toy", -0.3f, 0.84f, 0.2f, 0, 0.5f);
                    r.Real("cardboard_box_01", 0.42f, 0, 0.32f, 80, 1.05f); r.Lean("baseball_bat", 0.84f, 0.13f, -9); r.Drawing(1, 0.4f, 1.1f, 0.02f, 2, false, 1.3f);
                }),
            };
            case RoomType.KamarOrangTua: return new[]
            {
                Set("Ortu Laci", r =>
                {
                    float t = r.Real("GothicCommode_01", 0, 0, Wall);
                    r.Small("standing_picture_frame_01", -0.38f, t, 0.3f, 16); r.OilLamp(0.36f, t, 0.3f); r.Small("alarm_clock_01", 0, t, 0.32f, -10);
                }),
                Set("Ortu Kursi Goyang", r =>
                {
                    r.Real("Rockingchair_01", -0.35f, 0, Wall, 8, 0.8f); r.Real("wicker_basket_02#base", 0.42f, 0, 0.3f, 0, 1.4f);
                    r.Small("throw_pillows_01#pillow02", 0.42f, 0.2f, 0.3f, 30, 0.6f);
                }),
                Set("Ortu Sekat", r => { r.Real("chinese_screen_panels", -0.2f, 0, Wall); r.Real("antique_ceramic_vase_01", 0.72f, 0, 0.32f, 0, 1.35f); }),
                Set("Ortu Sakit", r =>
                {
                    float t = r.Real("ClassicNightstand_01", 0, 0, Wall); r.Small("medical_box", 0, t, 0.26f, 8, 0.75f);
                    r.Lean("vintage_crutches_01", -0.62f, 0.2f, -9); r.Real("jug_01", 0.55f, 0, 0.3f, 30, 1.1f);
                }),
                Set("Ortu Meja Rias", r =>
                {
                    float t = r.Real("ClassicConsole_01", 0, 0, Wall); r.Hang(() => r.Small("ornate_mirror_01", 0, t + 0.02f, Wall, 0, 1.05f));
                    r.Small("jug_01", -0.55f, t, 0.3f, 40); r.Small("ceramic_vase_03", 0.6f, t, 0.25f); r.Small("brass_candleholders#02", 0.36f, t, 0.32f, 0, 0.7f);
                }),
                Set("Ortu Koper", r =>
                {
                    float t = r.Real("vintage_suitcase#_01", -0.3f, 0, 0.3f, 0, 0.95f); r.Real("wicker_basket_02", 0.5f, 0, 0.34f, 0, 1.3f); r.Small("throw_pillows_01#pillow01", -0.3f, t, 0.3f, 0, 0.6f);
                }),
                Set("Ortu Rak", r =>
                {
                    r.Real("painted_wooden_cabinet_02", -0.25f, 0, Wall, 0, 0.8f); r.Real("Ottoman_01", 0.55f, 0, 0.36f, 90, 0.85f);
                }),
            };
            case RoomType.Dapur: return new[]
            {
                Set("Dapur Meja Racik", r =>
                {
                    float t = r.Real("painted_wooden_cabinet", -0.3f, 0, Wall, 0, 0.88f);
                    r.Small("vintage_electric_kettle", -0.6f, t, 0.3f, 30); r.Small("wooden_cutting_board", 0, t, 0.32f, 8, 0.85f);
                    r.Lie("fish_knife", 0.02f, t + 0.035f, 0.32f, 70); r.Small("wooden_bowl_02", -0.28f, t, 0.36f, 0, 1.4f);
                    r.Real("plastic_bottle_gallon", 0.5f, 0, 0.3f, 15, 1.25f); r.Real("trashbag", 0.72f, 0, 0.36f, 50, 0.62f);
                }),
                Set("Dapur Tabung Gas", r =>
                {
                    r.Real("small_lpg_tank", -0.5f, 0, 0.32f, 10); r.Real("small_lpg_tank", 0, 0, 0.3f, 130); r.Real("plastic_bottle_gallon", 0.42f, 0, 0.26f, 70, 1.4f);
                    r.Real("plastic_bottle_gallon", 0.68f, 0, 0.3f, 10, 1.4f); r.Pan(-0.35f, 1.2f);
                }),
                Set("Dapur Lemari Tinggi", r => { r.Real("painted_wooden_cabinet_02", -0.3f, 0, Wall, 0, 0.8f); r.Real("plastic_monobloc_chair_01", 0.52f, 0, 0.36f, -14); }),
                Set("Dapur Sampah", r =>
                {
                    r.Real("metal_trash_can#rust", -0.55f, 0, 0.34f, 0, 0.75f); r.Real("trashbag", 0.05f, 0, 0.32f, 20); r.Real("trashbag", 0.58f, 0, 0.33f, 150, 0.85f);
                    r.Lean("wooden_broom", 0.3f, 0.14f); r.Small("can_rusted", -0.2f, 0, 0.6f);
                }),
                Set("Dapur Rak Panci", r =>
                {
                    float t = r.Real("painted_wooden_nightstand", -0.4f, 0, Wall, 0, 1.15f); r.Small("pot_enamel_01", -0.4f, t, 0.3f, 25, 1.2f);
                    r.Real("painted_wooden_shelves", 0.45f, 0, Wall, 0, 1.0f); r.Small("russian_food_cans_01", 0.45f, 0.8f, 0.2f, 0, 1.2f); r.Small("brass_pot_02", -0.1f, 0, 0.45f, 0);
                }),
                Set("Dapur Kursi Tumpuk", r =>
                {
                    r.Real("plastic_monobloc_chair_01", -0.5f, 0, Wall, 0); r.Small("plastic_monobloc_chair_01", -0.5f, 0.09f, 0.39f, 0); r.Small("plastic_monobloc_chair_01", -0.5f, 0.18f, 0.39f, 0);
                    float t = r.Real("plastic_crate_02", 0.4f, 0, 0.32f, 6); r.Real("plastic_crate_02", 0.42f, t, 0.32f, -5); r.Small("russian_food_cans_01", 0.38f, t + 0.06f, 0.3f, 20);
                }),
            };
            case RoomType.RuangKeluarga: return new[]
            {
                Set("Keluarga Rak Buku", r =>
                {
                    r.Real("wooden_bookshelf_worn", -0.2f, 0, Wall);
                    var papan = r.Levels();
                    foreach (var (bx, i) in new[] { (0.1f, 1), (-0.5f, 2), (0.05f, 3), (-0.5f, 4), (0.11f, 4) }) r.Books(bx, papan[i], 0.3f);
                    r.Real("potted_plant_04", 0.75f, 0, 0.3f, 0, 2.2f);
                }),
                Set("Keluarga Radio", r =>
                {
                    float t = r.Real("GothicCommode_01", -0.1f, 0, Wall); r.Small("boombox", -0.12f, t, 0.3f, 6, 0.85f); r.Small("ceramic_vase_01", 0.36f, t, 0.3f); r.Real("Ottoman_01", 0.72f, 0, 0.36f, 90, 0.6f);
                }),
                Set("Keluarga Kursi Baca", r =>
                {
                    r.Real("GreenChair_01", -0.35f, 0, Wall, 8, 0.95f); float t = r.Real("side_table_tall_01", 0.35f, 0, 0.28f); r.OilLamp(0.35f, t, 0.28f);
                    r.Books(0.75f, 0, 0.3f, 0.8f, 30);
                }),
                Set("Keluarga Congklak", r =>
                {
                    float t = r.Real("chinese_console_table", 0, 0, Wall); r.Small("sungka_board", -0.3f, t, 0.22f, 84, 1.05f); r.Small("brass_vase_02", 0.55f, t, 0.2f, 0, 0.8f);
                    r.Small("standing_picture_frame_01", 0.25f, t, 0.17f, -12);
                }),
                Set("Keluarga Patung", r =>
                {
                    float t = r.Real("side_table_tall_01", 0, 0, 0.3f); r.Real("marble_bust_01", 0, t, 0.3f, 12);
                    r.Real("potted_plant_04", -0.6f, 0, 0.32f, 40, 2.4f); r.Real("potted_plant_04", 0.6f, 0, 0.32f, 200, 2.1f);
                }),
                Set("Keluarga Vas", r =>
                {
                    float t = r.Real("ClassicConsole_01", 0, 0, Wall); r.Small("antique_ceramic_vase_01", -0.5f, t, 0.3f); r.Small("concrete_cat_statue", 0.48f, t, 0.3f, -25); r.Small("vintage_telephone_wall_clock", 0, t, 0.24f, 0, 0.85f);
                }),
                Set("Keluarga Pajangan", r =>
                {
                    r.Shelf("wooden_display_shelves_01", 0.1f, Wall, 0, 1f, HomeGoods, 3); r.Small("boombox", 0.1f, 1.56f, 0.2f, 0, 0.8f); r.Lean("Ukulele_01", -0.7f, 0.13f, -13, 0, 1.2f);
                }),
                Set("Keluarga Bangku Bantal", r =>
                {
                    r.Real("painted_wooden_bench", 0.1f, 0, Wall, 0, 1.1f); r.Small("throw_pillows_01#pillow01", -0.2f, 0.72f, 0.28f, 0, 0.55f); r.Real("wicker_basket_02", -0.78f, 0, 0.3f, 90, 1.2f);
                }),
                Set("Keluarga TV Tua", r =>
                {
                    float t = r.Real("chinese_tea_table", 0, 0, 0.36f, 0, 0.78f); r.Small("television_02", 0, t, 0.33f, 8, 1.2f); r.Small("cassette_player", 0.62f, 0, 0.3f, 25, 1.1f); r.Real("cardboard_box_01", -0.66f, 0, 0.3f, 90, 0.95f);
                }),
            };
            case RoomType.KamarMandi: return new[]
            {
                Set("Mandi Cucian", r =>
                {
                    r.Real("wicker_basket_02#base", -0.4f, 0, 0.24f, 0, 1.45f); r.Real("wooden_bucket_02", 0.25f, 0, 0.27f, 0, 0.75f);
                    r.Small("all_purpose_cleaner", 0.68f, 0, 0.18f, 25); r.Small("bleach_bottle", 0.55f, 0, 0.14f, -30);
                }),
                Set("Mandi Bangku", r =>
                {
                    float t = r.Real("painted_wooden_stool", -0.3f, 0, 0.24f); r.Small("cleaner_tin_01", -0.38f, t, 0.24f); r.Small("bleach_bottle", -0.24f, t, 0.22f, 40);
                    r.Small("plunger", 0.2f, 0, 0.2f); r.Lean("wooden_broom", 0.55f, 0.13f);
                }),
                Set("Mandi Jeriken", r =>
                {
                    r.Real("multi_cleaner_5_litre", -0.45f, 0, 0.2f, 14); r.Real("plastic_bottle_gallon", -0.1f, 0, 0.2f, -20, 1.2f); r.Real("plastic_jerrycan", 0.35f, 0, 0.24f, 90);
                    r.Small("dustpan", 0.7f, 0, 0.24f, 20, 0.9f);
                }),
                Set("Mandi Rak", r =>
                {
                    r.Real("painted_wooden_shelves", 0, 0, Wall); r.Small("all_purpose_cleaner", 0.02f, 0.8f, 0.18f, 10, 0.75f); r.Small("cleaner_tin_01", 0.45f, 0, 0.2f); r.Small("plunger", -0.45f, 0, 0.18f);
                }),
            };
            case RoomType.Gudang: return new[]
            {
                Set("Gudang Rak Besi", r =>
                {
                    r.Shelf("worn_metal_rack", -0.15f, Wall, 0, 1f, StorageGoods, 4); r.Real("metal_jerrycan_green", 0.62f, 0, 0.3f, 80); r.Real("oil_tin", 0.84f, 0, 0.28f, 10, 1.2f); r.Lean("sledgehammer_01", -0.8f, 0.17f, -8);
                }),
                Set("Gudang Drum", r =>
                {
                    r.Real("Barrel_01", -0.62f, 0, 0.32f, 0, 0.95f); r.Real("barrel_03", 0.02f, 0, 0.36f, 90, 0.95f); r.Real("Barrel_01", 0.65f, 0, 0.31f, 180, 0.95f);
                }),
                Set("Gudang Kardus", r =>
                {
                    float a = r.Real("cardboard_box_01", -0.55f, 0, 0.3f, 3, 1.15f), b = r.Real("cardboard_box_01", 0, 0, 0.3f, 92, 1.1f);
                    float c = r.Real("cardboard_box_01", -0.52f, a, 0.3f, 12); r.Real("cardboard_box_01", 0.02f, b, 0.3f, -8); r.Real("cardboard_box_01", -0.5f, c, 0.3f, 88, 0.85f);
                    r.Real("cardboard_box_01", 0.6f, 0, 0.32f, 20, 1.05f); r.Small("postcard_set_01", 0.1f, 0.01f, 0.55f, 0, 0.12f);
                }),
                Set("Gudang Ban", r =>
                {
                    float t = 0; foreach (var turn in new[] { 0, 90, 180 }) t = r.Real("old_tyre", -0.45f + turn * 0.0003f, t, 0.33f, Quaternion.Euler(90, turn, 0));
                    r.Lean("old_tyre", 0.25f, 0.19f, -14); r.Real("metal_jerrycan_green", 0.75f, 0, 0.3f, 20);
                }),
                Set("Gudang Semen", r =>
                {
                    float t = 0; for (int i = 0; i < 4; i++) t = r.Real("cement_bag", -0.45f, t, 0.33f, 90 + (i % 2 == 0 ? 4 : -5), 0.95f);
                    r.Real("hand_truck", 0.45f, 0, Wall, 0, 0.92f);
                }),
                Set("Gudang Peti Tentara", r =>
                {
                    r.Sealed = true; float t = r.Real("old_military_crate#_a", -0.2f, 0, 0.36f, 0, 0.8f); r.Real("propane_tank", 0.7f, 0, 0.32f); r.Real("metal_toolbox", -0.15f, t, 0.3f, 12, 0.9f);
                }),
                Set("Gudang Krat", r =>
                {
                    float t = r.Real("plastic_crate_02", -0.5f, 0, 0.3f, 4); t = r.Real("plastic_crate_02", -0.5f, t, 0.3f, -6); r.Real("plastic_crate_02", -0.48f, t, 0.3f, 8);
                    r.Real("trashbag", 0.12f, 0, 0.32f, 70, 0.9f); r.Lean("wooden_broom", 0.6f, 0.14f); r.Small("dustpan", 0.72f, 0, 0.3f, 10);
                }),
                Set("Gudang Kursi Rusak", r =>
                {
                    r.Real("painted_wooden_chair_02", -0.5f, 0, 0.36f, 20, 0.78f); r.Real("Barrel_01", 0.15f, 0, 0.32f, 70); r.Real("wooden_stool_01", 0.68f, 0, 0.34f, 30);
                }),
            };
            case RoomType.RuangListrik: return new[]
            {
                Set("Listrik Panel Dinding", r =>
                {
                    r.Hang(() => { r.Small("power_box_01", -0.55f, 1.15f, Wall, 0, 1.15f); r.Small("power_box_01", 0, 1.1f, Wall, 0, 1.4f); r.Small("power_box_01", 0.58f, 1.15f, Wall, 0, 1.15f); });
                    foreach (var px in new[] { -0.55f, 0f, 0.58f }) r.Add("Pipa Kabel (gantung)", px, 0, 0.04f, 0.05f, 1.12f, 0.05f, Metal);
                    r.Add("Pipa Datar (gantung)", 0, 1.8f, 0.04f, 1.75f, 0.05f, 0.05f, Metal);
                    r.Real("metal_stool_02", 0.3f, 0, 0.4f, 15);
                }),
                Set("Listrik Meja Kerja", r =>
                {
                    float t = r.Real("industrial_coffee_table", -0.35f, 0, Wall, 0, 0.88f); r.Real("industrial_coffee_table", 0.35f, 0, Wall, 0, 0.88f);
                    r.Small("Drill_01", -0.5f, t, 0.35f, 40, 1.2f); r.Lie("pipe_wrench", -0.16f, t, 0.26f, 75, 0.6f); r.Real("metal_toolbox", 0.38f, t, 0.3f, -8, 0.85f); r.Small("clipboard", 0.05f, t, 0.4f, 25);
                }),
                Set("Listrik Peti Alat", r =>
                {
                    r.Sealed = true; float t = r.Real("wooden_crate_02", -0.25f, 0, Wall, 0, 0.9f); r.Real("metal_tool_chest", -0.25f, t, 0.3f, 0, 0.85f); r.Lean("bolt_cutters_01", 0.55f, 0.14f, -12); r.Real("oil_tin", 0.75f, 0, 0.26f, 30, 1.2f);
                }),
                Set("Listrik Drum", r =>
                {
                    r.Real("barrel_03", -0.55f, 0, 0.36f); r.Real("propane_tank", 0.05f, 0, 0.3f); r.Real("propane_tank", 0.42f, 0, 0.32f, 90); r.Real("korean_fire_extinguisher_01", 0.76f, 0, 0.3f); r.Small("lubricant_spray", 0.24f, 0, 0.55f);
                }),
                Set("Listrik Lemari Panel", r =>
                {
                    r.Real("utility_box_01", -0.5f, 0, Wall, 0, 1.25f); r.Real("utility_box_01", 0.18f, 0, Wall, 0, 1.25f); r.Real("cardboard_box_01", 0.72f, 0, 0.32f, 86);
                }),
                Set("Listrik Rak Alat", r =>
                {
                    r.Shelf("worn_metal_rack", 0, Wall, 0, 1f, ToolGoods, 5); r.Real("metal_jerrycan_green", 0.72f, 0, 0.28f, 70); r.Lean("sledgehammer_01", -0.7f, 0.18f, -8);
                }),
            };
            default: return new WallSet[0];
        }
    }

    /// <summary>Lorong: lebih tipis dan lebih jarang, supaya jalan untuk lari tetap lega.</summary>
    static WallSet[] CorridorSets() => new[]
    {
        Set("Lorong Bangku", r => r.Real("painted_wooden_bench", 0, 0, Wall)),
        Set("Lorong Vas", r => { float t = r.Real("side_table_tall_01", 0, 0, 0.24f); r.Small("ceramic_vase_01", 0, t, 0.24f); }),
        Set("Lorong Kardus", r =>
        {
            float t = r.Real("cardboard_box_01", -0.3f, 0, 0.26f, 4); r.Real("cardboard_box_01", -0.28f, t, 0.26f, -9, 0.8f); r.Real("vintage_suitcase#_02", 0.42f, 0, 0.26f, 0, 0.8f);
        }),
        Set("Lorong Pemadam", r => { r.Real("korean_fire_extinguisher_01", 0, 0, Wall); r.Hang(() => r.Small("fire_alarm", 0, 1.35f, Wall, 0, 1.2f)); }),
        Set("Lorong Sampah", r => { r.Real("trashbag", -0.25f, 0, 0.28f, 15); r.Real("trashbag", 0.28f, 0, 0.26f, 200, 0.8f); r.Small("can_rusted", 0.62f, 0, 0.3f); }),
        Set("Lorong Patung", r => { float t = r.Real("painted_wooden_nightstand", 0, 0, Wall, 0, 0.95f); r.Real("marble_bust_01", 0, t, 0.27f, -8, 1.1f); }),
        Set("Lorong Tanaman", r => r.Real("potted_plant_04", 0, 0, 0.28f, 0, 2.8f)),
        Set("Lorong Pel", r => { r.Real("WetFloorSign_01", -0.3f, 0, 0.3f, 18); r.Real("wooden_bucket_02", 0.22f, 0, 0.28f, 0, 0.7f); r.Lean("wooden_broom", 0.55f, 0.13f); }),
        // Kursi yang menghadap tembok.
        Set("Lorong Kursi Terbalik", r => r.Real("plastic_monobloc_chair_01", 0, 0, Wall, 172, 0.9f)),
        Set("Lorong Kucing", r => { float t = r.Real("ClassicNightstand_01", 0, 0, Wall, 0, 0.9f); r.Small("concrete_cat_statue", -0.08f, t, 0.24f, 18, 1.2f); r.Small("wooden_candlestick", 0.17f, t, 0.24f); }),
        Set("Lorong Tongkat", r => { r.Lean("vintage_crutches_01", -0.35f, 0.18f, -8); r.Real("painted_wooden_chair_01", 0.2f, 0, Wall, 0, 0.9f); }),
        Set("Lorong Gambar Anak", r => { r.Drawing(0, -0.35f, 1.2f, 0.02f, 4); r.Drawing(2, 0.02f, 1.28f, 0.02f, -6, false, 1.2f); r.Drawing(3, 0.4f, 1.16f, 0.02f, 7); r.Drawing(3, 0.3f, 0.006f, 0.35f, 40, true); }),
    };
}
