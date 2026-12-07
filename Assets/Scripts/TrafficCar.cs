using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// NavMesh traffic car.
// Place the car on the blue NavMesh, assign the waypoints in driving order, and set
// Start Index to the waypoint AHEAD of where you placed it (first waypoint = 0).
//
// Warp To Start At End (ticked by default): when the car reaches the LAST waypoint it
// jumps back to the FIRST waypoint and keeps driving, so cars never turn around and you
// don't need a closed loop. Put the last waypoint out of the player's view.
//
// Keep Distance (ticked by default): the car stops behind another traffic car that is
// driving the same way, and drives on when the gap opens. This makes a line of cars queue
// up neatly at a red light. It only looks for other TrafficCar objects, so it never
// brakes for the player (you can still drive at them) or for walls and barriers.
[RequireComponent(typeof(NavMeshAgent))]
public class TrafficCar : MonoBehaviour
{
    [SerializeField] Transform[] points;
    [SerializeField] int startIndex = 0;          // the NEXT waypoint this car drives to first
    [SerializeField] float speed = 6f;
    [SerializeField] float acceleration = 8f;
    [SerializeField] float reachDistance = 1.5f;
    [SerializeField] bool loop = true;
    [SerializeField] bool warpToStartAtEnd = true;

    [Header("Random roam (big city levels)")]
    [Tooltip("Tick to drive to random points instead of following the Points list. Leave unticked in levels 6 and 7.")]
    [SerializeField] bool randomRoam = false;
    [Tooltip("An empty object with the roam points as children. Use the same one for every car.")]
    [SerializeField] Transform roamParent;
    [Tooltip("The next point is picked only from points closer than this, so the car doesn't cross the whole city.")]
    [SerializeField] float maxHop = 80f;

    [Header("Queueing (stop behind the car in front)")]
    [SerializeField] bool keepDistance = true;
    [SerializeField] float frontOffset = 2.5f;    // from the car's centre to its nose
    [SerializeField] float followDistance = 5f;   // stop when another car is closer than this
    [SerializeField] float checkHeight = 0.6f;    // height of the "eye" above the road
    [Tooltip("Blocked this long = ignore the car in front for a moment, so nobody is stuck forever.")]
    [SerializeField] float stuckSeconds = 3f;

    NavMeshAgent agent;
    int index;

    // Two separate reasons to stand still. The car drives only when both are false.
    bool pausedByScript;    // set by StopLine, pause, game over...
    bool blockedAhead;      // another car is in front

    float checkTimer;
    float blockedTimer;
    float ignoreUntil;

    // Roam points that some car is already driving to (so cars spread out)
    static readonly HashSet<Transform> claimed = new HashSet<Transform>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { claimed.Clear(); }

    readonly RaycastHit[] hits = new RaycastHit[8];

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = speed;
        agent.acceleration = acceleration;
        agent.autoBraking = false; // keeps speed through waypoints
    }

    void Start()
    {
        if (randomRoam && roamParent != null && roamParent.childCount > 0)
        {
            points = new Transform[roamParent.childCount];
            for (int i = 0; i < points.Length; i++) points[i] = roamParent.GetChild(i);

            index = NearestPoint();
            int first = RandomNextPoint();
            index = first >= 0 ? first : index;
            claimed.Add(points[index]);
            agent.SetDestination(points[index].position);
            return;
        }

        if (points == null || points.Length == 0)
        {
            enabled = false;
            return;
        }

        index = Mathf.Clamp(startIndex, 0, points.Length - 1);
        agent.SetDestination(points[index].position);
    }

    void Update()
    {
        if (keepDistance)
        {
            checkTimer -= Time.deltaTime;
            if (checkTimer <= 0f)
            {
                checkTimer = 0.1f;

                bool now = Time.time >= ignoreUntil && CarAhead();

                // Deadlock breaker
                if (now) blockedTimer += 0.1f;
                else blockedTimer = 0f;

                if (blockedTimer >= stuckSeconds)
                {
                    blockedTimer = 0f;
                    ignoreUntil = Time.time + 2.5f;
                    now = false;
                }

                if (now != blockedAhead)
                {
                    blockedAhead = now;
                    ApplyStop();
                }
            }
        }

        if (agent.pathPending) return;

        if (agent.remainingDistance <= reachDistance)
        {
            if (randomRoam && roamParent != null)
            {
                int next = RandomNextPoint();
                SetRoamIndex(next >= 0 ? next : index);
                agent.SetDestination(points[index].position);
                return;
            }

            index++;

            if (index >= points.Length)
            {
                if (warpToStartAtEnd)
                {
                    // Jump back to the first waypoint and head for the second one
                    agent.Warp(points[0].position);
                    index = Mathf.Min(1, points.Length - 1);
                    agent.SetDestination(points[index].position);
                    return;
                }

                if (!loop)
                {
                    pausedByScript = true;
                    ApplyStop();
                    enabled = false;
                    return;
                }

                index = 0;
            }

            agent.SetDestination(points[index].position);
        }
    }

    int NearestPoint()
    {
        int best = 0;
        float bestD = float.MaxValue;
        for (int i = 0; i < points.Length; i++)
        {
            float d = (points[i].position - transform.position).sqrMagnitude;
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }

    void SetRoamIndex(int i)
    {
        if (points != null && index >= 0 && index < points.Length) claimed.Remove(points[index]);
        index = i;
        claimed.Add(points[index]);
    }

    void OnDisable()
    {
        if (randomRoam && points != null && index >= 0 && index < points.Length)
            claimed.Remove(points[index]);
    }

    // A random point: not the current one, not too far, not too close, in FRONT of the car,
    // and (first choice) not already taken by another car
    int RandomNextPoint()
    {
        if (points.Length < 2) return 0;

        for (int pass = 0; pass < 2; pass++)
        {
            bool avoidClaimed = pass == 0;

            for (int tries = 0; tries < 16; tries++)
            {
                int i = Random.Range(0, points.Length);
                if (i == index) continue;
                if (avoidClaimed && claimed.Contains(points[i])) continue;

                Vector3 to = points[i].position - transform.position;
                to.y = 0f;
                float d = to.magnitude;

                if (d > maxHop || d < 12f) continue;
                if (Vector3.Dot(transform.forward, to / d) < 0.5f) continue;

                return i;
            }
        }

        // Nothing suitable in front (road end or edge of the city): never sit still.
        // Take the point that is closest to "straight ahead", even if it means turning back.
        int best = -1;
        float bestDot = -2f;
        for (int i = 0; i < points.Length; i++)
        {
            if (i == index) continue;

            Vector3 to = points[i].position - transform.position;
            to.y = 0f;
            float d = to.magnitude;
            if (d < 12f || d > maxHop * 2f) continue;

            float dot = Vector3.Dot(transform.forward, to / d);
            if (claimed.Contains(points[i])) dot -= 0.3f;
            if (dot > bestDot) { bestDot = dot; best = i; }
        }

        if (best >= 0) return best;

        // Still nothing: any other point
        int r = Random.Range(0, points.Length);
        return r == index ? (r + 1) % points.Length : r;
    }

    // Call from your game flow on game over / win / pause, or from a StopLine
    public void SetPaused(bool paused)
    {
        pausedByScript = paused;
        ApplyStop();
    }

    void ApplyStop()
    {
        if (agent != null && agent.isOnNavMesh)
            agent.isStopped = pausedByScript || blockedAhead;
    }

    // Is another traffic car, driving the same way, close in front of this one?
    bool CarAhead()
    {
        Vector3 origin = transform.position + transform.forward * frontOffset + Vector3.up * checkHeight;

        int count = Physics.RaycastNonAlloc(origin, transform.forward, hits, followDistance,
                                            ~0, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            TrafficCar other = hits[i].collider.GetComponentInParent<TrafficCar>();
            if (other == null || other == this) continue;

            // Only cars going the same way count. Oncoming and crossing cars are ignored.
            if (Vector3.Dot(transform.forward, other.transform.forward) > 0.5f)
                return true;
        }

        return false;
    }

    // Select a car in the Scene view to see its route (cyan) and its "look ahead" line (yellow)
    void OnDrawGizmosSelected()
    {
        if (keepDistance)
        {
            Vector3 origin = transform.position + transform.forward * frontOffset + Vector3.up * checkHeight;
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(origin, origin + transform.forward * followDistance);
        }

        if (points == null || points.Length < 2) return;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < points.Length - 1; i++)
        {
            if (points[i] != null && points[i + 1] != null)
                Gizmos.DrawLine(points[i].position, points[i + 1].position);
        }
    }
}