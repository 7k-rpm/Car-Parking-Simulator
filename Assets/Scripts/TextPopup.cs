using UnityEngine;

// Put this on a text (or panel) in the Canvas. It is invisible at the start.
// Call Show() and it appears for a few seconds, then fades out.
// Hook it to SpotChain > On All Spots Done > TextPopup > Show.
// It never switches the object off, so it always works.
[RequireComponent(typeof(CanvasGroup))]
public class TextPopup : MonoBehaviour
{
    [SerializeField] float seconds = 4f;
    [SerializeField] float fadeSeconds = 0.5f;
    [Tooltip("Tick for the objective text: it shows when the level starts.")]
    [SerializeField] bool showOnStart = false;
    [SerializeField] float startDelay = 0.5f;

    CanvasGroup group;
    float timer;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    void Start()
    {
        if (showOnStart) Invoke(nameof(Show), startDelay);
    }

    public void Show()
    {
        timer = seconds + fadeSeconds;
        group.alpha = 1f;
    }

    void Update()
    {
        if (timer <= 0f) return;

        timer -= Time.unscaledDeltaTime;
        group.alpha = Mathf.Clamp01(timer / Mathf.Max(0.01f, fadeSeconds));
    }
}