using System.Collections;
using UnityEngine;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    public static int carriedScore = 0;  

    public int parkingPoints = 1000;
    public int timeBonusPerSecond = 5;
    public int collisionPenalty = 50;
    public int score = 0;
    public TMP_Text scoreText;

    private Color normalColor;

    void Start()
    {
        score = carriedScore;
        if (scoreText != null) normalColor = scoreText.color;
        UpdateScoreUI();
    }

    public void AddPoints(int points)
    {
        score += points;
        UpdateScoreUI();
    }

    public void AddCollision()
    {
        score = Mathf.Max(score - collisionPenalty, 0);
        UpdateScoreUI();
        StopAllCoroutines();
        StartCoroutine(FlashRed());
    }

    
    public int AddParkingScore(float accuracy, float timeLeft)
    {
        int points = Mathf.RoundToInt(parkingPoints * accuracy)
                   + Mathf.RoundToInt(timeLeft * timeBonusPerSecond);
        AddPoints(points);
        return points;
    }

    public int GetStars(float accuracy) => accuracy >= 0.85f ? 3 : accuracy >= 0.6f ? 2 : 1;

    IEnumerator FlashRed()
    {
        if (scoreText == null) yield break;
        scoreText.color = Color.red;
        yield return new WaitForSeconds(0.3f);
        scoreText.color = normalColor;
    }

    void UpdateScoreUI()
    {
        if (scoreText != null) scoreText.text = "Score: " + score;
    }
}