using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum LightGroup { A, B }


[RequireComponent(typeof(Collider))]
public class StopLine : MonoBehaviour
{
    [SerializeField] TrafficLight trafficLight;
    [SerializeField] LightGroup group = LightGroup.B;
    [SerializeField] float releaseGap = 0.7f;      // seconds between cars leaving on green

    [Header("Player")]
    [SerializeField] string playerTag = "carBody";
    [SerializeField] int redLightPoints = 100;
    [SerializeField] float playerCooldown = 3f;
    [SerializeField] UnityEvent<int> onPlayerRanRed;

    readonly List<TrafficCar> waiting = new List<TrafficCar>();
    float releaseTimer;
    int playerInside;
    float lastPlayerEvent = -999f;

    LightState State
    {
        get
        {
            if (trafficLight == null) return LightState.Green;
            return group == LightGroup.A ? trafficLight.StateA : trafficLight.StateB;
        }
    }

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
        trafficLight = FindFirstObjectByType<TrafficLight>();
    }

    void OnTriggerEnter(Collider other)
    {
        TrafficCar car = other.GetComponentInParent<TrafficCar>();
        if (car != null)
        {
            if (State != LightState.Green && !waiting.Contains(car))
            {
                waiting.Add(car);
                car.SetPaused(true);
            }
            return;
        }

        if (!IsPlayer(other)) return;

        playerInside++;
        if (playerInside == 1 && State == LightState.Red &&
            Time.time - lastPlayerEvent > playerCooldown)
        {
            lastPlayerEvent = Time.time;
            onPlayerRanRed.Invoke(redLightPoints);
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (IsPlayer(other)) playerInside = Mathf.Max(0, playerInside - 1);
    }

    void Update()
    {
        if (waiting.Count == 0 || State != LightState.Green) return;

        releaseTimer -= Time.deltaTime;
        if (releaseTimer > 0f) return;
        releaseTimer = releaseGap;

        TrafficCar car = waiting[0];
        waiting.RemoveAt(0);
        if (car != null) car.SetPaused(false);
    }

    // Never leave cars stuck if this line is switched off
    void OnDisable()
    {
        foreach (TrafficCar car in waiting)
        {
            if (car != null) car.SetPaused(false);
        }
        waiting.Clear();
    }

    bool IsPlayer(Collider other)
    {
        if (other.CompareTag(playerTag)) return true;

        Rigidbody rb = other.attachedRigidbody;
        return rb != null && rb.CompareTag(playerTag);
    }

    // Shows the line in the Scene view: green or red once the game is running
    void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Application.isPlaying
            ? (State == LightState.Green ? Color.green : Color.red)
            : Color.white;
        Gizmos.DrawWireCube(box.center, box.size);
    }
}