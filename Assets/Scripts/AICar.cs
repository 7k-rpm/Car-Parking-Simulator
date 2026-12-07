using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class AICar : MonoBehaviour
{
    [Header("Route")]
    public Transform[] waypoints;            // keep these on the road's centre line, in driving order
    public bool reverseDirection = false;    // tick for oncoming traffic (same waypoints, other lane)
    public float laneOffset = -2.5f;         // sideways shift: negative = left lane (India), positive = right

    [Header("Start")]
    public bool startWhereIPlaced = true;    // start from the car's own position, no teleport
    public int startIndex = 0;               // only used when the box above is unticked

    [Header("Driving")]
    public float speed = 6f;
    public float minCornerSpeed = 2.5f;
    public float acceleration = 4f;
    public float turnSpeed = 120f;
    public float reachDistance = 1.5f;

    [Header("Obstacle check")]
    public float lookAhead = 6f;
    public float frontOffset = 2.2f;

    private Rigidbody rb;
    private int index;
    private float currentSpeed;

    int Step => reverseDirection ? -1 : 1;
    int Wrap(int i) { int n = waypoints.Length; return ((i % n) + n) % n; }
    int Next(int i) => Wrap(i + Step);
    int Prev(int i) => Wrap(i - Step);

    // the waypoint shifted sideways into this car's lane (corners handled)
    Vector3 LanePoint(int i)
    {
        Vector3 p = waypoints[i].position;
        Vector3 dirIn = p - waypoints[Prev(i)].position; dirIn.y = 0f;
        Vector3 dirOut = waypoints[Next(i)].position - p; dirOut.y = 0f;
        if (dirIn.sqrMagnitude < 0.0001f || dirOut.sqrMagnitude < 0.0001f) return p;

        Vector3 rightIn = Vector3.Cross(Vector3.up, dirIn.normalized);
        Vector3 rightOut = Vector3.Cross(Vector3.up, dirOut.normalized);
        Vector3 miter = rightIn + rightOut;
        if (miter.sqrMagnitude < 0.0001f) return p + rightIn * laneOffset;

        miter.Normalize();
        return p + miter * (laneOffset / Mathf.Max(0.5f, Vector3.Dot(miter, rightIn)));
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void Start()
    {
        if (waypoints == null || waypoints.Length < 2) { enabled = false; return; }

        if (startWhereIPlaced)
        {
            // find the waypoint nearest to where the car was placed
            int nearest = 0;
            float best = float.MaxValue;
            for (int i = 0; i < waypoints.Length; i++)
            {
                float d = (waypoints[i].position - transform.position).sqrMagnitude;
                if (d < best) { best = d; nearest = i; }
            }
            // if that waypoint is behind the car, head for the next one
            if (Vector3.Dot(transform.forward, waypoints[nearest].position - transform.position) < 0f)
                nearest = Next(nearest);
            index = nearest;
        }
        else
        {
            startIndex = Mathf.Clamp(startIndex, 0, waypoints.Length - 1);
            Vector3 start = LanePoint(startIndex);
            index = Next(startIndex);
            Vector3 dir = LanePoint(index) - start; dir.y = 0f;
            rb.position = new Vector3(start.x, waypoints[startIndex].position.y, start.z);
            if (dir.sqrMagnitude > 0.0001f) rb.rotation = Quaternion.LookRotation(dir);
        }
    }

    void FixedUpdate()
    {
        if (waypoints == null || waypoints.Length < 2) return;

        Vector3 toTarget = LanePoint(index) - rb.position;
        toTarget.y = 0f;

        if (toTarget.magnitude < reachDistance)
        {
            index = Next(index);
            return;
        }

        Quaternion rot = Quaternion.RotateTowards(rb.rotation,
            Quaternion.LookRotation(toTarget), turnSpeed * Time.fixedDeltaTime);

        // brake for anything tagged Obstacle or for the player's car
        bool blocked = false;
        Vector3 origin = rb.position + transform.forward * frontOffset + Vector3.up * 0.5f;
        if (Physics.Raycast(origin, transform.forward, out RaycastHit hit, lookAhead,
                            ~0, QueryTriggerInteraction.Ignore))
            blocked = hit.collider.CompareTag("Obstacle") || hit.collider.CompareTag("carBody");

        // slow down for corners
        float angle = Vector3.Angle(transform.forward, toTarget);
        float cornerFactor = Mathf.InverseLerp(70f, 10f, angle);
        float targetSpeed = Mathf.Lerp(minCornerSpeed, speed, cornerFactor);

        currentSpeed = Mathf.MoveTowards(currentSpeed, blocked ? 0f : targetSpeed,
                                         acceleration * Time.fixedDeltaTime);

        rb.MoveRotation(rot);
        rb.MovePosition(rb.position + rot * Vector3.forward * currentSpeed * Time.fixedDeltaTime);
    }

    // select a car in the Scene view to see the line it will drive (cyan)
    void OnDrawGizmosSelected()
    {
        if (waypoints == null || waypoints.Length < 2) return;
        Gizmos.color = Color.cyan;
        for (int i = 0; i < waypoints.Length; i++)
            Gizmos.DrawLine(LanePoint(i), LanePoint(Next(i)));
    }
}