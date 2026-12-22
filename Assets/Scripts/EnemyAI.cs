using SeventhFloor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Angel sementara: membeku saat dilihat dan mengejar saat pemain berpaling.</summary>
public class EnemyAI : MonoBehaviour
{
    public Transform player;
    public Transform playerCamera;
    public DoctorVisual visualController;

    [Header("Kecepatan untuk 0, 1, 2, dan 3 kunci")]
    public float[] speedByKeys = { 4.5f, 5f, 5.5f, 6.5f };

    [Header("Jarak")]
    public float jarakPoint = 8f;
    public float jarakAttack = 2.5f;
    public float jarakKena = 1.5f;
    public float jarakTerlihat = 20f;

    static readonly float[] BodyHeights = { 0.3f, 1.1f, 1.8f };

    NavMeshAgent agent;
    Camera cam;
    bool hunting;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (player == null) player = GameObject.FindGameObjectWithTag("Player").transform;
        if (playerCamera == null) playerCamera = Camera.main.transform;
        cam = playerCamera.GetComponent<Camera>();
        if (visualController == null) visualController = GetComponentInChildren<DoctorVisual>();

        // Agen baru boleh aktif setelah lantai dan jalurnya selesai dibangun.
        transform.position = FloorBuilder.Instance.AngelSpawn;
        agent.enabled = true;
        agent.autoBraking = false;
        agent.stoppingDistance = 0f;
        agent.angularSpeed = 720f;
        agent.acceleration = 40f;
        SetKeys(0);
    }

    public void BeginHunt() => hunting = true;

    public void StopHunt()
    {
        hunting = false;
        Freeze();
    }

    public void SetKeys(int keys) => agent.speed = speedByKeys[Mathf.Clamp(keys, 0, speedByKeys.Length - 1)];

    public void Relocate(Vector3 position)
    {
        agent.Warp(position);
        agent.ResetPath();
    }

    void Update()
    {
        if (!hunting || RunSession.Current.IsOver || !agent.isOnNavMesh) return;
        // Pose tidak boleh berubah saat ditatap: ia patung.
        if (IsVisibleToPlayer()) { Freeze(); return; }

        agent.isStopped = false;
        agent.SetDestination(player.position);

        float distance = Vector3.Distance(transform.position, new Vector3(player.position.x, transform.position.y, player.position.z));
        visualController.GantiPose(distance <= jarakAttack ? "attack" : distance <= jarakPoint ? "point" : "idle");
        if (distance <= jarakKena && CanTouchPlayer())
            RunSession.Current.LoseLife(Time.time);
    }

    bool CanTouchPlayer() =>
        !Physics.Linecast(transform.position + Vector3.up, player.position, out var hit, ~0, QueryTriggerInteraction.Ignore)
        || hit.transform.IsChildOf(player) || hit.transform.IsChildOf(transform);

    void Freeze()
    {
        if (!agent.isOnNavMesh) return;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
    }

    bool IsVisibleToPlayer()
    {
        if ((transform.position - playerCamera.position).sqrMagnitude > jarakTerlihat * jarakTerlihat) return false;
        foreach (float h in BodyHeights)
        {
            var point = transform.position + Vector3.up * h;
            var view = cam.WorldToViewportPoint(point);
            if (view.z <= 0 || view.x < 0 || view.x > 1 || view.y < 0 || view.y > 1) continue;
            if (!Physics.Linecast(playerCamera.position, point, out var hit, ~0, QueryTriggerInteraction.Ignore)
                || hit.transform.IsChildOf(transform)) return true;
        }
        return false;
    }
}
