using UnityEngine;

/// <summary>
/// Ресурсы подлодки: дизель, батарея, кислород.
/// На поверхности работает дизель и заряжает батарею.
/// Под водой расходуется батарея.
/// Кислород расходуется всегда.
/// Эффективность зависит от направления течения.
/// </summary>
[RequireComponent(typeof(SubmarineController))]
public class SubmarineResources : MonoBehaviour
{
    [Header("Дизель")]
    [Range(0f, 100f)]
    [SerializeField] private float diesel = 100f;
    [Tooltip("Расход дизеля за игровой час при полном ходу на поверхности.")]
    [SerializeField] private float dieselDrainPerHourAtFullSpeed = 20f;
    [Tooltip("Скорость зарядки батареи от дизеля на поверхности (%/час).")]
    [SerializeField] private float batteryChargePerHour = 30f;

    [Header("Батарея")]
    [Range(0f, 100f)]
    [SerializeField] private float battery = 100f;
    [Tooltip("Расход батареи за игровой час при полном ходу под водой.")]
    [SerializeField] private float batteryDrainPerHourAtFullSpeed = 25f;

    [Header("Кислород")]
    [Range(0f, 100f)]
    [SerializeField] private float oxygen = 100f;
    [Tooltip("Расход кислорода за игровой час (не зависит от скорости).")]
    [SerializeField] private float oxygenDrainPerHour = 8f;

    [Header("Отладка")]
    [SerializeField] private float debugLogInterval = 10f;

    private SubmarineController _sub;
    private float _debugTimer;

    public float Diesel => diesel;
    public float Battery => battery;
    public float Oxygen => oxygen;

    private void Awake()
    {
        _sub = GetComponent<SubmarineController>();
    }

    private void Update()
    {
        if (_sub == null) return;

        float realSecPerHour = PlayerStats.Instance != null
            ? PlayerStats.Instance.RealSecondsPerGameHour
            : 900f;
        float gameHours = Time.deltaTime / realSecPerHour;

        float speedFactor = Mathf.Clamp01(_sub.SpeedKnots / _sub.MaxSpeedKnots);
        float efficiency = GetCurrentEfficiency();

        if (_sub.IsSurfaced)
        {
            // На поверхности дизель тянет ход и заряжает батарею
            diesel = Mathf.Max(0f, diesel -
                dieselDrainPerHourAtFullSpeed * speedFactor * gameHours / efficiency);
            battery = Mathf.Min(100f, battery + batteryChargePerHour * gameHours);

            if (diesel <= 0f)
                _sub.SetTargetSpeed(0f);
        }
        else
        {
            // Под водой — только батарея
            battery = Mathf.Max(0f, battery -
                batteryDrainPerHourAtFullSpeed * speedFactor * gameHours / efficiency);

            if (battery <= 0f)
                _sub.SetTargetSpeed(0f);
        }

        oxygen = Mathf.Max(0f, oxygen - oxygenDrainPerHour * gameHours);

        if (debugLogInterval > 0f)
        {
            _debugTimer += Time.deltaTime;
            if (_debugTimer >= debugLogInterval)
            {
                _debugTimer = 0f;
                Debug.Log($"[Resources] Дизель: {diesel:F0}%, Батарея: {battery:F0}%, Кислород: {oxygen:F0}%");
            }
        }
    }

    private float GetCurrentEfficiency()
    {
        if (UnderwaterCurrentField.Instance == null || _sub == null) return 1f;

        Vector3 current = UnderwaterCurrentField.Instance.GetCurrentAt(
            _sub.transform.position, _sub.DepthMeters);
        if (current.sqrMagnitude < 0.0001f) return 1f;

        float dot = Vector3.Dot(_sub.transform.forward, current.normalized);
        return Mathf.Lerp(0.6f, 1.4f, (dot + 1f) * 0.5f);
    }

    public void RefuelDiesel(float amount) => diesel = Mathf.Min(100f, diesel + amount);
    public void RechargeBattery(float amount) => battery = Mathf.Min(100f, battery + amount);
    public void RefillOxygen(float amount) => oxygen = Mathf.Min(100f, oxygen + amount);
}