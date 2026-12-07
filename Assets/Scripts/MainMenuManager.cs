
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    public GameObject levelSelectPanel;
    public GameObject levelSelectTitle;
    public GameObject backButton;
    public GameObject playButton;
    public GameObject settingsButton;
    public GameObject quitButton;
    public GameObject levelSelectButton;
    public void PlayGame()
    {
        SceneManager.LoadScene("Level 1");
    }
    public void ShowLevelSelect()
    {
        levelSelectPanel.SetActive(true);

        levelSelectTitle.SetActive(true);
        backButton.SetActive(true);
        playButton.SetActive(false);
        settingsButton.SetActive(false);
        quitButton.SetActive(false);
        levelSelectButton.SetActive(false);

    }
    public void BackToMainMenu()
    {
        levelSelectPanel.SetActive(false);
        levelSelectTitle.SetActive(false);
        backButton.SetActive(false);
        playButton.SetActive(true);
        settingsButton.SetActive(true);
           quitButton.SetActive(true);
        levelSelectButton.SetActive(true);
    }
    public void LoadLevel(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
