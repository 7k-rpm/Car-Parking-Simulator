using UnityEngine;
using UnityEngine.Events;

public class ParkingSpot : MonoBehaviour
{
    [Header("References")]
    public Renderer highlightRenderer;
    public Transform car;
    public ScoreManager scoreManager;
    public GameTimer gameTimer;
    public GameManager gameManager;

    [Header("Colors")]
    public Color waitingColor = new Color(1f, 1f, 0f, 0.4f);
    public Color parkedColor = new Color(0f, 1f, 0f, 0.5f);

    [Header("Parking Conditions")]
    public float maxSpeedToCount = 0.3f;
    public float maxAngleDifference = 10f;
    public float requiredParkingTime = 3f;
    public float maxCenterDistance = 2f;

    [Header("Chase levels (9 and 10). Leave all of this alone in levels 1 to 8")]
    [Tooltip("Parking only counts while NO police car is chasing, searching or looking at you.")]
    public bool onlyWhenPoliceUnaware = false;
    [Tooltip("Level 10 hidden spots: finishing this spot does NOT end the level. It only counts towards unlocking the safe zone.")]
    public bool isCheckpoint = false;
    public int checkpointPoints = 200;
    public UnityEvent onCheckpointDone;
    public UnityEvent<float> onHoldProgress;   // 0 to 1, hook to a Slider value

    public bool Completed => completed;

    private bool carInside, isParked, completed;
    private float parkingTimer;
    private float bestAngle;
    private Rigidbody carRb;
    private Collider carCollider;

    void Start()
    {
        // Fill in anything you forgot to drag in
        if (car == null)
        {
            GameObject go = GameObject.FindWithTag("carBody");
            if (go != null)
            {
                Rigidbody rb = go.GetComponentInParent<Rigidbody>();
                car = rb != null ? rb.transform : go.transform;
            }
        }
        if (scoreManager == null) scoreManager = FindFirstObjectByType<ScoreManager>();
        if (gameTimer == null) gameTimer = FindFirstObjectByType<GameTimer>();
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();

        if (car != null)
        {
            carRb = car.GetComponent<Rigidbody>();
            carCollider = car.GetComponent<Collider>();
        }
        SetHighlight(waitingColor);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("carBody")) carInside = true;
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("carBody")) return;
        carInside = false;
        isParked = false;
        parkingTimer = 0f;
        onHoldProgress.Invoke(0f);
        if (!completed) SetHighlight(waitingColor);
    }

    void Update()
    {
        if (completed || !carInside || carRb == null) return;

        float speed = carRb.linearVelocity.magnitude;
        bestAngle = Mathf.Min(Vector3.Angle(car.forward, transform.forward),
                              Vector3.Angle(-car.forward, transform.forward));

        bool policeBlocking = onlyWhenPoliceUnaware && PoliceChase.AnyAlerted;
        bool correctlyParked = speed <= maxSpeedToCount && bestAngle <= maxAngleDifference
                               && !policeBlocking;

        if (correctlyParked)
        {
            parkingTimer += Time.deltaTime;
            if (!isParked) { isParked = true; SetHighlight(parkedColor); }
            onHoldProgress.Invoke(Mathf.Clamp01(parkingTimer / Mathf.Max(0.1f, requiredParkingTime)));
            if (parkingTimer >= requiredParkingTime) OnParkedSuccessfully();
        }
        else
        {
            parkingTimer = 0f;
            onHoldProgress.Invoke(0f);
            if (isParked) { isParked = false; SetHighlight(waitingColor); }
        }
    }

    void OnParkedSuccessfully()
    {
        completed = true;

        // A checkpoint (level 10 hidden spot) only counts towards the safe zone
        if (isCheckpoint)
        {
            SetHighlight(parkedColor);
            if (scoreManager != null) scoreManager.AddPoints(checkpointPoints);
            onCheckpointDone.Invoke();
            return;
        }

        float centerScore = 1f;
        if (carCollider != null)
        {
            Vector3 offset = carCollider.bounds.center - transform.position;
            offset.y = 0f;
            centerScore = 1f - Mathf.Clamp01(offset.magnitude / maxCenterDistance);
        }
        float angleScore = 1f - Mathf.Clamp01(bestAngle / maxAngleDifference);
        float accuracy = (centerScore + angleScore) * 0.5f;

        gameTimer.StopTimer();
        int points = scoreManager.AddParkingScore(accuracy, gameTimer.timeRemaining);
        gameManager.LevelComplete(points, scoreManager.GetStars(accuracy));
    }

    void SetHighlight(Color c)
    {
        if (highlightRenderer != null) highlightRenderer.material.color = c;
    }
}