using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject homepagePanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject controlsPanel;

    [Tooltip("The level page (the panel with LevelSelectMenu on it).")]
    [SerializeField] private GameObject levelSelectPanel;

    [Header("Scene Settings")]
    [Tooltip("Only used if no Level Select Panel is assigned.")]
    [SerializeField] private string tutorialSceneName = "TutorialView";

    [Header("Fade Settings")]
    [SerializeField] private CanvasGroup blackScreen;
    [SerializeField] private float fadeDuration = 1.5f;

    private bool isTransitioning;

    public void ReturnScene()
    {
        SceneManager.LoadScene("MainMenuView");
    }

    private void Awake()
    {
        if (blackScreen == null)
        {
            Debug.LogError("Black Screen Canvas Group is not assigned.");
        }

        // Coming back from a finished day: open on the level page,
        // and fade in from black.
        if (LevelProgress.OpenLevelSelectOnMenuLoad && levelSelectPanel != null)
        {
            LevelProgress.OpenLevelSelectOnMenuLoad = false;
            OpenLevelSelect();

            if (blackScreen != null)
            {
                blackScreen.gameObject.SetActive(true);
                blackScreen.alpha = 1f;
                blackScreen.interactable = false;
                blackScreen.blocksRaycasts = true;
                StartCoroutine(FadeFromBlack());
            }

            return;
        }

        if (blackScreen != null)
        {
            blackScreen.gameObject.SetActive(true);
            blackScreen.alpha = 0f;
            blackScreen.interactable = false;
            blackScreen.blocksRaycasts = false;
        }
    }

    // Play button.
    public void PlayGame()
    {
        if (levelSelectPanel != null)
        {
            OpenLevelSelect();
            return;
        }

        LoadSceneWithFade(tutorialSceneName);
    }

    // Used by the level buttons.
    public void LoadSceneWithFade(string sceneName)
    {
        if (!isTransitioning)
        {
            StartCoroutine(FadeToScene(sceneName));
        }
    }

    private IEnumerator FadeToScene(string sceneName)
    {
        isTransitioning = true;

        if (blackScreen != null)
        {
            blackScreen.blocksRaycasts = true;

            float timer = 0f;
            float startAlpha = blackScreen.alpha;

            while (timer < fadeDuration)
            {
                timer += Time.unscaledDeltaTime;
                blackScreen.alpha = Mathf.Lerp(startAlpha, 1f, timer / fadeDuration);
                yield return null;
            }

            blackScreen.alpha = 1f;
        }

        yield return SceneManager.LoadSceneAsync(sceneName);
    }

    private IEnumerator FadeFromBlack()
    {
        float timer = 0f;

        while (timer < fadeDuration)
        {
            timer += Time.unscaledDeltaTime;
            blackScreen.alpha = Mathf.Lerp(1f, 0f, timer / fadeDuration);
            yield return null;
        }

        blackScreen.alpha = 0f;
        blackScreen.blocksRaycasts = false;
    }

    public void OpenLevelSelect()
    {
        homepagePanel.SetActive(false);
        settingsPanel.SetActive(false);
        controlsPanel.SetActive(false);
        if (levelSelectPanel != null)
            levelSelectPanel.SetActive(true);
    }

    public void OpenSettings()
    {
        homepagePanel.SetActive(false);
        settingsPanel.SetActive(true);
        controlsPanel.SetActive(false);
        if (levelSelectPanel != null)
            levelSelectPanel.SetActive(false);
    }

    public void OpenControls()
    {
        homepagePanel.SetActive(false);
        settingsPanel.SetActive(false);
        controlsPanel.SetActive(true);
        if (levelSelectPanel != null)
            levelSelectPanel.SetActive(false);
    }

    public void OpenHomepage()
    {
        settingsPanel.SetActive(false);
        homepagePanel.SetActive(true);
        controlsPanel.SetActive(false);
        if (levelSelectPanel != null)
            levelSelectPanel.SetActive(false);
    }

    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Game Quit");
    }
}