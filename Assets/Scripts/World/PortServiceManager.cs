using UnityEngine;

public class PortServiceManager : MonoBehaviour
{
    public static PortServiceManager Instance { get; private set; }

    [Header("Длительность работ (игровых часов)")]
    [SerializeField] private float refuelDurationHours = 2f;
    [SerializeField] private float repairDurationHours = 4f;
    [SerializeField] private float resupplyDurationHours = 1f;

    [Header("Эффект")]
    [SerializeField] private float refuelPercent = 100f;
    [SerializeField] private float repairHullPercent = 100f;
    [SerializeField] private float repairSystemsPercent = 100f;

    [Header("Отладка")]
    [SerializeField] private float debugLogInterval = 30f;

    private float _serviceStartGameTime;
    private bool _active;
    private float _debugTimer;
    private bool _refueled;
    private bool _repaired;
    private bool _resupplied;

    private SubmarineResources _resources;

    public bool IsActive => _active;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        _resources = FindFirstObjectByType<SubmarineResources>();
    }

    public void StartService()
    {
        if (_active) return;
        _active = true;
        _refueled = false;
        _repaired = false;
        _resupplied = false;
        _serviceStartGameTime = Time.time;
        Debug.Log("[Port] Обслуживание начато.");
    }

    private void Update()
    {
        if (!_active) return;

        float realSecPerHour = PlayerStats.Instance != null
            ? PlayerStats.Instance.RealSecondsPerGameHour : 900f;

        float elapsedRealSeconds = Time.time - _serviceStartGameTime;
        float gameHoursElapsed = elapsedRealSeconds / realSecPerHour;

        var hp = PlayerHealth.Instance;

        if (gameHoursElapsed >= refuelDurationHours && !_refueled)
        {
            _refueled = true;
            if (_resources != null) _resources.RefuelDiesel(refuelPercent);
            Debug.Log("[Port] Дизель заправлен.");
        }

        if (gameHoursElapsed >= repairDurationHours && !_repaired)
        {
            _repaired = true;
            if (hp != null)
            {
                hp.RepairHull(repairHullPercent);
                hp.RepairSystems(repairSystemsPercent);
            }
            Debug.Log("[Port] Ремонт завершён.");
        }

        if (gameHoursElapsed >= resupplyDurationHours && !_resupplied)
        {
            _resupplied = true;
            Debug.Log("[Port] Снабжение доставлено.");
        }

        float totalHours = Mathf.Max(refuelDurationHours, repairDurationHours, resupplyDurationHours);
        if (gameHoursElapsed >= totalHours)
        {
            _active = false;
            Debug.Log("[Port] Обслуживание завершено.");
        }

        if (debugLogInterval > 0f)
        {
            _debugTimer += Time.deltaTime;
            if (_debugTimer >= debugLogInterval)
            {
                _debugTimer = 0f;
                Debug.Log($"[Port] Обслуживание: прошло {gameHoursElapsed:F1} игровых часов.");
            }
        }
    }
}