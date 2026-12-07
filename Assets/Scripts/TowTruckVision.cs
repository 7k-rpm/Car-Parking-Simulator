using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Put this on the tow truck. It "sees" the player's car inside a cone, and buildings or
// other objects can block its view. While it sees the player inside the No Parking Zone,
// a "spotted" meter fills up. A full meter means the player is caught (towed).
// When the truck stops seeing the player, the meter slowly drains again.
//
// Select the truck in the Scene view to see the cone: yellow = not seeing, red = seeing.
// If the cone points the wrong way, make an empty child object whose blue arrow faces
// the front of the truck, and drag it into "Eyes".
public class TowTruckVision : MonoBehaviour
{
    [Header("Eyes")]
    [SerializeField] Transform eyes;                  // optional, defaults to this object
    [SerializeField] float viewRange = 25f;
    [SerializeField, Range(10f, 180f)] float viewAngle = 70f;   // full width of the cone
    [SerializeField] LayerMask blockers = ~0;         // what can hide the player

    [Header("Target")]
    [SerializeField] string targetTag = "carBody";
    [SerializeField] bool onlyWhenInNoParkingZone = true;

    [Header("Spotted meter")]
    [SerializeField] float secondsToCatch = 1.5f;     // seeing the player this long = caught
    [SerializeField] float secondsToCalm = 2.5f;      // time for a full meter to drain

    [Header("Events")]
    [SerializeField] UnityEvent<float> onAwarenessChanged;   // 0 to 1, hook to a Slider value
    [SerializeField] UnityEvent onSpotted;            // the moment the truck starts seeing you
    [SerializeField] UnityEvent onLost;               // the moment it stops seeing you
    [SerializeField] UnityEvent onCaught;             // meter full = busted

    const float CheckInterval = 0.1f;

    readonly RaycastHit[] hits = new RaycastHit[16];
    HashSet<Collider> ownColliders;
    Transform target;
    float awareness;
    float checkTimer;
    bool seeing;
    bool caught;

    public float Awareness => awareness;
    public bool IsSeeingPlayer => seeing;

    void Awake()
    {
        ownColliders = new HashSet<Collider>(GetComponentsInChildren<Collider>());
    }

    void Update()
    {
        if (caught) return;

        checkTimer -= Time.deltaTime;
        if (checkTimer <= 0f)
        {
            checkTimer = CheckInterval;

            bool now = CanSeePlayer();
            if (now != seeing)
            {
                seeing = now;
                if (seeing) onSpotted.Invoke();
                else onLost.Invoke();
            }
        }

        float rate = seeing
            ? 1f / Mathf.Max(0.1f, secondsToCatch)
            : -1f / Mathf.Max(0.1f, secondsToCalm);

        float old = awareness;
        awareness = Mathf.Clamp01(awareness + rate * Time.deltaTime);

        if (!Mathf.Approximately(old, awareness))
            onAwarenessChanged.Invoke(awareness);

        if (awareness >= 1f)
        {
            caught = true;
            onCaught.Invoke();
        }
    }

    // Call this if your game lets the player retry without reloading the scene
    public void ResetMeter()
    {
        awareness = 0f;
        seeing = false;
        caught = false;
        onAwarenessChanged.Invoke(0f);
    }

    bool CanSeePlayer()
    {
        if (target == null)
        {
            GameObject go = GameObject.FindWithTag(targetTag);
            if (go == null) return false;
            target = go.transform;
        }

        if (onlyWhenInNoParkingZone && !NoParkingZone.PlayerInside) return false;

        Transform eye = eyes != null ? eyes : transform;
        Vector3 origin = eye.position;
        Vector3 aim = target.position + Vector3.up * 0.5f;
        Vector3 to = aim - origin;
        float dist = to.magnitude;

        if (dist > viewRange) return false;
        if (dist < 0.1f) return true;

        // Is the player inside the cone? (flat, ignoring height)
        Vector3 flatForward = eye.forward; flatForward.y = 0f;
        Vector3 flatTo = to; flatTo.y = 0f;
        if (flatTo.sqrMagnitude > 0.01f && Vector3.Angle(flatForward, flatTo) > viewAngle * 0.5f)
            return false;

        // Is anything in the way? The nearest thing the line hits must be the player's car.
        int count = Physics.RaycastNonAlloc(origin, to / dist, hits, dist, blockers,
                                            QueryTriggerInteraction.Ignore);

        float nearest = float.MaxValue;
        bool nearestIsPlayer = true;   // nothing in the way = the player is visible

        for (int i = 0; i < count; i++)
        {
            Collider c = hits[i].collider;
            if (ownColliders.Contains(c)) continue;   // ignore the truck's own body

            if (hits[i].distance < nearest)
            {
                nearest = hits[i].distance;
                nearestIsPlayer = c.CompareTag(targetTag) || c.transform.root == target.root;
            }
        }

        return nearestIsPlayer;
    }

    void OnDrawGizmosSelected()
    {
        Transform eye = eyes != null ? eyes : transform;

        Vector3 f = eye.forward; f.y = 0f;
        if (f.sqrMagnitude < 0.0001f) return;
        f.Normalize();

        float half = viewAngle * 0.5f;
        Vector3 left = Quaternion.AngleAxis(-half, Vector3.up) * f * viewRange;
        Vector3 right = Quaternion.AngleAxis(half, Vector3.up) * f * viewRange;
        Vector3 p = eye.position;

        Gizmos.color = seeing ? Color.red : Color.yellow;
        Gizmos.DrawLine(p, p + left);
        Gizmos.DrawLine(p, p + right);
        Gizmos.DrawLine(p + left, p + right);
    }
}