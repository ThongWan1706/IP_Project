using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Put ONE of these in each day scene (Day1, Day2, Day3...).
// When any car hits the player, the screen fades to black, the safety
// message is shown, and the day's starting scene is loaded again.
public class PlayerHitByCarManager : MonoBehaviour
{
    public static PlayerHitByCarManager Instance { get; private set; }

    public Transform player;
    [SerializeField] private Behaviour[] playerControlScripts;
    [SerializeField] private bool autoAddDetectorToAllCars = true;
    [SerializeField] private float ignoreHitsAtStartSeconds = 7f;
    [SerializeField] private AudioClip hitSound;

    [Range(0f, 1f)]
    [SerializeField] private float hitSoundVolume = 1f;
    [SerializeField] private AudioSource hitAudioSource;
    [SerializeField] private CanvasGroup blackScreen;
    [SerializeField] private CanvasGroup messageGroup;
    [SerializeField] private TextMeshProUGUI messageText;

    [TextArea(2, 5)]
    [SerializeField] private string message =
        "Even officers must follow the rules of the road.\n" +
        "Look both ways and cross safely.\n" +
        "Restarting the day...";
    [SerializeField] private float blackoutDelay = 0.5f;
    [SerializeField] private float blackFadeDuration = 1f;
    [SerializeField] private float messageFadeDuration = 1f;
    [SerializeField] private float messageHoldDuration = 3f;
    [SerializeField] private string restartSceneName = "";
    [SerializeField] private bool restoreProgressOnRestart = true;

    private bool sequenceStarted = false;
    private float sceneStartTime;

    private int savedHazardsAvoided;
    private int savedCommunityTrust;
    private bool progressSaved = false;

    private void Awake()
    {
        Instance = this;

        // Make sure the hit sound can never play on scene start.
        if (hitAudioSource != null)
        {
            hitAudioSource.playOnAwake = false;
            hitAudioSource.Stop();
        }
        sceneStartTime = Time.time;

        HideCanvasGroup(blackScreen);
        HideCanvasGroup(messageGroup);

        if (blackScreen != null)
        {
            // Keep the blackout above the HUD and other UI.
            Canvas canvas = blackScreen.GetComponentInParent<Canvas>(true);
            if (canvas != null)
            {
                canvas.overrideSorting = true;
                canvas.sortingOrder = 200;
            }
        }
    }

    private void Start()
    {
        if (player == null)
        {
            CharacterController cc = FindFirstObjectByType<CharacterController>();
            if (cc != null)
                player = cc.transform;
            else
                Debug.LogError("PlayerHitByCarManager: Could not find the player. Assign it in the Inspector.");
        }

        // Remember progress at the start of the day so it can be restored.
        if (GameProgressManager.Instance != null)
        {
            savedHazardsAvoided = GameProgressManager.Instance.hazardsAvoided;
            savedCommunityTrust = GameProgressManager.Instance.communityTrust;
            progressSaved = true;
        }

        if (autoAddDetectorToAllCars)
        {
            CarNavMeshTraffic[] cars =
                FindObjectsByType<CarNavMeshTraffic>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (CarNavMeshTraffic car in cars)
            {
                if (car.GetComponent<CarPlayerDetector>() == null)
                    car.gameObject.AddComponent<CarPlayerDetector>();
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public bool CanBeHit()
    {
        return !sequenceStarted &&
               player != null &&
               Time.time - sceneStartTime >= ignoreHitsAtStartSeconds;
    }

    // Called by CarPlayerDetector.
    public void PlayerHitByCar(GameObject car)
    {
        if (!CanBeHit())
            return;

        sequenceStarted = true;
        Debug.Log("Player was hit by " + car.name + ". Restarting the day.");

        PlayHitSound(car);
        SetPlayerControls(false);
        StartCoroutine(HitSequence());
    }

    private void PlayHitSound(GameObject car)
    {
        if (hitSound == null)
            return;

        if (hitAudioSource != null)
        {
            hitAudioSource.playOnAwake = false;
            hitAudioSource.PlayOneShot(hitSound, hitSoundVolume);
        }
        else
        {
            // Play from where the car is. Place it between car and player so it's always loud enough.
            Vector3 position = player != null
                ? Vector3.Lerp(car.transform.position, player.position, 0.5f)
                : car.transform.position;

            AudioSource.PlayClipAtPoint(hitSound, position, hitSoundVolume);
        }
    }

    private IEnumerator HitSequence()
    {
        yield return new WaitForSecondsRealtime(blackoutDelay);

        if (blackScreen != null)
        {
            blackScreen.blocksRaycasts = true;
            yield return Fade(blackScreen, 0f, 1f, blackFadeDuration);
        }

        if (messageText != null)
            messageText.text = message;

        if (messageGroup != null)
        {
            yield return Fade(messageGroup, 0f, 1f, messageFadeDuration);
            yield return new WaitForSecondsRealtime(messageHoldDuration);
            yield return Fade(messageGroup, 1f, 0f, messageFadeDuration);
        }
        else
        {
            yield return new WaitForSecondsRealtime(messageHoldDuration);
        }

        if (restoreProgressOnRestart && progressSaved && GameProgressManager.Instance != null)
        {
            GameProgressManager.Instance.hazardsAvoided = savedHazardsAvoided;
            GameProgressManager.Instance.communityTrust = savedCommunityTrust;
        }

        Time.timeScale = 1f;

        string sceneToLoad = string.IsNullOrEmpty(restartSceneName)
            ? SceneManager.GetActiveScene().name
            : restartSceneName;

        // Screen stays black while the day reloads; the Day intro fades it back in.
        yield return SceneManager.LoadSceneAsync(sceneToLoad);
    }

    private void SetPlayerControls(bool enabledState)
    {
        if (playerControlScripts != null && playerControlScripts.Length > 0)
        {
            foreach (Behaviour b in playerControlScripts)
                if (b != null) b.enabled = enabledState;
            return;
        }

        if (player == null)
            return;

        // Automatic fallback for the Starter Assets first-person player.
        foreach (Behaviour b in player.GetComponentsInChildren<Behaviour>())
        {
            string typeName = b.GetType().Name;
            if (typeName == "FirstPersonController" ||
                typeName == "PlayerInput" ||
                typeName == "StarterAssetsInputs")
            {
                b.enabled = enabledState;
            }
        }
    }

    private static void HideCanvasGroup(CanvasGroup group)
    {
        if (group == null)
            return;

        group.gameObject.SetActive(true);
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    private static IEnumerator Fade(CanvasGroup group, float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            group.alpha = to;
            yield break;
        }

        float timer = 0f;
        group.alpha = from;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, timer / duration);
            yield return null;
        }

        group.alpha = to;
    }
}