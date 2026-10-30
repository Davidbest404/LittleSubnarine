using UnityEngine;

/// <summary>
/// Голод и усталость игрока.
/// Игровой час = 15 минут реального времени (900 секунд).
/// </summary>
public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    [Header("Масштаб времени")]
    [Tooltip("Сколько реальных секунд длится один игровой час.")]
    [SerializeField] private float realSecondsPerGameHour = 900f;

    [Header("Голод")]
    [SerializeField] private float hunger = 100f;
    [SerializeField] private float hungerDrainPerHour = 6f;

    [Header("Усталость")]
    [SerializeField] private float fatigue = 0f;
    [SerializeField] private float fatigueGainPerHour = 4f;
    [SerializeField] private float fatigueMax = 100f;

    [Header("Отладка")]
    [SerializeField] private float debugPrintInterval = 10f;

    private float _debugTimer;

    public float Hunger => hunger;
    public float Fatigue01 => Mathf.Clamp01(fatigue / fatigueMax);
    public float MovementMultiplier => Mathf.Lerp(0.35f, 1f, hunger / 100f);
    public float LookSensitivityMultiplier => Mathf.Lerp(0.5f, 1f, hunger / 100f);

    /// <summary>Сколько реальных секунд длится один игровой час (для других систем).</summary>
    public float RealSecondsPerGameHour => realSecondsPerGameHour;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Update()
    {
        // Один игровой час = realSecondsPerGameHour реальных секунд
        float gameHours = Time.deltaTime / realSecondsPerGameHour;

        hunger = Mathf.Max(0f, hunger - hungerDrainPerHour * gameHours);
        fatigue = Mathf.Min(fatigueMax, fatigue + fatigueGainPerHour * gameHours);

        if (debugPrintInterval > 0f)
        {
            _debugTimer += Time.deltaTime;
            if (_debugTimer >= debugPrintInterval)
            {
                _debugTimer = 0f;
                Debug.Log($"[PlayerStats] Голод: {hunger:F1}, Усталость: {fatigue:F1}");
            }
        }
    }

    public void Eat(float restoreAmount)
    {
        hunger = Mathf.Min(100f, hunger + restoreAmount);
    }

    public void Sleep(float gameHoursSlept)
    {
        fatigue = Mathf.Max(0f, fatigue - 25f * gameHoursSlept);
        hunger = Mathf.Max(0f, hunger - 4f * gameHoursSlept);
    }

    public void DebugSetHunger(float value) => hunger = Mathf.Clamp(value, 0f, 100f);
    public void DebugSetFatigue(float value) => fatigue = Mathf.Clamp(value, 0f, fatigueMax);
}