using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MapView : MonoBehaviour
{
    public static MapView Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private RawImage mapImage;
    [SerializeField] private RectTransform mapArea;
    [SerializeField] private RectTransform playerMarker;
    [SerializeField] private RectTransform pinPrefab;

    [Header("Настройки")]
    [SerializeField] private int textureSize = 512;
    [SerializeField] private float snapRadiusPixels = 30f; // Casual: клик рядом с кораблём → точный пин

    private Texture2D _texture;
    private readonly List<RectTransform> _pins = new();
    private readonly Dictionary<int, RectTransform> _pinsByShip = new();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (MapGenerator.Instance != null)
        {
            _texture = MapTextureGenerator.Generate(textureSize, MapGenerator.Instance);
            if (mapImage != null) mapImage.texture = _texture;
        }
    }

    private void Update()
    {
        UpdatePlayerMarker();
    }

    private void UpdatePlayerMarker()
    {
        var sub = SubmarineController.Instance;
        if (sub == null || playerMarker == null) return;

        playerMarker.anchoredPosition = WorldToMap(sub.transform.position);
        playerMarker.localRotation = Quaternion.Euler(0f, 0f, -sub.HeadingDegrees);
    }

    public Vector2 WorldToMap(Vector3 world)
    {
        if (MapGenerator.Instance == null) return Vector2.zero;
        float scale = (mapArea.rect.width * 0.5f) / MapGenerator.Instance.MapRadius;
        return new Vector2(world.x, world.z) * scale;
    }

    public Vector3 MapToWorld(Vector2 local)
    {
        if (MapGenerator.Instance == null) return Vector3.zero;
        float scale = MapGenerator.Instance.MapRadius / (mapArea.rect.width * 0.5f);
        return new Vector3(local.x * scale, 0f, local.y * scale);
    }

    // ─── Один пин на корабль, независимо от того, как его поставили ───
    public void AddPinForShip(int shipId, Vector3 worldPos)
    {
        if (_pinsByShip.ContainsKey(shipId)) return;

        var pin = Instantiate(pinPrefab, mapArea);
        pin.anchoredPosition = WorldToMap(worldPos);
        _pins.Add(pin);
        _pinsByShip[shipId] = pin;
    }

    // ─── Ручная постановка кликом ───
    public void TogglePin(Vector2 localPos)
    {
        // В Casual: если рядом с известным кораблём — снапим к нему
        if (GameDifficulty.Mode == DifficultyMode.Casual && ConvoySpawner.Instance != null)
        {
            int bestId = -1;
            Vector3 bestWorld = Vector3.zero;
            float bestDist = snapRadiusPixels;

            foreach (var ship in ConvoySpawner.Instance.AllShips)
            {
                if (!ship.IsActive) continue;
                float d = Vector2.Distance(WorldToMap(ship.WorldPosition), localPos);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestId = ship.Id;
                    bestWorld = ship.WorldPosition;
                }
            }

            if (bestId >= 0)
            {
                AddPinForShip(bestId, bestWorld);
                return;
            }
        }

        // Иначе — обычный ручной пин (без ID)
        for (int i = 0; i < _pins.Count; i++)
        {
            if (Vector2.Distance(_pins[i].anchoredPosition, localPos) < 15f)
            {
                Destroy(_pins[i].gameObject);
                _pins.RemoveAt(i);
                return;
            }
        }

        var pin = Instantiate(pinPrefab, mapArea);
        pin.anchoredPosition = localPos;
        _pins.Add(pin);
    }
}