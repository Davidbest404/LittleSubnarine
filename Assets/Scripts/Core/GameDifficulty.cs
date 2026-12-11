using UnityEngine;

public enum DifficultyMode { Casual, Expert }

public static class GameDifficulty
{
    public static DifficultyMode Mode { get; private set; } = DifficultyMode.Casual;

    public static void SetMode(DifficultyMode mode)
    {
        Mode = mode;
        Debug.Log($"[Difficulty] Режим: {mode}");
    }

    // Временные хоткеи для теста. В финале — через меню.
    [RuntimeInitializeOnLoadMethod]
    private static void Init()
    {
        Application.quitting += () => { };
    }
}