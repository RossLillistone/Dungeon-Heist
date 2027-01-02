using UnityEngine;
using UnityEngine.SceneManagement;

// Remembers which levels are open and your best times. PlayerPrefs is Unity's
// simple save file: it keeps small values between sessions.
public static class LevelProgress
{
    public const int LevelCount = 5;

    private const string UnlockedKey = "UnlockedLevel";

    public static int Unlocked => Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, 1), 1, LevelCount);

    // Level scenes are called Level_01, Level_02 and so on.
    public static string SceneName(int level) => $"Level_{level:00}";

    // 0 when the open scene isn't a level, like TestRoom.
    public static int CurrentLevel
    {
        get
        {
            string scene = SceneManager.GetActiveScene().name;
            return scene.StartsWith("Level_") && int.TryParse(scene.Substring(6), out int level) ? level : 0;
        }
    }

    // 0 when the level hasn't been finished yet.
    public static float BestTime(int level) => PlayerPrefs.GetFloat("BestTime" + level, 0f);

    // Unlocks the next level and returns true if this was the fastest run so far.
    public static bool Complete(int level, float time)
    {
        if (level + 1 > Unlocked) PlayerPrefs.SetInt(UnlockedKey, level + 1);

        float best = BestTime(level);
        bool isBest = best == 0f || time < best;
        if (isBest) PlayerPrefs.SetFloat("BestTime" + level, time);

        PlayerPrefs.Save();
        return isBest;
    }

    public static string FormatTime(float seconds) => $"{(int)seconds / 60}:{seconds % 60f:00.0}";
}
