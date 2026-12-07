using UnityEngine;

public enum LightState { Red, Yellow, Green }


[System.Serializable]
public class LampSet
{
    public GameObject red;
    public GameObject yellow;
    public GameObject green;

    public void Show(LightState state)
    {
        if (red != null) red.SetActive(state == LightState.Red);
        if (yellow != null) yellow.SetActive(state == LightState.Yellow);
        if (green != null) green.SetActive(state == LightState.Green);
    }
}


public class TrafficLight : MonoBehaviour
{
    [Header("Timing (seconds)")]
    [SerializeField] float greenA = 4f;       // player's road
    [SerializeField] float greenB = 14f;      // cross road
    [SerializeField] float yellowTime = 2f;
    [SerializeField] float allRedTime = 1f;
    [SerializeField] float startOffset = 6f;  // how far into the cycle the level starts

    [Header("Lamps (optional)")]
    [SerializeField] LampSet lampsA;
    [SerializeField] LampSet lampsB;

    public LightState StateA { get; private set; } = LightState.Red;
    public LightState StateB { get; private set; } = LightState.Red;

    float elapsed;

    void Start()
    {
        elapsed = startOffset;
        Evaluate();
        lampsA.Show(StateA);
        lampsB.Show(StateB);
    }

    void Update()
    {
        elapsed += Time.deltaTime;

        LightState oldA = StateA;
        LightState oldB = StateB;
        Evaluate();

        if (StateA != oldA) lampsA.Show(StateA);
        if (StateB != oldB) lampsB.Show(StateB);
    }

    void Evaluate()
    {
        float cycle = greenA + yellowTime + allRedTime + greenB + yellowTime + allRedTime;
        float t = Mathf.Repeat(elapsed, Mathf.Max(0.1f, cycle));

        if (t < greenA) { Set(LightState.Green, LightState.Red); return; }
        t -= greenA;

        if (t < yellowTime) { Set(LightState.Yellow, LightState.Red); return; }
        t -= yellowTime;

        if (t < allRedTime) { Set(LightState.Red, LightState.Red); return; }
        t -= allRedTime;

        if (t < greenB) { Set(LightState.Red, LightState.Green); return; }
        t -= greenB;

        if (t < yellowTime) { Set(LightState.Red, LightState.Yellow); return; }

        Set(LightState.Red, LightState.Red);
    }

    void Set(LightState a, LightState b)
    {
        StateA = a;
        StateB = b;
    }
}