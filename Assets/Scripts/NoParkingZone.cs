using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class NoParkingZone : MonoBehaviour
{
    [SerializeField] string playerTag = "carBody";
    [SerializeField] UnityEvent onPlayerEnter;
    [SerializeField] UnityEvent onPlayerExit;

    // True while the player is inside any No Parking Zone
    public static bool PlayerInside => zonesInside > 0;

    static int zonesInside;
    int insideCount;   // player colliders inside THIS box

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        zonesInside = 0;
    }

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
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