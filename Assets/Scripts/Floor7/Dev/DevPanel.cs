using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SeventhFloor
{
    /// <summary>Panel F1 di mode developer. Hanya dipasang GameManager saat mode itu aktif.</summary>
    public class DevPanel : MonoBehaviour
    {
        PlayerMovement player;
        Vector2 scroll;
        float fps;
        int nextKey;

        public bool IsOpen { get; private set; }

        static FloorBuilder Floor => FloorBuilder.Instance;

        void Start()
        {
            player = FindFirstObjectByType<PlayerMovement>();
            Apply();
        }

        void Update()
        {
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.05f);
            if (Input.GetKeyDown(KeyCode.F1)) Toggle();
            Apply();
        }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            Cursor.lockState = IsOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = IsOpen;
            // Permainan tetap berjalan, hanya pandangannya yang tidak mengikuti mouse.
            player.enabled = !IsOpen;
        }

        void Apply()
        {
            RunSession.Current.Invincible = DevMode.Invincible;
            RunSession.Current.EndlessCoins = DevMode.Endless;
            player.Boost = DevMode.Fast ? 2.2f : 1f;
            if (DevMode.Endless && Flashlight.Instance != null) Flashlight.Instance.Battery.Add(1f);
        }

        public void SetAngel(bool stopped)
        {
            DevMode.AngelStopped = stopped;
            if (stopped) AngelAI.Instance.StopHunt(); else AngelAI.Instance.BeginHunt();
        }

        /// <summary>Berdiri di depan perabot yang berisi kunci berikutnya.</summary>
        public void GoToKey()
        {
            var keys = Floor.KeysLeft.ToArray();
            if (keys.Length == 0) return;
            var place = keys[nextKey++ % keys.Length].GetComponentInParent<Searchable>();
            var spot = Floor.NearestWalkable(place.transform.position + place.front.forward * 1.2f);
            player.Teleport(spot, Facing(place.transform.position - spot));
        }

        public void GoToLift() => player.Teleport(Floor.PlayerSpawn, Floor.PlayerSpawnRotation * Quaternion.Euler(0, 180, 0));

        public void GoTo(RoomType room)
        {
            var center = Floor.transform.TransformPoint(Floor.Layout.AreaCenter(Floor.Layout.Room(room).Area));
            player.Teleport(Floor.NearestWalkable(center), player.transform.rotation);
        }

        static Quaternion Facing(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 0.01f ? Quaternion.LookRotation(direction) : Quaternion.identity;
        }

        public void TakeKey()
        {
            var key = Floor.KeysLeft.FirstOrDefault();
            if (key != null) key.Interact();
        }

        public void Restart(int seed, Difficulty difficulty)
        {
            Time.timeScale = 1f;
            RunSession.NewGame(seed, difficulty);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>Putaran 0, 1, 2 dari awal; angka berikutnya membuka ending.</summary>
        public void GoToLoop(int loop)
        {
            RunSession.JumpTo(loop);
            Open(RunSession.StoryDone ? "EndingScene" : SceneManager.GetActiveScene().name);
        }

        /// <summary>Cutscene yang diputar sebelum putaran kedua atau ketiga.</summary>
        public void WatchInterlude(int loop)
        {
            RunSession.JumpTo(loop);
            Open("OutroCutscene");
        }

        static void Open(string scene)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }

        void OnGUI()
        {
            float scale = Screen.height / 900f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUI.Label(new Rect(Screen.width / scale / 2 - 90, 6, 200, 24), IsOpen ? "DEV" : "DEV  (F1: panel)");
            if (!IsOpen) return;
            GUILayout.BeginArea(new Rect(14, 14, 330, 872), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            var angel = AngelAI.Instance;
            GUILayout.Label($"Denah {RunSession.Seed}   Putaran {RunSession.Loop + 1}   Percobaan {RunSession.Attempt + 1}   {RunSession.Rules.Name}\n{fps:0} FPS   Angel: {angel.State}, {angel.DistanceToPlayer:0.0} m");

            DevMode.Invincible = GUILayout.Toggle(DevMode.Invincible, " Kebal");
            DevMode.Endless = GUILayout.Toggle(DevMode.Endless, " Koin dan baterai tidak habis");
            DevMode.Fast = GUILayout.Toggle(DevMode.Fast, " Lari cepat, tidak lelah");
            MapFog.RevealAll = GUILayout.Toggle(MapFog.RevealAll, " Buka seluruh peta, kunci, dan Angel");
            bool stopped = GUILayout.Toggle(DevMode.AngelStopped, " Angel berhenti");
            if (stopped != DevMode.AngelStopped) SetAngel(stopped);

            GUILayout.Space(8);
            Row(("Ke kunci berikutnya", GoToKey), ("Ambil satu kunci", TakeKey));
            Row(("Ke lift", GoToLift), ("Padamkan lampu", () => Floor.GetComponent<BlackoutDirector>().Trigger(1.5f, 4f)));
            Row(("Angel ke dekatku", () => angel.Relocate(Floor.RandomPointNear(player.transform.position, 8f))),
                ("Angel menjauh", () => angel.Relocate(Floor.FarPointFrom(player.transform.position))));

            GUILayout.Space(8);
            GUILayout.Label("Pindah ke ruangan");
            var rooms = Floor.Layout.Rooms;
            for (int i = 0; i < rooms.Count; i += 2)
            {
                var a = rooms[i].Type;
                if (i + 1 >= rooms.Count) { Row((RoomScout.NameOf(a), () => GoTo(a))); continue; }
                var b = rooms[i + 1].Type;
                Row((RoomScout.NameOf(a), () => GoTo(a)), (RoomScout.NameOf(b), () => GoTo(b)));
            }

            GUILayout.Space(8);
            GUILayout.Label("Cerita");
            Row(("Putaran 1", () => GoToLoop(0)), ("Putaran 2", () => GoToLoop(1)), ("Putaran 3", () => GoToLoop(2)));
            Row(("Intro", () => Open("IntroCutscene")), ("Lift 1", () => WatchInterlude(1)), ("Lift 2", () => WatchInterlude(2)), ("Ending", () => GoToLoop(LoopRules.Count)));

            GUILayout.Space(8);
            GUILayout.Label("Mulai ulang");
            Row(("Denah ini", () => Restart(RunSession.Seed, RunSession.Difficulty)), ("Denah baru", () => Restart(Random.Range(1, int.MaxValue), RunSession.Difficulty)));
            Row(("Mudah", () => Restart(RunSession.Seed, Difficulty.Easy)), ("Sedang", () => Restart(RunSession.Seed, Difficulty.Medium)), ("Sulit", () => Restart(RunSession.Seed, Difficulty.Hard)));
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        static void Row(params (string label, System.Action act)[] buttons)
        {
            GUILayout.BeginHorizontal();
            foreach (var (label, act) in buttons) if (GUILayout.Button(label, GUILayout.Height(26))) act();
            GUILayout.EndHorizontal();
        }
    }
}
