using UnityEngine;
using TMPro;

public class GameTimer : MonoBehaviour
{
    public float timeRemaining = 120f;
    public TMP_Text timerText;
    public GameManager gameManager;

    private bool timerRunning = true;

    void Start()
    {
        UpdateTimerUI();
    }

    void Update()
    {
        if (!timerRunning)
            return;

        timeRemaining -= Time.deltaTime;

        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            timerRunning = false;
            UpdateTimerUI();

            Debug.Log("Time is up! Calling GameOver.");
            gameManager.GameOver();
            return;
        }

        UpdateTimerUI();
    }

    public void StopTimer()
    {
        timerRunning = false;
    }

    void UpdateTimerUI()
    {
        if (timerText == null)
            return;

        int minutes = Mathf.FloorToInt(timeRemaining / 60f);
        int seconds = Mathf.FloorToInt(timeRemaining % 60f);

        timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
    }
}