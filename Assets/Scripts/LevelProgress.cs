using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LevelProgress
{
    public const int TotalDays = 12;
    public const string MainMenuScene = "MainMenuView";

    private const string UnlockedKey = "UnlockedDay";
    private const string CompletedKeyPrefix = "DayCompleted_";

    // Set when the menu should open straight on the level page.
    public static bool OpenLevelSelectOnMenuLoad = false;

    // Highest day the player may play (Day 1 is always unlocked).
    public static int UnlockedDay
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, 1), 1, TotalDays); }
    }

    public static bool IsUnlocked(int day)
    {
        return day >= 1 && day <= UnlockedDay;
    }

    public static bool IsCompleted(int day)
    {
        return PlayerPrefs.GetInt(CompletedKeyPrefix + day, 0) == 1;
    }

    public static void CompleteDay(int day)
    {
        if (day < 1 || day > TotalDays)
            return;

        PlayerPrefs.SetInt(CompletedKeyPrefix + day, 1);

        int next = Mathf.Min(day + 1, TotalDays);
        if (next > UnlockedDay)
            PlayerPrefs.SetInt(UnlockedKey, next);

        PlayerPrefs.Save();
        Debug.Log("LevelProgress: Day " + day + " completed. Unlocked up to Day " + UnlockedDay + ".");
    }

    // Locks everything again except Day 1 (hook to a "Reset Progress" button if you want one).
    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(UnlockedKey);
        for (int d = 1; d <= TotalDays; d++)
            PlayerPrefs.DeleteKey(CompletedKeyPrefix + d);
        PlayerPrefs.Save();
    }

    // "Day3", "D3Pt2Incident", "Day2Pt2Accident" -> 3, 3, 2. Anything else -> 0.
    public static int DayOfScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
            return 0;

        Match m = Regex.Match(sceneName, @"^D(?:ay)?(\d+)");
        return m.Success ? int.Parse(m.Groups[1].Value) : 0;
    }

    // Scene-changing scripts pass the scene they are about to load through this.
    // Returns the scene that should actually be loaded.
    public static string Redirect(string targetScene)
    {
        int currentDay = DayOfScene(SceneManager.GetActiveScene().name);
        if (currentDay == 0)
            return targetScene; // menu, tutorial, ending: no change

        int targetDay = DayOfScene(targetScene);

        // Moving on to a later day -> this day is finished, go back to the level page.
        if (targetDay > currentDay)
        {
            CompleteDay(currentDay);
            OpenLevelSelectOnMenuLoad = true;
            return MainMenuScene;
        }

        // Last day going to the ending screen still counts as finishing it.
        if (targetScene == "EndingScreen")
            CompleteDay(currentDay);

        return targetScene;
    }
}