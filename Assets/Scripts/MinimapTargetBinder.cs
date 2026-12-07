
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class MinimapTargetBinder : MonoBehaviour
{
    public static MinimapTargetBinder Instance { get; private set; }

    private MinimapFollow minimapFollow;
    private GameObject minimapCircle;

    public GameObject MinimapCircle => minimapCircle;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        minimapFollow = GetComponentInChildren<MinimapFollow>(true);

        // Find MinimapCircle anywhere under PersistentMinimapRoot
        Transform[] children = GetComponentsInChildren<Transform>(true);

        foreach (Transform child in children)
        {
            if (child.name == "MinimapCircle")
            {
                minimapCircle = child.gameObject;
                break;
            }
        }

        if (minimapCircle == null)
        {
            Debug.LogError("MinimapCircle not found under PersistentMinimapRoot!");
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(AssignPlayer());
    }

    private IEnumerator AssignPlayer()
    {
        yield return null;

        if (minimapCircle != null)
        {
            minimapCircle.SetActive(true);
        }

        GameObject player = GameObject.FindGameObjectWithTag("carBody");

        if (player != null && minimapFollow != null)
        {
            minimapFollow.SetTarget(player.transform);

            Debug.Log("Minimap connected to: " + player.name);
        }
        else
        {
            Debug.LogWarning("Minimap player target not found!");
        }
    }

    public void SetMinimapVisible(bool visible)
    {
        if (minimapCircle != null)
        {
            minimapCircle.SetActive(visible);
        }
    }
}
