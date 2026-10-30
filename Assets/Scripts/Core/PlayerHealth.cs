using UnityEngine;

/// <summary>
/// Здоровье подлодки (корпус + системы). Не игрока — подлодки.
/// Тряска при получении урона — через SubmarineShake.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Instance { get; private set; }

    public struct DamageReport
    {
        public float HullDamage;
        public float SystemDamage;
        public float ShakeIntensity;
        public string Source;
    }

    [Header("Здоровье")]
    [SerializeField] private float maxHull = 100f;
    [SerializeField] private float hull = 100f;
    [SerializeField] private float maxSystems = 100f;
    [SerializeField] private float systems = 100f;

    [Header("Пороги")]
    [Tooltip("Ниже какого % систем скорость режется вдвое.")]
    [SerializeField] private float systemsCompromiseThreshold = 30f;

    public float Hull => hull;
    public float Systems => systems;
    public bool IsDestroyed { get; private set; }

    private bool _compromised;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        hull = maxHull;
        systems = maxSystems;
    }

    public void TakeDamage(DamageReport report)
    {
        if (IsDestroyed) return;

        hull = Mathf.Max(0f, hull - report.HullDamage);
        systems = Mathf.Max(0f, systems - report.SystemDamage);

        Debug.Log($"[Health] Урон ({report.Source}): корпус {hull:F0}/{maxHull}, системы {systems:F0}/{maxSystems}");

        SubmarineShake.Instance?.Shake(report.ShakeIntensity);

        // Один раз, при переходе через порог, режем скорость
        if (!_compromised && systems <= systemsCompromiseThreshold)
        {
            _compromised = true;
            var sub = SubmarineController.Instance;
            if (sub != null) sub.SetTargetSpeed(sub.SpeedKnots * 0.5f);
            Debug.Log("[Health] Системы повреждены — ход ограничен.");
        }

        if (hull <= 0f) DestroySubmarine();
    }

    public void RepairHull(float amount)
    {
        hull = Mathf.Min(maxHull, hull + amount);
        if (hull > 0f) IsDestroyed = false;
    }

    public void RepairSystems(float amount)
    {
        systems = Mathf.Min(maxSystems, systems + amount);
        if (systems > systemsCompromiseThreshold) _compromised = false;
    }

    private void DestroySubmarine()
    {
        IsDestroyed = true;
        Debug.Log("[Health] ПОДЛОДКА УНИЧТОЖЕНА.");
        // На этапе 5 сделаем Game Over-экран и рестарт.
    }
}