using TMPro;
using UnityEngine;

// Shows "Spots: 0/3" and updates it. Put it on the counter text object (TextMeshPro).
// Hook it to SpotChain > On Spot Done > SpotCounterText > SetCount (the Dynamic int one).
public class SpotCounterText : MonoBehaviour
{
    [SerializeField] TMP_Text label;
    [SerializeField] int total = 3;
    [SerializeField] string prefix = "Spots: ";

    void Awake()
    {
        if (label == null) label = GetComponent<TMP_Text>();
        SetCount(0);
    }

    public void SetCount(int done)
    {
        if (label != null) label.text = prefix + done + "/" + total;
    }
}