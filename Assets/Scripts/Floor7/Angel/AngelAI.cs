using System;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace SeventhFloor
{
    /// <summary>
    /// Tubuh Angel: melihat, mendengar, berjalan, membuka pintu, dan membeku saat ditatap.
    /// Keputusan ke mana ia pergi ada di AngelBrain.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class AngelAI : MonoBehaviour
    {
        public static AngelAI Instance { get; private set; }

        public DoctorVisual visual;

        [Header("Kecepatan (m/detik)")]
        public float patrolSpeed = 2.2f;
        public float searchSpeed = 2.6f;
        public float investigateSpeed = 3f;
        [Tooltip("Untuk 0, 1, dan 2 kunci")] public float[] chaseSpeeds = { 3.8f, 4.2f, 4.6f };
        public float rageSpeed = 5.2f;
        public float maxSpeed = 5.8f;
        [Tooltip("Pengali kecepatan selama lampu padam")] public float darkBoost = 1.2f;
        [Tooltip("Pengali kecepatan setelah terkena koin")] public float slowFactor = 0.45f;
        [Tooltip("Hanya berkurang saat ia bergerak, supaya tidak habis selama ia ditatap")] public float slowSeconds = 6f;

        [Header("Indra dan jarak (m)")]
        public float sightDistance = 12f;
        public float sightHalfAngle = 65f;
        public float freezeDistance = 20f;
        public float touchDistance = 1.5f;
        public float darkStopDistance = 1.4f;
        public float pointPoseDistance = 8f;
        public float attackPoseDistance = 2.5f;
        [Tooltip("Sejauh mana ia memeriksa loker yang sudah rusak")] public float checkLockerDistance = 12f;

        [Header("Tanda bahaya di tepi layar (m)")]
        public float warnDistance = 9f;
        public float warnFullDistance = 2.5f;

        [Header("Lampu padam")]
        public float blackoutDistance = 12f;
        public Vector2 stareSeconds = new Vector2(6f, 9f);

        [Header("Pintu")]
        public float doorOpenSeconds = 1.5f;

        [Header("Suara")]
        public AudioSource scrapeSource;

        static readonly float[] BodyHeights = { 0.3f, 1.1f, 1.8f };
        const float EyeHeight = 1.7f, CrouchedChest = 0.45f, ArriveDistance = 0.7f, StuckSeconds = 2f;

        NavMeshAgent agent;
        AngelBrain brain;
        Transform player;
        Camera cam;
        BlackoutDirector blackout;
        Door blockedBy;
        Vector3 goal, stuckAnchor;
        bool hunting, hasGoal;
        int keys;
        float doorTimer, stuckTimer, stareTimer, stareLimit, slowLeft;
        Locker hidingPlace, target;
        float sinceSeenOnEntry;

        public event Action<AngelState> StateChanged;
        /// <summary>Koin mengenainya.</summary>
        public event Action Slowed;

        public AngelState State => brain.State;
        public bool Frozen { get; private set; }
        public bool OpeningDoor => blockedBy != null;
        /// <summary>1 tepat setelah terkena koin, turun sampai 0 saat ia kembali normal.</summary>
        public float Slowness => Mathf.Clamp01(slowLeft / slowSeconds);
        /// <summary>Pengali kecepatan mengejar pada putaran berikutnya.</summary>
        public float SpeedScale { get; set; } = 1f;
        public float DistanceToPlayer => player == null ? float.PositiveInfinity : Flat(player.position - transform.position).magnitude;

        /// <summary>0 sampai 1: seberapa dekat ia dengan pemain yang tidak sedang melihatnya.</summary>
        public float Threat { get; private set; }
        /// <summary>Arah datangnya terhadap pandangan pemain: negatif di kiri, positif di kanan, 180 di belakang.</summary>
        public float ThreatAngle { get; private set; }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        void Awake()
        {
            Instance = this;
            agent = GetComponent<NavMeshAgent>();
            brain = new AngelBrain(
                () => FloorBuilder.Instance.PatrolPoint(player.position),
                p => FloorBuilder.Instance.RandomPointNear(p, 6f));
            brain.Changed += s => StateChanged?.Invoke(s);
            stareLimit = Random.Range(stareSeconds.x, stareSeconds.y);
        }

        void OnEnable() => Noise.Emitted += OnNoise;
        void OnDisable() => Noise.Emitted -= OnNoise;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            var body = GameObject.FindGameObjectWithTag("Player");
            player = body.transform;
            cam = body.GetComponentInChildren<Camera>();
            blackout = FloorBuilder.Instance.GetComponent<BlackoutDirector>();
            if (visual == null) visual = GetComponentInChildren<DoctorVisual>();

            // Agen baru boleh aktif setelah lantai dan jalurnya selesai dibangun.
            transform.position = FloorBuilder.Instance.AngelSpawn;
            agent.enabled = true;
            agent.autoBraking = false;
            agent.angularSpeed = 720f;
            agent.acceleration = 40f;
        }

        /// <summary>Memakai nilai tingkat kesulitan yang dipilih pemain.</summary>
        public void Use(DifficultyRules rules)
        {
            chaseSpeeds = rules.Chase;
            rageSpeed = rules.Rage;
            sightDistance = rules.Sight;
            stareSeconds = rules.Stare;
            stareLimit = Random.Range(stareSeconds.x, stareSeconds.y);
            brain.Search = rules.Search;
        }

        public void BeginHunt() => hunting = true;

        public void StopHunt()
        {
            hunting = false;
            Threat = 0f;
            Halt();
        }

        /// <summary>Berdiri mencengkeram di depan pemain, untuk adegan tertangkap.</summary>
        public void Pose(Vector3 victim, float distance)
        {
            StopHunt();
            var away = Flat(transform.position - victim);
            if (away.sqrMagnitude < 0.01f) away = -Flat(cam.transform.forward);
            agent.Warp(new Vector3(victim.x, transform.position.y, victim.z) + away.normalized * distance);
            transform.rotation = Quaternion.LookRotation(-away);
            if (visual != null) visual.GantiPose("attack");
        }

        /// <summary>Koin karma memberatkan langkahnya. Koin berikutnya mengulang waktunya, tidak menumpuk.</summary>
        public void Slow()
        {
            slowLeft = slowSeconds;
            Slowed?.Invoke();
        }

        public void SetKeys(int count)
        {
            keys = count;
            if (keys >= RunState.KeysNeeded) brain.EnterRage();
        }

        /// <summary>Memindahkan Angel dan membuatnya melupakan pemain.</summary>
        public void Relocate(Vector3 position)
        {
            agent.Warp(position);
            hasGoal = false;
            blockedBy = null;
            stuckTimer = slowLeft = 0f;
            hidingPlace = target = null;
            brain.Reset();
        }

        void OnNoise(Vector3 position, float radius)
        {
            if (!hunting || (position - transform.position).sqrMagnitude > radius * radius) return;
            brain.Hear(FloorBuilder.Instance.NearestWalkable(position), Time.time);
        }

        void Update()
        {
            if (!hunting || RunSession.Current.IsOver || !agent.isOnNavMesh) return;

            bool watched = IsVisibleToPlayer();
            brain.Tick(Time.time, CanSeePlayer(), player.position, HasArrived());
            WatchStare(watched);
            Frozen = watched;
            Warn(watched);
            CheckLocker();
            // Pose tidak boleh berubah saat ditatap: ia patung.
            if (watched) { Halt(); return; }

            slowLeft = Mathf.Max(0f, slowLeft - Time.deltaTime);
            bool dark = BlackoutDirector.IsDark;
            SetPose();
            if (!dark && !PlayerHidden && DistanceToPlayer <= touchDistance && CanTouchPlayer())
            {
                Halt();
                RunSession.Current.LoseLife(Time.time);
                return;
            }
            // Selama padam ia hanya mendekat, supaya pemain sempat melihatnya lagi.
            if (dark && DistanceToPlayer <= darkStopDistance) { Halt(); return; }
            if (WaitForDoor()) { Halt(); return; }
            if (target != null && Flat(target.exit.position - transform.position).magnitude <= touchDistance)
            {
                Halt();
                PullFromLocker();
                return;
            }
            Walk(dark);
        }

        // Tetangga di balik dinding tidak dihitung, kecuali ia memang sedang mengejar.
        void Warn(bool watched)
        {
            Threat = 0f;
            if (watched || PlayerHidden || DistanceToPlayer > warnDistance) return;
            ThreatAngle = Vector3.SignedAngle(Flat(cam.transform.forward), Flat(transform.position - player.position), Vector3.up);
            if (State != AngelState.Chase && State != AngelState.Rage && !CanTouchPlayer()) return;
            Threat = Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(warnDistance, warnFullDistance, DistanceToPlayer));
        }

        /// <summary>Menentukan apakah pemain di dalam loker ketahuan.</summary>
        void CheckLocker()
        {
            var current = PlayerHidden ? PlayerHiding.Instance.Current : null;
            if (current != hidingPlace)
            {
                hidingPlace = current;
                target = null;
                sinceSeenOnEntry = Time.time - brain.LastSeenTime;
            }
            if (current == null || target != null) return;
            bool searching = State != AngelState.Patrol && DistanceToPlayer <= checkLockerDistance;
            if (LockerRules.Finds(State == AngelState.Rage, sinceSeenOnEntry, current.Uses, searching)) target = current;
        }

        void PullFromLocker()
        {
            bool seen = sinceSeenOnEntry <= LockerRules.SeenWindow;
            target = null;
            if (!PlayerHiding.Instance.PullOut()) return;
            RunSession.Current.LoseLife(Time.time);
            if (NotificationUI.Instance != null)
                NotificationUI.Instance.Show(seen ? "Ia melihatmu masuk ke loker" : "Ia sudah hafal loker itu");
        }

        static bool PlayerHidden => PlayerHiding.Instance != null && PlayerHiding.Instance.IsHidden;

        void Walk(bool dark)
        {
            agent.isStopped = false;
            agent.stoppingDistance = dark ? darkStopDistance : 0f;
            var destination = target != null ? target.exit.position : brain.Destination;
            agent.speed = CurrentSpeed() * (dark ? darkBoost : 1f) * (slowLeft > 0f ? slowFactor : 1f);
            if (!hasGoal || (destination - goal).sqrMagnitude > 0.04f)
            {
                goal = destination;
                hasGoal = agent.SetDestination(goal);
            }
            SetScrape(agent.velocity.magnitude);

            stuckTimer += Time.deltaTime;
            if ((transform.position - stuckAnchor).sqrMagnitude > 0.09f)
            {
                stuckAnchor = transform.position;
                stuckTimer = 0f;
            }
        }

        float CurrentSpeed()
        {
            if (target != null && State != AngelState.Rage) return ChaseSpeed;
            switch (State)
            {
                case AngelState.Patrol: return patrolSpeed;
                case AngelState.Search: return searchSpeed;
                case AngelState.Investigate: return investigateSpeed;
                case AngelState.Rage: return Mathf.Min(maxSpeed, rageSpeed * SpeedScale);
                default: return ChaseSpeed;
            }
        }

        float ChaseSpeed => Mathf.Min(maxSpeed, chaseSpeeds[Mathf.Clamp(keys, 0, chaseSpeeds.Length - 1)] * SpeedScale);

        /// <summary>Sampai, atau tersangkut sehingga tujuan lain harus dipilih.</summary>
        bool HasArrived()
        {
            if (!hasGoal || agent.pathPending) return false;
            if (stuckTimer < StuckSeconds && agent.remainingDistance > ArriveDistance) return false;
            stuckTimer = 0f;
            return true;
        }

        bool WaitForDoor()
        {
            var door = DoorAhead();
            if (door != blockedBy)
            {
                blockedBy = door;
                doorTimer = 0f;
                if (door != null) door.Rattle();
            }
            if (door == null) return false;
            doorTimer += Time.deltaTime;
            stuckTimer = 0f;
            if (doorTimer < doorOpenSeconds) return true;
            door.Open(transform.position);
            blockedBy = null;
            return false;
        }

        Door DoorAhead()
        {
            if (!agent.hasPath) return null;
            var from = transform.position;
            var direction = Flat(agent.steeringTarget - from);
            if (direction.sqrMagnitude < 0.0001f) return null;
            var to = from + direction.normalized * 1.2f;
            foreach (var door in Door.All)
                if (!door.IsOpen && door.IsCrossedBy(from, to)) return door;
            return null;
        }

        void WatchStare(bool watched)
        {
            if (blackout == null) return;
            if (watched && DistanceToPlayer <= blackoutDistance) stareTimer += Time.deltaTime;
            else stareTimer = Mathf.Max(0f, stareTimer - Time.deltaTime * 0.5f);
            if (stareTimer < stareLimit) return;
            stareTimer = 0f;
            stareLimit = Random.Range(stareSeconds.x, stareSeconds.y);
            blackout.Trigger(0.7f, Random.Range(0.3f, 0.6f));
        }

        void SetPose()
        {
            if (visual == null) return;
            bool active = State == AngelState.Chase || State == AngelState.Rage;
            float d = DistanceToPlayer;
            visual.GantiPose(active && d <= attackPoseDistance ? "attack" : active && d <= pointPoseDistance ? "point" : "idle");
        }

        void Halt()
        {
            SetScrape(0f);
            if (!agent.isOnNavMesh) return;
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        void SetScrape(float speed)
        {
            if (scrapeSource == null) return;
            // Patung berhenti seketika, jadi suaranya juga.
            scrapeSource.volume = Mathf.Clamp01(speed / 3f);
            scrapeSource.pitch = Mathf.Lerp(0.8f, 1.25f, speed / maxSpeed);
        }

        bool ClearLine(Vector3 from, Vector3 to) =>
            !Physics.Linecast(from, to, out var hit, ~0, QueryTriggerInteraction.Ignore)
            || hit.transform.IsChildOf(player) || hit.transform.IsChildOf(transform);

        bool CanTouchPlayer() => ClearLine(transform.position + Vector3.up, player.position);

        bool CanSeePlayer()
        {
            if (PlayerHidden) return false;
            var eye = transform.position + Vector3.up * EyeHeight;
            var toPlayer = cam.transform.position - eye;
            if (toPlayer.sqrMagnitude > sightDistance * sightDistance) return false;
            if (Vector3.Angle(transform.forward, Flat(toPlayer)) > sightHalfAngle) return false;
            // Yang jongkok cukup tertutup badannya: kepala yang mengintip di atas meja tidak ia sadari.
            if (player.TryGetComponent<PlayerMovement>(out var body) && body.Crouching)
                return ClearLine(eye, cam.transform.position + Vector3.down * CrouchedChest);
            return ClearLine(eye, cam.transform.position) || ClearLine(eye, player.position);
        }

        bool IsVisibleToPlayer()
        {
            // Celah loker terlalu sempit untuk menahannya.
            if (BlackoutDirector.IsDark || PlayerHidden) return false;
            var eye = cam.transform.position;
            if ((transform.position - eye).sqrMagnitude > freezeDistance * freezeDistance) return false;
            foreach (float h in BodyHeights)
            {
                var point = transform.position + Vector3.up * h;
                var view = cam.WorldToViewportPoint(point);
                if (view.z <= 0 || view.x < 0 || view.x > 1 || view.y < 0 || view.y > 1) continue;
                if (ClearLine(eye, point)) return true;
            }
            return false;
        }
    }
}
