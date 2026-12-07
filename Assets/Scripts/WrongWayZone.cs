using UnityEngine;
using UnityEngine.Events;


[RequireComponent(typeof(Collider))]
public class WrongWayZone : MonoBehaviour
{
    [SerializeField] string playerTag = "Player";
    [SerializeField] UnityEvent onEnterWrongWay;
    [SerializeField] UnityEvent onExitWrongWay;

    // How many boxes the player is inside right now (shared by all boxes)
    static int zonesInside;

    // Colliders of the player inside THIS box (the car can have several colliders)
    int insideCount;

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
            if (zonesInside == 1) onEnterWrongWay.Invoke();
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other)) return;

        insideCount = Mathf.Max(0, insideCount - 1);
        if (insideCount == 0) LeaveZone();
    }

    // If this box is switched off while the player is inside, count it as leaving
    void OnDisable()
    {
        if (insideCount > 0)
        {
            insideCount = 0;
            LeaveZone();
        }
    }

    void LeaveZone()
    {
        zonesInside = Mathf.Max(0, zonesInside - 1);
        if (zonesInside == 0) onExitWrongWay.Invoke();
    }

    bool IsPlayer(Collider other)
    {
        // Works whether the tag is on the collider or on the root with the Rigidbody
        if (other.CompareTag(playerTag)) return true;

        Rigidbody rb = other.attachedRigidbody;
        return rb != null && rb.CompareTag(playerTag);
    }
}