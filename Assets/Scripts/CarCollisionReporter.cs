using System.Collections;
using UnityEngine;

public class CarCollisionReporter : MonoBehaviour
{
    public float minImpactSpeed = 1.5f;   // ignore very gentle touches
    public AudioClip hitClip;             // optional crash sound

    private GameManager gameManager;
    private bool crashed;

    void Start() => gameManager = FindFirstObjectByType<GameManager>();

    void OnCollisionEnter(Collision c)
    {
        if (crashed) return;
        bool isObstacle = c.collider.CompareTag("Obstacle") || c.gameObject.CompareTag("Obstacle");
        if (!isObstacle) return;
        if (c.relativeVelocity.magnitude < minImpactSpeed) return;

        crashed = true;
        StartCoroutine(CrashRoutine());
    }

    IEnumerator CrashRoutine()
    {
        if (hitClip != null) AudioSource.PlayClipAtPoint(hitClip, transform.position);
        Time.timeScale = 0.2f;                           // slow motion for the crash
        yield return new WaitForSecondsRealtime(0.8f);   // unaffected by the slow-down
        gameManager.GameOver("YOU CRASHED!");
    }
}