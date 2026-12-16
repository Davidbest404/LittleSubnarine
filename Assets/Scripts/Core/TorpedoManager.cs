using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Менеджер торпед. Хранит активные торпеды как данные, двигает их,
/// проверяет попадания, рисует Gizmos в Scene View.
/// </summary>
public class TorpedoManager : MonoBehaviour
{
    public static TorpedoManager Instance { get; private set; }

    [Header("Параметры торпеды")]
    [Tooltip("Скорость торпеды в узлах. Должна совпадать с TorpedoDataComputer.")]
    [SerializeField] private float speedKnots = 60f;
    [Tooltip("Максимальное время жизни торпеды (сек).")]
    [SerializeField] private float maxLifeSeconds = 180f;
    [Tooltip("Метров прямо после вылета, прежде чем начать поворот на гироугол.")]
    [SerializeField] private float armDistance = 12f;
    [Tooltip("Скорость поворота на гироугол (град/сек).")]
    [SerializeField] private float gyroTurnRateDegPerSec = 8f;
    [SerializeField] private float damage = 120f;

    [Header("Радиус попадания")]
    [SerializeField] private float hitRadiusCasual = 60f;
    [SerializeField] private float hitRadiusExpert = 20f;

    [Header("Визуал (опционально)")]
    [Tooltip("Префаб-капсула для визуализации. Если пусто — торпеда только в данных + Gizmos.")]
    [SerializeField] private GameObject visualPrefab;

    [Header("Отладка")]
    [SerializeField] private bool drawGizmos = true;
    [SerializeField] private bool logEvents = true;

    [Header("Звук взрыва")]
    [SerializeField] private AudioClip explosionClip;
    [SerializeField] private float explosionVolume = 0.9f;

    private readonly List<TorpedoData> _active = new();
    private readonly Dictionary<TorpedoData, GameObject> _visuals = new();
    private int _nextId = 1;

    public IReadOnlyList<TorpedoData> Active => _active;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    /// <summary>Запуск торпеды.</summary>
    public TorpedoData Launch(Vector3 position, Vector3 launchDir, float gyroAngle,
        Vector3 targetPoint, int targetShipId)
    {
        float hitR = GameDifficulty.Mode == DifficultyMode.Casual
            ? hitRadiusCasual : hitRadiusExpert;

        var data = new TorpedoData
        {
            Id = _nextId++,
            Position = position,
            LaunchDirection = launchDir.normalized,
            FinalDirection = Quaternion.Euler(0f, gyroAngle, 0f) * launchDir.normalized,
            CurrentDirection = launchDir.normalized,
            TargetPoint = targetPoint,
            TargetShipId = targetShipId,
            GyroAngle = gyroAngle,
            SpeedMs = speedKnots * 0.514444f,
            ArmDistance = armDistance,
            GyroTurnRateDegPerSec = gyroTurnRateDegPerSec,
            Life = 0f,
            MaxLife = maxLifeSeconds,
            Damage = damage,
            HitRadius = hitR,
            IsActive = true,
            GyroReached = false
        };

        _active.Add(data);

        if (visualPrefab != null)
        {
            var visual = Instantiate(visualPrefab, position, Quaternion.LookRotation(launchDir));
            _visuals[data] = visual;
        }

        if (logEvents)
            Debug.Log($"[TorpedoManager] Launch #{data.Id}: gyro {gyroAngle:F1}°, " +
                      $"speed {speedKnots} уз, TTI ~{(targetPoint - position).magnitude / data.SpeedMs:F0} сек, " +
                      $"pos {position}");

        return data;
    }

    private void Update()
    {
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            var t = _active[i];
            UpdateTorpedo(t, Time.deltaTime);

            // Обновляем визуал
            if (_visuals.TryGetValue(t, out var vis) && vis != null)
            {
                vis.transform.position = t.Position;
                vis.transform.rotation = Quaternion.LookRotation(t.CurrentDirection);
            }

            if (!t.IsActive)
            {
                if (_visuals.TryGetValue(t, out var v) && v != null)
                    Destroy(v);
                _visuals.Remove(t);
                _active.RemoveAt(i);
            }
        }
    }

    private void UpdateTorpedo(TorpedoData t, float dt)
    {
        t.Life += dt;
        if (t.Life > t.MaxLife)
        {
            if (logEvents) Debug.Log($"[TorpedoManager] #{t.Id} истекла (maxLife).");
            t.IsActive = false;
            return;
        }

        // Фаза 1: прямо после вылета
        if (t.Traveled < t.ArmDistance)
        {
            t.CurrentDirection = t.LaunchDirection;
            t.Position += t.CurrentDirection * t.SpeedMs * dt;
            t.Traveled += t.SpeedMs * dt;
        }
        else
        {
            // Фаза 2: плавный поворот на гироугол
            if (!t.GyroReached)
            {
                float currentGyro = Vector3.SignedAngle(
                    t.LaunchDirection, t.CurrentDirection, Vector3.up);

                if (Mathf.Abs(Mathf.DeltaAngle(currentGyro, t.GyroAngle)) > 0.5f)
                {
                    float step = t.GyroTurnRateDegPerSec * dt;
                    float newGyro = Mathf.MoveTowardsAngle(currentGyro, t.GyroAngle, step);
                    t.CurrentDirection = Quaternion.Euler(0f, newGyro, 0f) * t.LaunchDirection;
                }
                else
                {
                    t.CurrentDirection = t.FinalDirection;
                    t.GyroReached = true;
                }
            }

            t.Position += t.CurrentDirection * t.SpeedMs * dt;
        }

        CheckHit(t);
    }

    private void CheckHit(TorpedoData t)
    {
        if (ConvoySpawner.Instance == null) return;

        foreach (var ship in ConvoySpawner.Instance.AllShips)
        {
            if (!ship.IsActive || ship.IsSunk) continue;

            if (Vector3.Distance(ship.WorldPosition, t.Position) < t.HitRadius)
            {
                ship.Health -= t.Damage;
                if (ship.Health <= 0f) ship.IsSunk = true;

                if (logEvents)
                    Debug.Log($"[TorpedoManager] #{t.Id} ПОПАЛА в #{ship.Id}! HP: {ship.Health:F0}");

                if (explosionClip != null)
                {
                    AudioSource.PlayClipAtPoint(explosionClip, t.Position, explosionVolume);
                }

                t.IsActive = false;
                return;
            }
        }
    }

    // ─── Gizmos (видны в Scene View во время Play) ───

    private void OnDrawGizmos()
    {
        if (!drawGizmos) return;

        foreach (var t in _active)
        {
            // Сфера радиуса попадания
            Gizmos.color = new Color(1f, 0.3f, 0.1f, 0.7f);
            Gizmos.DrawWireSphere(t.Position, t.HitRadius);

            // Текущее направление (жёлтая линия)
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(t.Position, t.Position + t.CurrentDirection * 60f);

            // Исходное направление вылета (белая пунктирная)
            Gizmos.color = new Color(1f, 1f, 1f, 0.4f);
            Gizmos.DrawLine(t.Position, t.Position + t.LaunchDirection * 25f);

            // Линия до точки перехвата (зелёная)
            Gizmos.color = new Color(0.2f, 1f, 0.2f, 0.6f);
            Gizmos.DrawLine(t.Position, t.TargetPoint);

            // Точка перехвата (маленькая зелёная сфера)
            Gizmos.color = new Color(0.2f, 1f, 0.2f, 0.9f);
            Gizmos.DrawSphere(t.TargetPoint, 5f);

            // Подпись с ID и временем
#if UNITY_EDITOR
            UnityEditor.Handles.color = Color.white;
            UnityEditor.Handles.Label(t.Position + Vector3.up * 15f,
                $"#{t.Id}\nGyro {t.GyroAngle:F0}°\nLife {t.Life:F0}с");
#endif
        }
    }
}