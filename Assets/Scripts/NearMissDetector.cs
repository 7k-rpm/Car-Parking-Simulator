using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Put this on the player car. It awards points when a traffic car passes close
// without touching (a touch is game over in your game, so it never awards then).
// Hook "On Near Miss" in the Inspector to your score system (it passes the points),
// and later to the Heat meter or a "CLOSE CALL!" popup.
public class NearMissDetector : MonoBehaviour
{
    [SerializeField] float radius = 3f;               // how close counts as a near miss
    [SerializeField] float minPlayerSpeed = 6f;       // m/s, no points for crawling past
    [SerializeField] int points = 50;
    [SerializeField] float cooldownPerCar = 3f;       // seconds before the same car can score again
    [SerializeField] float checkInterval = 0.1f;
    [SerializeField] UnityEvent<int> onNearMiss;

    readonly Collider[] buffer = new Collider[32];
    readonly HashSet<TrafficCar> inside = new HashSet<TrafficCar>();
    readonly HashSet<TrafficCar> current = new HashSet<TrafficCar>();
    readonly Dictionary<TrafficCar, float> lastAward = new Dictionary<TrafficCar, float>();

    float timer;
    float speed;
    Vector3 lastPosition;

    void Start()
    {
        lastPosition = transform.position;
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < checkInterval) return;

        // Speed from position change, so it works with any Unity physics version
        speed = (transform.position - lastPosition).magnitude / timer;
        lastPosition = transform.position;
        timer = 0f;

        // Which traffic cars are inside the radius right now?
        current.Clear();
        int count = Physics.OverlapSphereNonAlloc(transform.position, radius, buffer);
        for (int i = 0; i < count; i++)
        {
            TrafficCar car = buffer[i].GetComponentInParent<TrafficCar>();
            if (car != null) current.Add(car);
        }

        // A car that was inside and is now gone has passed us: award the near miss
        foreach (TrafficCar car in inside)
        {
            if (current.Contains(car) || car == null) continue;
            TryAward(car);
        }

        inside.Clear();
        foreach (TrafficCar car in current) inside.Add(car);
    }

    void TryAward(TrafficCar car)
    {
        if (speed < minPlayerSpeed) return;

        if (lastAward.TryGetValue(car, out float last) && Time.time - last < cooldownPerCar)
            return;

        lastAward[car] = Time.time;
        onNearMiss.Invoke(points);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}