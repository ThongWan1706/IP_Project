using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public class PauseMenuManager : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject pauseButton;

    [SerializeField] private bool pauseWithEscape = true;
    [SerializeField] private bool pauseWithP = true;

    [SerializeField] private Behaviour[] playerControlScripts;

    [SerializeField] private bool pauseAllAudio = true;

    [SerializeField] private string mainMenuSceneName = "MainMenuView";

    [SerializeField] private bool returnToLevelPage = true;

    [SerializeField] private CanvasGroup blackScreen;
    [SerializeField] private float fadeDuration = 0.75f;

    private float previousTimeScale = 1f;
    private CursorLockMode previousLockState;
    private bool previousCursorVisible;
    private readonly List<Behaviour> scriptsWeDisabled = new List<Behaviour>();
    private bool leavingScene = false;

    private void Awake()
    {
        IsPaused = false;

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (pauseButton != null)
            pauseButton.SetActive(true);

        // Buttons need an active EventSystem to be clickable.
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem (Pause Menu)");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }
    }

    private void Update()
    {
        if (leavingScene)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        bool pressed =
            (pauseWithEscape && keyboard.escapeKey.wasPressedThisFrame) ||
            (pauseWithP && keyboard.pKey.wasPressedThisFrame);

        if (pressed)
            TogglePause();
    }

    public void TogglePause()
    {
        if (IsPaused)
            ResumeGame();
        else
            PauseGame();
    }

    // Pause icon button -> OnClick -> PauseGame
    public void PauseGame()
    {
        if (IsPaused || leavingScene)
            return;

        // Don't pause during the "hit by car" blackout.
        if (PlayerHitByCarManager.Instance != null && PlayerHitByCarManager.Instance.SequenceRunning)
            return;

        IsPaused = true;

        previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        previousLockState = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        Time.timeScale = 0f;
        if (pauseAllAudio)
            AudioListener.pause = true;

        DisablePlayerControls();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (pausePanel != null)
            pausePanel.SetActive(true);
        if (pauseButton != null)
            pauseButton.SetActive(false);
    }

    // Resume button -> OnClick -> ResumeGame
    public void ResumeGame()
    {
        if (!IsPaused)
            return;

        IsPaused = false;

        Time.timeScale = previousTimeScale;
        AudioListener.pause = false;

        RestorePlayerControls();

        // Put the cursor back how it was (locked during gameplay, free during NPC dialogue).
        Cursor.lockState = previousLockState;
        Cursor.visible = previousCursorVisible;

        if (pausePanel != null)
            pausePanel.SetActive(false);
        if (pauseButton != null)
            pauseButton.SetActive(true);

        // Stop the Resume button staying "selected" (otherwise Space/Enter could click it again).
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    // Main Menu button -> OnClick -> ReturnToMainMenu
    public void ReturnToMainMenu()
    {
        if (leavingScene)
            return;

        leavingScene = true;
        StartCoroutine(LoadMainMenu());
    }

    private IEnumerator LoadMainMenu()
    {
        if (blackScreen != null)
        {
            blackScreen.gameObject.SetActive(true);
            blackScreen.blocksRaycasts = true;

            float timer = 0f;
            float start = blackScreen.alpha;
            while (timer < fadeDuration)
            {
                timer += Time.unscaledDeltaTime;
                blackScreen.alpha = Mathf.Lerp(start, 1f, timer / fadeDuration);
                yield return null;
            }
            blackScreen.alpha = 1f;
        }

        // Always un-freeze before leaving, or the next scene starts frozen and silent.
        Time.timeScale = 1f;
        AudioListener.pause = false;
        IsPaused = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (returnToLevelPage)
            LevelProgress.OpenLevelSelectOnMenuLoad = true;

        yield return SceneManager.LoadSceneAsync(mainMenuSceneName);
    }

    // Quit button -> OnClick -> QuitGame
    public void QuitGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void DisablePlayerControls()
    {
        scriptsWeDisabled.Clear();

        IEnumerable<Behaviour> targets = playerControlScripts != null && playerControlScripts.Length > 0
            ? playerControlScripts
            : FindStarterAssetsControls();

        foreach (Behaviour b in targets)
        {
            // Only remember scripts that were ON, so resuming during NPC dialogue
            // doesn't switch movement back on early.
            if (b != null && b.enabled)
            {
                b.enabled = false;
                scriptsWeDisabled.Add(b);
            }
        }
    }

    private void RestorePlayerControls()
    {
        foreach (Behaviour b in scriptsWeDisabled)
            if (b != null) b.enabled = true;

        scriptsWeDisabled.Clear();
    }

    private static IEnumerable<Behaviour> FindStarterAssetsControls()
    {
        CharacterController cc = FindFirstObjectByType<CharacterController>();
        if (cc == null)
            yield break;

        foreach (Behaviour b in cc.GetComponentsInChildren<Behaviour>())
        {
            string typeName = b.GetType().Name;
            if (typeName == "FirstPersonController" ||
                typeName == "StarterAssetsInputs")
            {
                yield return b;
            }
        }
    }

    private void OnDestroy()
    {
        // Safety: never leave the game frozen when this scene unloads.
        if (IsPaused)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            IsPaused = false;
        }
    }
}