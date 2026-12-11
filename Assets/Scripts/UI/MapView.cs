using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MapView : MonoBehaviour
{
    public static MapView Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private RawImage mapImage;
    [SerializeField] private RectTransform mapArea;
    [SerializeField] private RectTransform playerMarker;
    [SerializeField] private GameObject pinPrefab;
    [SerializeField] private bool showPinCoordinates = true;

    [Header("Настройки")]
    [SerializeField] private int textureSize = 512;

    private Texture2D _texture;
    private readonly List<RectTransform> _pins = new();
    private readonly Dictionary<int, RectTransform> _pinsByShip = new();

    public IReadOnlyList<RectTransform> Pins => _pins;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        if (MapGenerator.Instance != null && mapImage != null)
        {
            _texture = MapTextureGenerator.Generate(textureSize, MapGenerator.Instance);
            mapImage.texture = _texture;
        }
    }

    private void Update()
    {
        UpdatePlayerMarker();
    }

    private void UpdatePlayerMarker()
    {
        var sub = SubmarineController.Instance;
        if (sub == null || playerMarker == null || mapArea == null) return;
        playerMarker.anchoredPosition = WorldToMap(sub.transform.position);
        playerMarker.localRotation = Quaternion.Euler(0f, 0f, -sub.HeadingDegrees);
    }

    public Vector2 WorldToMap(Vector3 world)
    {
        if (MapGenerator.Instance == null || mapArea == null) return Vector2.zero;
        float scale = (mapArea.rect.width * 0.5f) / MapGenerator.Instance.MapRadius;
        return new Vector2(world.x, world.z) * scale;
    }

    public Vector3 MapToWorld(Vector2 local)
    {
        if (MapGenerator.Instance == null || mapArea == null) return Vector3.zero;
        float scale = MapGenerator.Instance.MapRadius / (mapArea.rect.width * 0.5f);
        return new Vector3(local.x * scale, 0f, local.y * scale);
    }

    public void AddPinForShip(int shipId, Vector3 worldPos)
    {
        if (_pinsByShip.ContainsKey(shipId)) return;
        if (pinPrefab == null || mapArea == null) return;

        // Создаём как GameObject, потом берём RectTransform
        var pinGO = Instantiate(pinPrefab, mapArea);
        pinGO.transform.SetAsLastSibling();

        var pin = pinGO.GetComponent<RectTransform>();
        if (pin == null)
        {
            Debug.LogError($"[Map] У префаба пина нет RectTransform! Пин должен быть UI-элементом (Image/TMP).");
            Destroy(pinGO);
            return;
        }

        pin.anchoredPosition = WorldToMap(worldPos);
        UpdatePinLabel(pin, worldPos);

        _pins.Add(pin);
        _pinsByShip[shipId] = pin;
    }

    public void TogglePin(Vector2 localPos)
    {
        if (pinPrefab == null || mapArea == null) return;

        // Проверка на снятие существующего
        for (int i = 0; i < _pins.Count; i++)
        {
            if (Vector2.Distance(_pins[i].anchoredPosition, localPos) < 15f)
            {
                int removeId = -1;
                foreach (var kv in _pinsByShip)
                    if (kv.Value == _pins[i]) { removeId = kv.Key; break; }
                if (removeId >= 0) _pinsByShip.Remove(removeId);

                Destroy(_pins[i].gameObject);
                _pins.RemoveAt(i);
                return;
            }
        }

        var pinGO = Instantiate(pinPrefab, mapArea);
        pinGO.transform.SetAsLastSibling();
        var pin = pinGO.GetComponent<RectTransform>();
        if (pin == null) { Destroy(pinGO); return; }

        pin.anchoredPosition = localPos;
        Vector3 world = MapToWorld(localPos);
        UpdatePinLabel(pin, world);
        _pins.Add(pin);
    }

    private void UpdatePinLabel(RectTransform pin, Vector3 worldPos)
    {
        if (!showPinCoordinates) return;
        var label = pin.GetComponentInChildren<TextMeshProUGUI>();
        if (label == null) return;
        label.text = $"X:{worldPos.x:F0}\nZ:{worldPos.z:F0}";
    }
}