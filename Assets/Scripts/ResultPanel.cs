using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ResultPanel : MonoBehaviour
{
    public TMP_Text levelScoreText;
    public TMP_Text totalText;
    public Image[] stars;                       // drag the 3 star images in order

    public Color starOn = new Color(1f, 0.82f, 0.2f);
    public Color starOff = new Color(1f, 1f, 1f, 0.15f);
    public float countDuration = 1f;
    public float starDelay = 0.35f;

    public void Show(int points, int starCount, int total)
    {
        gameObject.SetActive(true);
        totalText.text = "Total: " + total;
        StopAllCoroutines();
        StartCoroutine(Animate(points, starCount));
    }

    IEnumerator Animate(int points, int starCount)
    {
        foreach (var s in stars)
        {
            s.color = starOff;
            s.transform.localScale = Vector3.one;
        }

        levelScoreText.text = "0";
        float t = 0f;
        while (t < countDuration)
        {
            t += Time.unscaledDeltaTime;               // the game is frozen, so use unscaled time
            levelScoreText.text = Mathf.RoundToInt(Mathf.Lerp(0, points, t / countDuration)).ToString();
            yield return null;
        }
        levelScoreText.text = points.ToString();

        for (int i = 0; i < starCount && i < stars.Length; i++)
        {
            yield return new WaitForSecondsRealtime(starDelay);
            stars[i].color = starOn;
            yield return Pop(stars[i].transform);
        }
    }

    IEnumerator Pop(Transform tr)
    {
        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.unscaledDeltaTime;
            tr.localScale = Vector3.one * (1f + 0.4f * Mathf.Sin(t / 0.25f * Mathf.PI));
            yield return null;
        }
        tr.localScale = Vector3.one;
    }
}