using UnityEngine;

/// <summary>
/// Невидимая граница карты. При выходе за полигон:
/// - мягко отталкивает подлодку внутрь,
/// - наносит урон пропорционально скорости (раз в 2 секунды).
/// </summary>
[RequireComponent(typeof(SubmarineController))]
public class MapBounds : MonoBehaviour
{
    [SerializeField] private float pushbackSpeed = 5f;
    [SerializeField] private float damageCooldown = 2f;
    [SerializeField] private float maxHullDamageAtFullSpeed = 15f;
    [SerializeField] private float maxSystemDamageAtFullSpeed = 5f;

    private SubmarineController _sub;
    private float _nextDamageTime;

    private void Awake()
    {
        _sub = GetComponent<SubmarineController>();
    }

    private void Update()
    {
        if (_sub == null || MapGenerator.Instance == null) return;

        Vector3 pos = _sub.transform.position;
        if (MapGenerator.Instance.IsInside(pos)) return;

        // Мягкий отталкивающий вектор к центру карты
        Vector3 toCenter = -new Vector3(pos.x, 0f, pos.z).normalized;
        _sub.ForceTeleport(pos + toCenter * pushbackSpeed * Time.deltaTime);
        _sub.SetTargetSpeed(0f);

        if (Time.time < _nextDamageTime) return;
        _nextDamageTime = Time.time + damageCooldown;

        float speedFactor = Mathf.Clamp01(_sub.SpeedKnots / _sub.MaxSpeedKnots);
        if (speedFactor < 0.05f) return;

        PlayerHealth.Instance?.TakeDamage(new PlayerHealth.DamageReport
        {
            HullDamage = maxHullDamageAtFullSpeed * speedFactor,
            SystemDamage = maxSystemDamageAtFullSpeed * speedFactor,
            ShakeIntensity = speedFactor * 0.7f,
            Source = "MapBoundary"
        });
    }
}