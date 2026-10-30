using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Поле течений: глобальный дрейф + вихри.
/// Влияет на снос подлодки и на эффективность хода.
/// </summary>
public class UnderwaterCurrentField : MonoBehaviour
{
    public static UnderwaterCurrentField Instance { get; private set; }

    [Header("Вихри")]
    [SerializeField] private int vortexCount = 5;
    [SerializeField] private float vortexRadiusMeters = 1500f;
    [SerializeField] private float maxCurrentSpeedMs = 1.2f;

    [Header("Глобальный дрейф")]
    [SerializeField] private float globalSpeedMs = 0.15f;
    [SerializeField] private Vector2 globalDirection = new Vector2(1f, 0.3f);

    [Header("Зависимость от глубины")]
    [SerializeField] private float surfaceBoostFactor = 1f;
    [SerializeField] private float depthDampingFactor = 0.2f;
    [SerializeField] private float maxDepthForDamping = 200f;

    private readonly List<Vector3> _vortexCenters = new();
    private readonly List<float> _vortexStrengths = new();

    public float MaxCurrentSpeed => maxCurrentSpeedMs;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        var map = MapGenerator.Instance;
        float mapRadius = map != null ? map.MapRadius : 5000f;

        for (int i = 0; i < vortexCount; i++)
        {
            float angle = Random.value * Mathf.PI * 2f;
            float dist = Random.Range(mapRadius * 0.15f, mapRadius * 0.85f);
            _vortexCenters.Add(new Vector3(
                Mathf.Sin(angle) * dist, 0f, Mathf.Cos(angle) * dist));
            _vortexStrengths.Add(Random.Range(0.5f, 1.2f) * (Random.value > 0.5f ? 1f : -1f));
        }
        Debug.Log($"[Currents] Вихрей: {vortexCount}");
    }

    public Vector3 GetCurrentAt(Vector3 worldPos)
    {
        Vector3 current = new Vector3(globalDirection.x, 0f, globalDirection.y).normalized * globalSpeedMs;

        for (int i = 0; i < _vortexCenters.Count; i++)
        {
            Vector3 toCenter = _vortexCenters[i] - worldPos;
            toCenter.y = 0f;
            float dist = toCenter.magnitude;
            if (dist > vortexRadiusMeters) continue;

            float falloff = 1f - Mathf.Clamp01(dist / vortexRadiusMeters);
            Vector3 tangent = Vector3.Cross(Vector3.up, toCenter.normalized);
            current += tangent * _vortexStrengths[i] * maxCurrentSpeedMs * falloff;
        }

        // Чем глубже — тем слабее течение
        if (SubmarineController.Instance != null)
        {
            float depth = SubmarineController.Instance.DepthMeters;
            float depthFactor = Mathf.Lerp(surfaceBoostFactor, depthDampingFactor,
                Mathf.Clamp01(depth / maxDepthForDamping));
            current *= depthFactor;
        }

        return current;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.4f);
        foreach (var c in _vortexCenters)
            Gizmos.DrawWireSphere(c, vortexRadiusMeters);
    }
}