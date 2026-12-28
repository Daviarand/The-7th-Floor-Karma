using System.Collections.Generic;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>
    /// Peta di HP mulai gelap. Hanya bagian di sekitar pemain yang terang; yang pernah dilewati
    /// tetap samar, kecuali di Sulit. Berjalan terus walau HP sedang tersimpan.
    /// </summary>
    [RequireComponent(typeof(FloorBuilder))]
    public class MapFog : MonoBehaviour
    {
        public static MapFog Instance { get; private set; }

        [Tooltip("Sejauh berapa sel peta menyala")] public int steps = 2;
        [Tooltip("Terangnya menurut jarak: di tempat, satu langkah, dua langkah")] public float[] near = { 1f, 0.82f, 0.5f };
        [Range(0, 1), Tooltip("Terangnya bagian yang pernah dilewati")] public float remembered = 0.2f;
        [Tooltip("Sama dengan latar kamera peta")] public Color darkness = new Color(0.035f, 0.04f, 0.05f);
        public float fadeSpeed = 2.5f;

        struct Piece
        {
            public Renderer Body;
            public Color Color;
            public Vector2Int A, B;
        }

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        readonly List<Piece> pieces = new List<Piece>();
        readonly float[,] shown = new float[FloorLayout.Size, FloorLayout.Size];
        FloorBuilder floor;
        FloorLayout known;
        Transform player;
        MaterialPropertyBlock block;
        Dictionary<Vector2Int, int> lit = new Dictionary<Vector2Int, int>();
        float nextLook;
        bool stale;

        /// <summary>Seluruh peta terbuka; hanya untuk mode developer.</summary>
        public static bool RevealAll { get; set; }

        void Awake()
        {
            Instance = this;
            floor = GetComponent<FloorBuilder>();
            block = new MaterialPropertyBlock();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Clear()
        {
            pieces.Clear();
            System.Array.Clear(shown, 0, shown.Length);
            lit.Clear();
            known = null;
        }

        /// <summary>Potongan peta milik satu sel, atau dinding di antara dua sel.</summary>
        public void Add(Renderer body, Vector2Int a, Vector2Int b)
        {
            pieces.Add(new Piece { Body = body, Color = body.sharedMaterial.GetColor(BaseColor), A = a, B = b });
            stale = true;
        }

        /// <summary>Terang sel yang sedang tampil: 0 gelap, 1 terang penuh.</summary>
        public float Level(Vector2Int cell) => FloorLayout.InBounds(cell) ? shown[cell.x, cell.y] : 0f;

        /// <summary>Terang sel yang dituju, tanpa menunggu perubahannya selesai.</summary>
        public float Target(Vector2Int cell)
        {
            if (RevealAll) return 0.7f;
            if (lit.TryGetValue(cell, out int distance)) return near[Mathf.Min(distance, near.Length - 1)];
            return RunSession.Rules.RemembersMap && RunSession.Explored.Contains(cell) ? remembered : 0f;
        }

        void Update()
        {
            if (!floor.IsReady) return;
            if (Time.time >= nextLook || known != floor.Layout) Look();
            Fade(Time.deltaTime * fadeSpeed);
        }

        void Look()
        {
            nextLook = Time.time + 0.12f;
            known = floor.Layout;
            if (player == null)
            {
                var body = GameObject.FindGameObjectWithTag("Player");
                if (body == null) return;
                player = body.transform;
            }
            lit = MapReach.From(known, FloorLayout.CellAt(transform.InverseTransformPoint(player.position)), steps, floor.IsDoorOpen);
            foreach (var cell in lit.Keys) RunSession.Explored.Add(cell);
        }

        void Fade(float step)
        {
            bool changed = stale;
            for (int x = 0; x < FloorLayout.Size; x++)
                for (int y = 0; y < FloorLayout.Size; y++)
                {
                    float target = Target(new Vector2Int(x, y));
                    if (shown[x, y] == target) continue;
                    shown[x, y] = Mathf.MoveTowards(shown[x, y], target, step);
                    changed = true;
                }
            if (!changed) return;
            stale = false;
            foreach (var p in pieces)
            {
                float level = Mathf.Max(Level(p.A), Level(p.B));
                p.Body.enabled = level > 0f;
                if (level <= 0f) continue;
                block.SetColor(BaseColor, Color.Lerp(darkness, p.Color, level));
                p.Body.SetPropertyBlock(block);
            }
        }
    }
}
