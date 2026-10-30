using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Замкнутая карта: полигон с шумом по краю. Хранит границы и порты.
/// При генерации портов создаёт GameObject с PortZone в каждой точке.
/// </summary>
public class MapGenerator : MonoBehaviour
{
    public static MapGenerator Instance { get; private set; }

    [Header("Границы карты")]
    [SerializeField] private float mapRadiusMeters = 5000f;
    [SerializeField] private int borderSegments = 48;
    [SerializeField] private float borderJitterMeters = 600f;

    [Header("Порты")]
    [SerializeField] private int portCount = 2;
    [SerializeField] private float portMinDistanceFactor = 0.4f;
    [SerializeField] private float portRadiusMeters = 400f;

    private Vector3[] _border;
    private readonly List<Vector3> _ports = new();
    private readonly List<GameObject> _portZones = new();

    public IReadOnlyList<Vector3> Ports => _ports;
    public IReadOnlyList<Vector3> BorderPoints => _border;
    public float MapRadius => mapRadiusMeters;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        GenerateBorder();
        GeneratePorts();
    }

    private void GenerateBorder()
    {
        _border = new Vector3[borderSegments];
        float seed = Random.value * 1000f;

        for (int i = 0; i < borderSegments; i++)
        {
            float angle = i * Mathf.PI * 2f / borderSegments;
            float noise = Mathf.PerlinNoise(seed, i * 0.3f) * 2f - 1f;
            float radius = mapRadiusMeters + noise * borderJitterMeters;
            _border[i] = new Vector3(
                Mathf.Sin(angle) * radius,
                0f,
                Mathf.Cos(angle) * radius);
        }
        Debug.Log($"[MapGenerator] Карта: сегментов {borderSegments}, радиус {mapRadiusMeters} м.");
    }

    private void GeneratePorts()
    {
        for (int i = 0; i < portCount; i++)
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                float angle = Random.value * Mathf.PI * 2f;
                float dist = Random.Range(mapRadiusMeters * 0.3f, mapRadiusMeters * 0.7f);
                Vector3 pos = new Vector3(
                    Mathf.Sin(angle) * dist,
                    0f,
                    Mathf.Cos(angle) * dist);

                if (!IsInside(pos)) continue;
                if (_ports.Exists(p => Vector3.Distance(p, pos) < mapRadiusMeters * portMinDistanceFactor))
                    continue;

                _ports.Add(pos);

                // Создаём GameObject с PortZone для этого порта
                var go = new GameObject($"PortZone_{i}");
                go.transform.position = pos;
                go.transform.SetParent(transform);
                var zone = go.AddComponent<PortZone>();
                zone.Initialize(portRadiusMeters);
                _portZones.Add(go);

                break;
            }
        }
        Debug.Log($"[MapGenerator] Портов: {_ports.Count}");
    }

    public bool IsInside(Vector3 worldPos)
    {
        Vector2 p = new Vector2(worldPos.x, worldPos.z);
        bool inside = false;

        for (int i = 0, j = _border.Length - 1; i < _border.Length; j = i++)
        {
            Vector2 a = new Vector2(_border[i].x, _border[i].z);
            Vector2 b = new Vector2(_border[j].x, _border[j].z);

            bool intersect = ((a.y > p.y) != (b.y > p.y)) &&
                             (p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x);
            if (intersect) inside = !inside;
        }
        return inside;
    }

    public float DistanceToBorder(Vector3 worldPos)
    {
        float min = float.MaxValue;
        Vector2 p = new Vector2(worldPos.x, worldPos.z);

        for (int i = 0, j = _border.Length - 1; i < _border.Length; j = i++)
        {
            Vector2 a = new Vector2(_border[j].x, _border[j].z);
            Vector2 b = new Vector2(_border[i].x, _border[i].z);
            float d = DistanceToSegment(p, a, b);
            if (d < min) min = d;
        }
        return min;
    }

    private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float len2 = ab.sqrMagnitude;
        if (len2 < 0.0001f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
        return Vector2.Distance(p, a + ab * t);
    }

    public List<Vector3> GetBorderPointsNear(Vector3 center, float radius)
    {
        var result = new List<Vector3>();
        Vector2 c = new Vector2(center.x, center.z);

        for (int i = 0, j = _border.Length - 1; i < _border.Length; j = i++)
        {
            Vector3 a = _border[j];
            Vector3 b = _border[i];
            Vector2 av = new Vector2(a.x, a.z);
            Vector2 bv = new Vector2(b.x, b.z);

            if (Vector2.Distance(c, av) < radius || Vector2.Distance(c, bv) < radius ||
                DistanceToSegment(c, av, bv) < radius)
            {
                result.Add(a);
                result.Add(b);
            }
        }
        return result;
    }

    private void OnDrawGizmos()
    {
        if (_border == null || _border.Length < 2) return;

        Gizmos.color = Color.yellow;
        for (int i = 0; i < _border.Length; i++)
        {
            int next = (i + 1) % _border.Length;
            Gizmos.DrawLine(_border[i], _border[next]);
        }

        Gizmos.color = Color.cyan;
        foreach (var port in _ports)
            Gizmos.DrawWireSphere(port, portRadiusMeters);
    }
}