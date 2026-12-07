using UnityEngine;
using UnityEngine.Events;

// Level 10: park in all the hidden spots (ParkingSpot) and the safe zone unlocks.
// Put this on an empty object called "SpotChain".
// The safe zone object starts switched off here and is switched on when every spot is done.
public class SpotChain : MonoBehaviour
{
    [SerializeField] ParkingSpot[] hiddenSpots;
    [SerializeField] GameObject safeZone;           // the safe zone object (it is hidden at the start)

    [Header("Events")]
    [SerializeField] UnityEvent<int> onSpotDone;    // how many spots are done so far
    [SerializeField] UnityEvent onAllSpotsDone;     // the safe zone has just unlocked

    int done;

    void Start()
    {
        if (safeZone != null) safeZone.SetActive(false);

        foreach (ParkingSpot spot in hiddenSpots)
        {
            if (spot != null) spot.onCheckpointDone.AddListener(SpotFinished);
        }
    }

    void SpotFinished()
    {
        done++;
        onSpotDone.Invoke(done);

        if (done >= hiddenSpots.Length)
        {
            if (safeZone != null) safeZone.SetActive(true);
            onAllSpotsDone.Invoke();
        }
    }
}