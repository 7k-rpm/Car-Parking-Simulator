
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public GameObject gameOverPanel;
    public GameObject parkingCompletePanel;
    public ResultPanel resultPanel;
    public ScoreManager scoreManager;
    public GameObject pauseButton;
    public GameObject pausePanel;
    public GameObject minimapCircle;
    public TMP_Text gameOverTitle;

    public bool IsPaused { get; private set; }

    private bool gameEnded = false;

    void Start()
    {
        Time.timeScale = 1f;

        // Find the persistent minimap automatically.
        if (MinimapTargetBinder.Instance != null)
        {
            minimapCircle = MinimapTargetBinder.Instance.MinimapCircle;
        }

        gameOverPanel.SetActive(false);
        parkingCompletePanel.SetActive(false);
        pausePanel.SetActive(false);

        if (minimapCircle == null)
        {
            Debug.LogWarning("Persistent MinimapCircle not found!");
        }
    }

    private void SetMinimapVisible(bool visible)
    {
        if (MinimapTargetBinder.Instance != null)
        {
            MinimapTargetBinder.Instance.SetMinimapVisible(visible);
        }
    }

    public void PauseGame()
    {
        if (gameEnded || IsPaused) return;

        IsPaused = true;
        Time.timeScale = 0f;

        pauseButton.SetActive(false);
        pausePanel.SetActive(true);
        SetMinimapVisible(false);
    }

    public void ResumeGame()
    {
        if (gameEnded || !IsPaused) return;

        IsPaused = false;
        Time.timeScale = 1f;

        pauseButton.SetActive(true);
        pausePanel.SetActive(false);
        SetMinimapVisible(true);
    }

    public void GameOver(string reason = "TIME'S UP")
    {
        if (gameEnded) return;

        gameEnded = true;
        Time.timeScale = 0f;

        if (gameOverTitle != null)
            gameOverTitle.text = reason;

        gameOverPanel.SetActive(true);
        pauseButton.SetActive(false);
        SetMinimapVisible(false);
    }

    public void LevelComplete(int points, int stars)
    {
        if (gameEnded) return;

        gameEnded = true;
        Time.timeScale = 0f;

        pauseButton.SetActive(false);
        SetMinimapVisible(false);

        resultPanel.Show(points, stars, scoreManager.score);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    public void NextLevel()
    {
        Time.timeScale = 1f;

        int next = SceneManager.GetActiveScene().buildIndex + 1;

        SceneManager.LoadScene(
            next < SceneManager.sceneCountInBuildSettings ? next : 0
        );
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
