using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Рисует границу карты на радаре.
/// Требует, чтобы этот объект был дочерним к RadarPanel и имел тот же размер.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class RadarBorderGraphic : MaskableGraphic
{
    [SerializeField] private float lineThickness = 2f;
    [SerializeField] private Color borderColor = new Color(0.2f, 1f, 0.2f, 0.35f);

    private MapGenerator _map;
    private SubmarineController _sub;

    protected override void Awake()
    {
        base.Awake();
        _map = MapGenerator.Instance;
        _sub = SubmarineController.Instance;
    }

    private float _redrawTimer;

    private void Update()
    {
        _redrawTimer -= Time.deltaTime;
        if (_redrawTimer > 0f) return;
        _redrawTimer = 0.1f;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_map == null || _sub == null) return;

        var border = _map.BorderPoints;
        if (border == null || border.Count < 2) return;

        Rect rect = rectTransform.rect;
        float radiusPixels = Mathf.Min(rect.width, rect.height) * 0.5f;
        Vector2 center = rect.center;

        float range = _sub.DepthMeters <= 1f
            ? 10000f
            : 1500f;

        Vector3 subPos = _sub.transform.position;
        float subHeading = _sub.HeadingDegrees;

        for (int i = 0; i < border.Count; i++)
        {
            Vector3 aWorld = border[i];
            Vector3 bWorld = border[(i + 1) % border.Count];

            if (!TryWorldToRadar(aWorld, subPos, subHeading, range, radiusPixels, out Vector2 a)) continue;
            if (!TryWorldToRadar(bWorld, subPos, subHeading, range, radiusPixels, out Vector2 b)) continue;

            if (!ClipSegmentToCircle(a, b, radiusPixels, out Vector2 ca, out Vector2 cb)) continue;

            AddLineSegment(vh, ca + center, cb + center, lineThickness, borderColor);
        }
    }

    private bool TryWorldToRadar(Vector3 world, Vector3 subPos, float subHeading, float rangeMeters,
        float radiusPixels, out Vector2 radarPos)
    {
        Vector3 delta = world - subPos;
        delta.y = 0f;
        float dist = delta.magnitude;
        if (dist > rangeMeters) { radarPos = default; return false; }

        float worldBearing = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
        float relAngle = Mathf.DeltaAngle(subHeading, worldBearing);
        float relRad = relAngle * Mathf.Deg2Rad;
        float normalized = dist / rangeMeters;

        radarPos = new Vector2(Mathf.Sin(relRad), Mathf.Cos(relRad)) * normalized * radiusPixels;
        return true;
    }

    private bool ClipSegmentToCircle(Vector2 a, Vector2 b, float radius, out Vector2 ca, out Vector2 cb)
    {
        ca = a; cb = b;
        bool aIn = a.sqrMagnitude <= radius * radius;
        bool bIn = b.sqrMagnitude <= radius * radius;
        if (aIn && bIn) return true;

        Vector2 d = b - a;
        float A = Vector2.Dot(d, d);
        if (A < 1e-6f) return false;
        float B = 2f * Vector2.Dot(a, d);
        float C = Vector2.Dot(a, a) - radius * radius;
        float disc = B * B - 4f * A * C;
        if (disc < 0f) return false;

        float sqrtDisc = Mathf.Sqrt(disc);
        float t1 = (-B - sqrtDisc) / (2f * A);
        float t2 = (-B + sqrtDisc) / (2f * A);

        float tMin = Mathf.Max(0f, Mathf.Min(t1, t2));
        float tMax = Mathf.Min(1f, Mathf.Max(t1, t2));
        if (tMin > tMax) return false;

        ca = a + d * tMin;
        cb = a + d * tMax;
        return true;
    }

    private void AddLineSegment(VertexHelper vh, Vector2 start, Vector2 end, float thickness, Color color)
    {
        Vector2 dir = (end - start).normalized;
        Vector2 normal = new Vector2(-dir.y, dir.x) * thickness * 0.5f;
        int idx = vh.currentVertCount;
        vh.AddVert(start - normal, color, Vector2.zero);
        vh.AddVert(start + normal, color, Vector2.zero);
        vh.AddVert(end + normal, color, Vector2.zero);
        vh.AddVert(end - normal, color, Vector2.zero);
        vh.AddTriangle(idx, idx + 1, idx + 2);
        vh.AddTriangle(idx, idx + 2, idx + 3);
    }
}