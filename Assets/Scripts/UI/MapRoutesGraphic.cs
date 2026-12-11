using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Рисует маршруты активных кораблей на карте.
/// Линия от текущей позиции корабля к его точке назначения.
/// Перерисовывается раз в 0.2 сек.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class MapRoutesGraphic : MaskableGraphic
{
    [SerializeField] private float lineThickness = 1.5f;
    [SerializeField] private Color routeColor = new Color(0.3f, 0.4f, 0.6f, 0.55f);
    [SerializeField] private float redrawInterval = 0.2f;

    private float _timer;

    private void Update()
    {
        _timer -= Time.deltaTime;
        if (_timer > 0f) return;
        _timer = redrawInterval;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        var map = MapView.Instance;
        if (map == null || ConvoySpawner.Instance == null) return;

        Rect rect = rectTransform.rect;
        Vector2 center = rect.center;

        foreach (var ship in ConvoySpawner.Instance.AllShips)
        {
            if (!ship.IsActive) continue;
            if (!ship.FollowsRoute) continue;  // только те, у кого есть маршрут

            Vector2 from = map.WorldToMap(ship.WorldPosition) + center;
            Vector2 to = map.WorldToMap(ship.Destination) + center;

            AddLine(vh, from, to, lineThickness, routeColor);
        }
    }

    private void AddLine(VertexHelper vh, Vector2 start, Vector2 end, float thickness, Color color)
    {
        Vector2 dir = end - start;
        if (dir.sqrMagnitude < 0.0001f) return;

        Vector2 normal = new Vector2(-dir.y, dir.x).normalized * thickness * 0.5f;
        int idx = vh.currentVertCount;
        vh.AddVert(start - normal, color, Vector2.zero);
        vh.AddVert(start + normal, color, Vector2.zero);
        vh.AddVert(end + normal, color, Vector2.zero);
        vh.AddVert(end - normal, color, Vector2.zero);
        vh.AddTriangle(idx, idx + 1, idx + 2);
        vh.AddTriangle(idx, idx + 2, idx + 3);
    }
}