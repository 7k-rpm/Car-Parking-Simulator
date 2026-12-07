using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

public enum PoliceState { Patrol, Chase, Search }

// One script for a police car in the chase levels. It does everything:
//   Patrol  : drives around its route (the corners of a block).
//   Chase   : it saw you, so it drives after you.
//   Search  : it lost you, so it goes to the last place it saw you and looks around.
//   then back to Patrol.
//
// Use this INSTEAD of TrafficCar and TowTruckVision on the police car.
// Touching the police car is game over, because the car is tagged "Obstacle".
//
// Hide to escape: break its line of sight (a building between you and it) and stay hidden.
// Select the police car in the Scene view to see its cone: yellow = patrol, red = chasing.
[RequireComponent(typeof(NavMeshAgent))]
public class PoliceChase : MonoBehaviour
{
    [Header("Patrol route")]
    [SerializeField] Transform[] patrolPoints;
    [Tooltip("Easier for a big city: make ONE empty object, put all patrol points inside it as children, and drag that object here. Then you can leave Patrol Points empty.")]
    [SerializeField] Transform patrolParent;
    [Tooltip("Tick this for a big city: the car picks a random point each time instead of going in order.")]
    [SerializeField] bool randomPatrol = false;
    [SerializeField] int startIndex = 0;           // the corner just AHEAD of where you placed the car
    [SerializeField] float patrolSpeed = 4f;
    [SerializeField] float reachDistance = 2f;

    [Header("Chase")]
    [SerializeField] float chaseSpeed = 8f;        // keep it a bit below your car's top speed
    [SerializeField] float chaseAcceleration = 12f;
    [SerializeField] float alertSeconds = 0.6f;    // it must see you this long before the chase starts
    [SerializeField] float loseSightSeconds = 4f;  // hidden this long = it gives up the chase
    [SerializeField] float searchSeconds = 4f;     // how long it looks around before going back to patrol

    [Header("Eyes while patrolling")]
    [SerializeField] Transform eyes;               // optional, defaults to this object
    [SerializeField] float viewRange = 25f;
    [SerializeField, Range(10f, 360f)] float viewAngle = 70f;
    [SerializeField] LayerMask blockers = ~0;      // what can hide you (buildings, cars...)

    [Header("Eyes while chasing (wider)")]
    [SerializeField] float chaseViewRange = 40f;
    [SerializeField, Range(10f, 360f)] float chaseViewAngle = 200f;

    [Header("Target")]
    [SerializeField] string targetTag = "carBody";
    [Tooltip("Level 8: the police car only notices you while you are inside a NoParkingZone. Leave unticked in levels 9 and 10.")]
    [SerializeField] bool onlyWhenInNoParkingZone = false;

    [Header("Events")]
    [SerializeField] UnityEvent<float> onAwarenessChanged;   // 0 to 1, hook to a Slider value
    [SerializeField] UnityEvent onChaseStarted;
    [SerializeField] UnityEvent onChaseEnded;

    // True while ANY police car is chasing you, searching for you, or can see you.
    // Level 9: use it so parking only counts when the police are not onto you.
    public static bool AnyAlerted
    {
        get
        {
            foreach (PoliceChase p in all)
                if (p != null && (p.state != PoliceState.Patrol || p.seeing)) return true;
            return false;
        }
    }

    static readonly List<PoliceChase> all = new List<PoliceChase>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { all.Clear(); }

    void OnEnable() { if (!all.Contains(this)) all.Add(this); }
    void OnDisable() { all.Remove(this); }

    public PoliceState State => state;
    public float Awareness => awareness;

    NavMeshAgent agent;
    HashSet<Collider> ownColliders;
    readonly RaycastHit[] hits = new RaycastHit[16];

    PoliceState state = PoliceState.Patrol;
    Transform target;
    Vector3 lastKnown;
    int index;
    float patrolAcceleration;

    bool seeing;
    bool paused;
    float seeTimer;
    float lostTimer;
    float searchTimer;
    float checkTimer;
    float destinationTimer;
    float awareness;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.autoBraking = false;
        patrolAcceleration = agent.acceleration;
        ownColliders = new HashSet<Collider>(GetComponentsInChildren<Collider>());
    }

    void Start()
    {
        patrolPoints = CollectPoints();

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            Debug.LogWarning("PoliceChase: add the patrol points.", this);
            enabled = false;
            return;
        }

        index = randomPatrol && patrolParent != null
            ? NearestPatrolPoint()
            : Mathf.Clamp(startIndex, 0, patrolPoints.Length - 1);
        EnterPatrol(false, false);
    }

    void Update()
    {
        if (paused) return;

        // Look for the player 10 times a second
        checkTimer -= Time.deltaTime;
        if (checkTimer <= 0f)
        {
            checkTimer = 0.1f;
            seeing = CanSeePlayer();
            if (seeing) lastKnown = target.position;
        }

        switch (state)
        {
            case PoliceState.Patrol: UpdatePatrol(); break;
            case PoliceState.Chase: UpdateChase(); break;
            case PoliceState.Search: UpdateSearch(); break;
        }

        PublishAwareness();
    }

    // ---------- Patrol ----------

    void UpdatePatrol()
    {
        if (seeing) seeTimer += Time.deltaTime;
        else seeTimer = Mathf.Max(0f, seeTimer - Time.deltaTime);

        if (seeTimer >= alertSeconds)
        {
            StartChase();
            return;
        }

        if (agent.pathPending) return;

        if (agent.remainingDistance <= reachDistance)
        {
            index = randomPatrol ? RandomOtherIndex() : (index + 1) % patrolPoints.Length;
            agent.SetDestination(patrolPoints[index].position);
        }
    }

    void EnterPatrol(bool announceEnd, bool pickNearest)
    {
        state = PoliceState.Patrol;
        seeTimer = 0f;

        agent.speed = patrolSpeed;
        agent.acceleration = patrolAcceleration;
        agent.isStopped = false;

        if (pickNearest) index = NearestPatrolPoint();
        agent.SetDestination(patrolPoints[index].position);

        if (announceEnd) onChaseEnded.Invoke();
    }

    // The list of points: the children of Patrol Parent if set, otherwise the Patrol Points list
    Transform[] CollectPoints()
    {
        if (patrolParent == null || patrolParent.childCount == 0) return patrolPoints;

        Transform[] list = new Transform[patrolParent.childCount];
        for (int i = 0; i < list.Length; i++) list[i] = patrolParent.GetChild(i);
        return list;
    }

    int RandomOtherIndex()
    {
        if (patrolPoints.Length < 2) return 0;

        int next = Random.Range(0, patrolPoints.Length);
        if (next == index) next = (next + 1) % patrolPoints.Length;
        return next;
    }

    int NearestPatrolPoint()
    {
        int best = 0;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < patrolPoints.Length; i++)
        {
            float d = (patrolPoints[i].position - transform.position).sqrMagnitude;
            if (d < bestDistance)
            {
                bestDistance = d;
                best = i;
            }
        }

        return best;
    }

    // ---------- Chase ----------

    void StartChase()
    {
        state = PoliceState.Chase;
        lostTimer = 0f;
        destinationTimer = 0f;

        agent.speed = chaseSpeed;
        agent.acceleration = chaseAcceleration;
        agent.isStopped = false;
        GoTo(lastKnown);

        onChaseStarted.Invoke();
    }

    void UpdateChase()
    {
        if (seeing) lostTimer = 0f;
        else lostTimer += Time.deltaTime;

        // While it sees you it follows you. While it doesn't, it drives to where it last saw you.
        destinationTimer -= Time.deltaTime;
        if (destinationTimer <= 0f)
        {
            destinationTimer = 0.2f;
            GoTo(lastKnown);
        }

        if (lostTimer >= loseSightSeconds) EnterSearch();
    }

    // ---------- Search ----------

    void EnterSearch()
    {
        state = PoliceState.Search;
        searchTimer = 0f;

        agent.speed = (patrolSpeed + chaseSpeed) * 0.5f;
        GoTo(lastKnown);
    }

    void UpdateSearch()
    {
        // Spotted again while searching: the chase is back on
        if (seeing)
        {
            StartChase();
            return;
        }

        searchTimer += Time.deltaTime;
        if (searchTimer >= searchSeconds) EnterPatrol(true, true);
    }

    // ---------- Helpers ----------

    void GoTo(Vector3 position)
    {
        // The player may be on grass or a pavement, so use the nearest spot on the NavMesh
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 6f, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    // Call from your game flow on game over / win / pause
    public void SetPaused(bool value)
    {
        paused = value;
        if (agent != null && agent.isOnNavMesh) agent.isStopped = value;
    }

    void PublishAwareness()
    {
        float a;
        switch (state)
        {
            case PoliceState.Patrol:
                a = Mathf.Clamp01(seeTimer / Mathf.Max(0.05f, alertSeconds));
                break;
            case PoliceState.Chase:
                a = seeing ? 1f : Mathf.Lerp(1f, 0.5f, lostTimer / Mathf.Max(0.1f, loseSightSeconds));
                break;
            default:
                a = Mathf.Lerp(0.5f, 0f, searchTimer / Mathf.Max(0.1f, searchSeconds));
                break;
        }

        if (Mathf.Abs(a - awareness) > 0.01f)
        {
            awareness = a;
            onAwarenessChanged.Invoke(a);
        }
    }

    bool CanSeePlayer()
    {
        if (target == null)
        {
            GameObject go = GameObject.FindWithTag(targetTag);
            if (go == null) return false;
            target = go.transform;
        }

        // Level 10: inside the safe zone the police cannot see you at all
        if (SafeZone.PlayerInside) return false;

        // Level 8 option: it can only NOTICE you inside the no-parking zone.
        // Once the chase has started, it follows you wherever you go.
        if (onlyWhenInNoParkingZone && state == PoliceState.Patrol && !NoParkingZone.PlayerInside)
            return false;

        bool chasing = state == PoliceState.Chase;
        float range = chasing ? chaseViewRange : viewRange;
        float angle = chasing ? chaseViewAngle : viewAngle;

        Transform eye = eyes != null ? eyes : transform;
        Vector3 origin = eye.position + Vector3.up * 0.8f;
        Vector3 aim = target.position + Vector3.up * 0.8f;
        Vector3 to = aim - origin;
        float dist = to.magnitude;

        if (dist > range) return false;
        if (dist < 0.1f) return true;

        // Is the player inside the cone? (flat, ignoring height)
        Vector3 flatForward = eye.forward; flatForward.y = 0f;
        Vector3 flatTo = to; flatTo.y = 0f;
        if (flatTo.sqrMagnitude > 0.01f && Vector3.Angle(flatForward, flatTo) > angle * 0.5f)
            return false;

        // Is anything in the way? The nearest thing the line hits must be the player's car.
        int count = Physics.RaycastNonAlloc(origin, to / dist, hits, dist, blockers,
                                            QueryTriggerInteraction.Ignore);

        float nearest = float.MaxValue;
        bool nearestIsPlayer = true;   // nothing in the way = the player is visible

        for (int i = 0; i < count; i++)
        {
            Collider c = hits[i].collider;
            if (ownColliders.Contains(c)) continue;

            if (hits[i].distance < nearest)
            {
                nearest = hits[i].distance;
                nearestIsPlayer = c.CompareTag(targetTag) || c.transform.root == target.root;
            }
        }

        return nearestIsPlayer;
    }

    // Cone (yellow, red while chasing) and patrol route (cyan) in the Scene view
    void OnDrawGizmosSelected()
    {
        Transform eye = eyes != null ? eyes : transform;
        Vector3 f = eye.forward; f.y = 0f;

        if (f.sqrMagnitude > 0.0001f)
        {
            f.Normalize();
            bool chasing = Application.isPlaying && state == PoliceState.Chase;
            float range = chasing ? chaseViewRange : viewRange;
            float half = (chasing ? chaseViewAngle : viewAngle) * 0.5f;

            Vector3 left = Quaternion.AngleAxis(-half, Vector3.up) * f * range;
            Vector3 right = Quaternion.AngleAxis(half, Vector3.up) * f * range;
            Vector3 p = eye.position;

            Gizmos.color = chasing ? Color.red : Color.yellow;
            Gizmos.DrawLine(p, p + left);
            Gizmos.DrawLine(p, p + right);
            Gizmos.DrawLine(p + left, p + right);
        }

        Transform[] pts = CollectPoints();
        if (pts == null || pts.Length == 0) return;

        Gizmos.color = Color.cyan;

        if (randomPatrol)
        {
            foreach (Transform t in pts)
                if (t != null) Gizmos.DrawSphere(t.position, 1.2f);
            return;
        }

        if (pts.Length < 2) return;
        for (int i = 0; i < pts.Length; i++)
        {
            Transform a = pts[i];
            Transform b = pts[(i + 1) % pts.Length];
            if (a != null && b != null) Gizmos.DrawLine(a.position, b.position);
        }
    }
}