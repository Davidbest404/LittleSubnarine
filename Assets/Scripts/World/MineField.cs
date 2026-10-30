using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Поле морских мин. Каждая мина — данные с горизонтальным радиусом и глубиной.
/// Срабатывает, когда подлодка в горизонтальном радиусе И на близкой глубине.
/// Наносит урон через PlayerHealth.
/// </summary>
public class MineField : MonoBehaviour
{
    public static MineField Instance { get; private set; }

    [Header("Спавн")]
    [SerializeField] private int mineCount = 15;
    [SerializeField] private float checkInterval = 0.25f;
    [SerializeField] private float portSafeZoneMeters = 800f;
    [SerializeField] private Vector2 mineDepthRange = new Vector2(20f, 100f);

    [Header("Параметры мин")]
    [SerializeField] private Vector2 hullDamageRange = new Vector2(30f, 50f);
    [SerializeField] private Vector2 triggerRadiusRange = new Vector2(20f, 35f);
    [SerializeField] private float verticalToleranceMeters = 15f;
    [SerializeField] private float systemDamage = 15f;
    [SerializeField] private float shakeIntensity = 0.9f;

    private readonly List<MineData> _mines = new();
    private float _checkTimer;

    public IReadOnlyList<MineData> Mines => _mines;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        if (MapGenerator.Instance != null) SpawnRandomMines();
    }

    private void SpawnRandomMines()
    {
        var map = MapGenerator.Instance;
        int attempts = 0;
        int spawned = 0;

        while (spawned < mineCount && attempts < mineCount * 20)
        {
            attempts++;
            float angle = Random.value * Mathf.PI * 2f;
            float dist = Random.Range(0f, map.MapRadius * 0.9f);
            Vector3 pos = new Vector3(
                Mathf.Sin(angle) * dist,
                -Random.Range(mineDepthRange.x, mineDepthRange.y),
                Mathf.Cos(angle) * dist);

            if (!map.IsInside(new Vector3(pos.x, 0f, pos.z))) continue;

            bool tooCloseToPort = false;
            foreach (var port in map.Ports)
            {
                if (Vector3.Distance(new Vector3(port.x, 0f, port.z),
                                     new Vector3(pos.x, 0f, pos.z)) < portSafeZoneMeters)
                {
                    tooCloseToPort = true;
                    break;
                }
            }
            if (tooCloseToPort) continue;

            _mines.Add(new MineData
            {
                Position = pos,
                TriggerRadius = Random.Range(triggerRadiusRange.x, triggerRadiusRange.y),
                HullDamage = Random.Range(hullDamageRange.x, hullDamageRange.y),
                SystemDamage = systemDamage,
                ShakeIntensity = shakeIntensity,
                Triggered = false
            });
            spawned++;
        }

        Debug.Log($"[MineField] Заспавнено мин: {_mines.Count}");
    }

    private void Update()
    {
        _checkTimer -= Time.deltaTime;
        if (_checkTimer > 0f) return;
        _checkTimer = checkInterval;

        var sub = SubmarineController.Instance;
        if (sub == null) return;

        Vector3 subPos = sub.transform.position;
        float subDepth = sub.DepthMeters;

        foreach (var mine in _mines)
        {
            if (mine.Triggered) continue;

            float horizontal = Vector2.Distance(
                new Vector2(subPos.x, subPos.z),
                new Vector2(mine.Position.x, mine.Position.z));
            if (horizontal > mine.TriggerRadius) continue;

            float mineDepth = -mine.Position.y;
            if (Mathf.Abs(mineDepth - subDepth) > verticalToleranceMeters) continue;

            mine.Triggered = true;
            Debug.Log($"[MineField] МИНА! Гориз. {horizontal:F1} м, глубина мины {mineDepth:F0} м, подлодки {subDepth:F0} м.");

            PlayerHealth.Instance?.TakeDamage(new PlayerHealth.DamageReport
            {
                HullDamage = mine.HullDamage,
                SystemDamage = mine.SystemDamage,
                ShakeIntensity = mine.ShakeIntensity,
                Source = "NavalMine"
            });
        }
    }

    private void OnDrawGizmos()
    {
        foreach (var mine in _mines)
        {
            Gizmos.color = mine.Triggered
                ? new Color(0.3f, 0.3f, 0.3f, 0.5f)
                : new Color(1f, 0.3f, 0.1f, 0.7f);
            Gizmos.DrawWireSphere(new Vector3(mine.Position.x, 0f, mine.Position.z), mine.TriggerRadius);
        }
    }
}