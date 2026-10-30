using UnityEngine;

/// <summary>
/// √лобальный масштаб времени. —он, пауза и другие системы мен€ют его.
/// </summary>
public static class GameTime
{
    public static float TimeScale { get; private set; } = 1f;

    public static void SetTimeScale(float scale)
    {
        TimeScale = Mathf.Clamp(scale, 0.01f, 100f);
        Time.timeScale = TimeScale;
        Time.fixedDeltaTime = 0.02f * TimeScale;
    }

    public static void Reset() => SetTimeScale(1f);
}