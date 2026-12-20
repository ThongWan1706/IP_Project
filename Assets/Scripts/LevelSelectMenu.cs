using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelSelectMenu : MonoBehaviour
{
    [System.Serializable]
    public class DayButton
    {
        [Tooltip("The button for this day.")]
        public Button button;

        [Tooltip("Scene this button starts. Day 1 starts at TutorialView so the tutorial still plays first.")]
        public string sceneToLoad;

        [Tooltip("Tick for days that aren't made yet. The button stays locked and shows the Coming Soon text.")]
        public bool comingSoon;

        [Tooltip("Optional. Lock icon shown while this day is locked (not shown for Coming Soon days).")]
        public GameObject lockIcon;

        [Tooltip("Optional. Object shown for Coming Soon days (e.g. a 'Coming Soon' ribbon).")]
        public GameObject comingSoonIcon;

        [Tooltip("Optional. Tick / stars shown once this day has been completed.")]
        public GameObject completedIcon;

        [Tooltip("Optional. Text on the button.")]
        public TextMeshProUGUI label;
    }

    [SerializeField] private MainMenuController menu;

    [SerializeField] private DayButton[] days = new DayButton[]
    {
        new DayButton { sceneToLoad = "TutorialView" },
        new DayButton { sceneToLoad = "Day2" },
        new DayButton { sceneToLoad = "Day3" },
        new DayButton { sceneToLoad = "Day4",  comingSoon = true },
        new DayButton { sceneToLoad = "Day5",  comingSoon = true },
        new DayButton { sceneToLoad = "Day6",  comingSoon = true },
        new DayButton { sceneToLoad = "Day7",  comingSoon = true },
        new DayButton { sceneToLoad = "Day8",  comingSoon = true },
        new DayButton { sceneToLoad = "Day9",  comingSoon = true },
        new DayButton { sceneToLoad = "Day10", comingSoon = true },
        new DayButton { sceneToLoad = "Day11", comingSoon = true },
        new DayButton { sceneToLoad = "Day12", comingSoon = true },
    };

    [Header("Button Text")]
    [Tooltip("Text on playable days. {0} becomes the day number.")]
    [SerializeField] private string dayTextFormat = "Day {0}";

    [Tooltip("Text on Coming Soon days. {0} becomes the day number.")]
    [SerializeField] private string comingSoonTextFormat = "Day {0}\n<size=60%>Coming Soon</size>";

    [Header("Look")]
    [SerializeField] private Color lockedTextColor = new Color(0.2f, 0.2f, 0.2f, 0.45f);
    [SerializeField] private Color unlockedTextColor = Color.black;

    [Header("Testing")]
    [Tooltip("Tick to unlock Days 1-3 while testing in the Editor. Coming Soon days stay locked. Untick before building.")]
    [SerializeField] private bool unlockAllForTesting = false;

    private void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        for (int i = 0; i < days.Length; i++)
        {
            int dayNumber = i + 1;
            DayButton d = days[i];
            if (d == null || d.button == null)
                continue;

            // No Label assigned? Use the text inside the button.
            if (d.label == null)
                d.label = d.button.GetComponentInChildren<TextMeshProUGUI>(true);

            bool sceneExists = !string.IsNullOrEmpty(d.sceneToLoad) &&
                               Application.CanStreamedLevelBeLoaded(d.sceneToLoad);

            bool unlocked = !d.comingSoon &&
                            sceneExists &&
                            (unlockAllForTesting || LevelProgress.IsUnlocked(dayNumber));

            d.button.interactable = unlocked;

            if (d.lockIcon != null)
                d.lockIcon.SetActive(!unlocked && !d.comingSoon);

            if (d.comingSoonIcon != null)
                d.comingSoonIcon.SetActive(d.comingSoon);

            if (d.completedIcon != null)
                d.completedIcon.SetActive(!d.comingSoon && LevelProgress.IsCompleted(dayNumber));

            if (d.label != null)
            {
                d.label.text = string.Format(
                    d.comingSoon ? comingSoonTextFormat : dayTextFormat,
                    dayNumber);
                d.label.color = unlocked ? unlockedTextColor : lockedTextColor;
            }

            // Hook up the click (cleared first so it is never added twice).
            d.button.onClick.RemoveAllListeners();
            string scene = d.sceneToLoad;
            d.button.onClick.AddListener(() => PlayDay(scene));
        }
    }

    private void PlayDay(string sceneName)
    {
        if (menu != null)
            menu.LoadSceneWithFade(sceneName);
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }

    // Optional: hook to a "Reset Progress" button.
    public void ResetProgress()
    {
        LevelProgress.ResetAll();
        if (GameProgressManager.Instance != null)
            GameProgressManager.Instance.ResetProgress();
        Refresh();
    }
}