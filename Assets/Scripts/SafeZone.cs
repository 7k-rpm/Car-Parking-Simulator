using UnityEngine;
using UnityEngine.Events;

// While the player's car is inside this zone, the police cannot see it (they lose you).
// Put it on the safe zone object (same object as a HoldZone, with a trigger Box Collider).
// You can use several boxes: they work together.
[RequireComponent(typeof(Collider))]
public class SafeZone : MonoBehaviour
{
    [SerializeField] string playerTag = "carBody";
    [SerializeField] UnityEvent onPlayerEnter;
    [SerializeField] UnityEvent onPlayerExit;

    // True while the player is inside any Safe Zone
    public static bool PlayerInside => zonesInside > 0;

    static int zonesInside;
    int insideCount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { zonesInside = 0; }

    void Reset()
    {
        // Use the Box Collider (a mesh collider cannot be a trigger)
        Collider c = GetComponent<BoxCollider>();
        if (c == null) c = GetComponent<Collider>();
        c.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other)) return;

        insideCount++;
        if (insideCount == 1)
        {
            zonesInside++;
            if (zonesInside == 1) onPlayerEnter.Invoke();
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other)) return;

        insideCount = Mathf.Max(0, insideCount - 1);
        if (insideCount == 0) Leave();
    }

    void OnDisable()
    {
        if (insideCount > 0)
        {
            insideCount = 0;
            Leave();
        }
    }

    void Leave()
    {
        zonesInside = Mathf.Max(0, zonesInside - 1);
        if (zonesInside == 0) onPlayerExit.Invoke();
    }

    bool IsPlayer(Collider other)
    {
        if (other.CompareTag(playerTag)) return true;

        Rigidbody rb = other.attachedRigidbody;
        return rb != null && rb.CompareTag(playerTag);
    }
}