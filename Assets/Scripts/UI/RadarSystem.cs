using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class RadarSystem : MonoBehaviour
{
    public static RadarSystem Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private RectTransform radarArea;
    [SerializeField] private RadarBlipUI blipPrefab;
    [SerializeField] private RectTransform sweepNeedle;
    [SerializeField] private int poolSize = 64;
    [SerializeField] private float edgePaddingPixels = 12f;

    [Header("Дальность")]
    [SerializeField] private float surfaceRangeMeters = 10000f;
    [SerializeField] private float underwaterRangeMeters = 1500f;
    [SerializeField] private float surfaceDepthThreshold = 1f;

    [Header("Развёртка")]
    [SerializeField] private float sweepSpeedDegPerSec = 60f;
    [SerializeField] private float tailAngleDeg = 90f;

    [Header("Обновление контактов")]
    [SerializeField] private float contactsUpdateInterval = 0.1f;

    [Header("Визуал блипов")]
    [SerializeField] private Color blipColor = new Color(0.2f, 1f, 0.2f, 1f);
    [SerializeField] private float shipScale = 1f;
    [SerializeField] private float mineScale = 0.45f;

    [Header("Шум")]
    [SerializeField] private int noiseBlipCount = 12;
    [SerializeField] private float noiseUpdateInterval = 2f;
    [SerializeField] private float noiseMinDistNormalized = 0.85f;
    [SerializeField] private float noiseMaxDistNormalized = 0.98f;
    [SerializeField] private float noiseScale = 0.35f;
    [SerializeField] private float noiseMaxAlpha = 0.35f;

    [Header("Трейлы")]
    [SerializeField] private int trailLength = 4;
    [SerializeField] private float trailAlphaStep = 0.25f;

    [Header("Тултип")]
    [SerializeField] private TextMeshProUGUI tooltipText;
    [SerializeField] private float tooltipUpdateInterval = 0.15f;

    [Header("Pin (Casual)")]
    [SerializeField] private float pinDwellSeconds = 0.5f;

    public static event System.Action<int, bool> OnContactSwept; // (Id, IsMine)

    private float _prevSweepAngle;

    private RadarContact _hoveredContact;
    private float _hoverTimer;

    [Header("Отладка")]
    [Tooltip("Если включено — все блипы видны постоянно, без развёртки. Для проверки поворота.")]
    [SerializeField] private bool persistentBlips = false;
    [Tooltip("Логировать курс и позицию подлодки раз в секунду.")]
    [SerializeField] private bool debugLogHeading = false;

    private Camera _canvasCamera;

    private class RadarContact
    {
        public int Id;
        public Vector3 WorldPos;
        public Vector3 PrevWorldPos;
        public bool IsMine;
        public float SpeedKnots;
        public float CourseDegrees;
        public readonly List<Vector3> Trail = new();
    }

    private struct NoiseBlip
    {
        public float AngleDeg;
        public float NormalizedDist;
    }

    private readonly List<RadarBlipUI> _pool = new();
    private readonly List<RadarContact> _contacts = new();
    private readonly List<NoiseBlip> _noiseBlips = new();

    private float _sweepAngle;
    private float _contactsTimer;
    private float _noiseTimer;
    private float _debugTimer;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (radarArea == null || blipPrefab == null)
        {
            Debug.LogError("[RadarSystem] Не назначены radarArea или blipPrefab!");
            enabled = false;
            return;
        }

        for (int i = 0; i < poolSize; i++)
        {
            var blip = Instantiate(blipPrefab, radarArea);
            blip.Hide();
            _pool.Add(blip);
        }
    }

    private void Update()
    {
        _prevSweepAngle = _sweepAngle;
        _sweepAngle = (_sweepAngle + sweepSpeedDegPerSec * Time.deltaTime) % 360f;
        if (sweepNeedle != null)
            sweepNeedle.localRotation = Quaternion.Euler(0f, 0f, -_sweepAngle);

        // Проверяем, прошла ли развёртка через контакты
        SweepContacts();

        _contactsTimer -= Time.deltaTime;
        if (_contactsTimer <= 0f)
        {
            _contactsTimer = contactsUpdateInterval;
            RefreshContacts();
        }

        _noiseTimer -= Time.deltaTime;
        if (_noiseTimer <= 0f)
        {
            _noiseTimer = noiseUpdateInterval;
            RefreshNoise();
        }

        RenderBlips();

        if (debugLogHeading)
        {
            _debugTimer += Time.deltaTime;
            if (_debugTimer >= 1f)
            {
                _debugTimer = 0f;
                var sub = SubmarineController.Instance;
                if (sub != null)
                {
                    Debug.Log($"[Radar] Heading: {sub.HeadingDegrees:F1}°, " +
                              $"Depth: {sub.DepthMeters:F1}м, Pos: {sub.transform.position}");
                }
            }
        }
    }

    private void SweepContacts()
    {
        if (persistentBlips) return; // в отладке не пикаем
        if (OnContactSwept == null) return;

        float sweepDelta = Mathf.DeltaAngle(_prevSweepAngle, _sweepAngle);
        if (sweepDelta <= 0f) return; // защита от wrap

        var sub = SubmarineController.Instance;
        if (sub == null) return;

        foreach (var c in _contacts)
        {
            float relAngle = GetContactAngle(c, sub);
            if (relAngle < 0f) continue; // контакт за пределами радара

            float contactDelta = Mathf.DeltaAngle(_prevSweepAngle, relAngle);
            if (contactDelta >= 0f && contactDelta <= sweepDelta)
                OnContactSwept.Invoke(c.Id, c.IsMine);
        }
    }

    private float GetContactAngle(RadarContact c, SubmarineController sub)
    {
        Vector3 delta = c.WorldPos - sub.transform.position;
        delta.y = 0f;
        float dist = delta.magnitude;
        float range = sub.DepthMeters <= surfaceDepthThreshold
            ? surfaceRangeMeters : underwaterRangeMeters;
        if (dist > range || dist < 0.01f) return -1f;

        float worldBearing = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
        float rel = Mathf.DeltaAngle(sub.HeadingDegrees, worldBearing);
        return ((rel % 360f) + 360f) % 360f;
    }

    private void RefreshContacts()
    {
        // Обновляем существующие контакты по Id, добавляем новые, удаляем пропавшие
        var activeIds = new HashSet<int>();

        if (ConvoySpawner.Instance != null)
        {
            foreach (var ship in ConvoySpawner.Instance.AllShips)
            {
                if (!ship.IsActive) continue;
                activeIds.Add(ship.Id);

                var c = _contacts.Find(x => x.Id == ship.Id && !x.IsMine);
                if (c == null)
                {
                    c = new RadarContact { Id = ship.Id, IsMine = false };
                    _contacts.Add(c);
                }
                c.PrevWorldPos = c.WorldPos;
                c.WorldPos = ship.WorldPosition;
                c.SpeedKnots = ship.SpeedKnots;
                c.CourseDegrees = ship.CourseDegrees;

                // История
                if (c.Trail.Count == 0 || Vector3.Distance(c.Trail[c.Trail.Count - 1], c.WorldPos) > 5f)
                {
                    c.Trail.Add(c.WorldPos);
                    if (c.Trail.Count > trailLength) c.Trail.RemoveAt(0);
                }
            }
        }

        if (MineField.Instance != null)
        {
            int mineIdx = 0;
            foreach (var mine in MineField.Instance.Mines)
            {
                if (mine.Triggered) continue;
                int id = -1000 - mineIdx++;
                activeIds.Add(id);

                var c = _contacts.Find(x => x.Id == id && x.IsMine);
                if (c == null)
                {
                    c = new RadarContact { Id = id, IsMine = true, WorldPos = mine.Position, PrevWorldPos = mine.Position };
                    _contacts.Add(c);
                }
            }
        }

        _contacts.RemoveAll(c => !activeIds.Contains(c.Id));
    }

    private void RefreshNoise()
    {
        _noiseBlips.Clear();
        for (int i = 0; i < noiseBlipCount; i++)
        {
            _noiseBlips.Add(new NoiseBlip
            {
                AngleDeg = Random.value * 360f,
                NormalizedDist = Random.Range(noiseMinDistNormalized, noiseMaxDistNormalized)
            });
        }
    }

    private void RenderBlips()
    {
        var sub = SubmarineController.Instance;
        if (sub == null) return;

        float range = sub.DepthMeters <= surfaceDepthThreshold ? surfaceRangeMeters : underwaterRangeMeters;
        float radiusPixels = radarArea.rect.width * 0.5f - edgePaddingPixels;
        Vector3 subPos = sub.transform.position;
        float subHeading = sub.HeadingDegrees;

        int idx = 0;
        RadarContact hovered = null;
        Vector2 mouseLocal = Vector2.zero;

        // Если курсор захвачен — используем центр экрана (прицел)
        Vector2 screenPoint = CursorManager.Instance != null && CursorManager.Instance.IsCaptured
            ? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
            : (Vector2)Input.mousePosition;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            radarArea, screenPoint, GetCanvasCamera(), out mouseLocal);

        foreach (var c in _contacts)
        {
            // Трейлы (старые позиции — тусклее)
            for (int t = 0; t < c.Trail.Count - 1; t++)
            {
                if (idx >= _pool.Count) break;
                if (!TryGetBlipData(c.Trail[t], subPos, subHeading, range, radiusPixels,
                    out Vector2 tPos, out float tAngle, out _)) continue;

                float age = (c.Trail.Count - 1 - t) / (float)c.Trail.Count;
                float trailAlpha = TailAlpha(tAngle) * (1f - age) * trailAlphaStep;
                if (trailAlpha <= 0.01f) continue;

                _pool[idx].Show(tPos, blipColor, 0f, (c.IsMine ? mineScale : shipScale) * 0.7f, trailAlpha);
                idx++;
            }

            // Текущий блип
            if (idx >= _pool.Count) break;
            if (!TryGetBlipData(c.WorldPos, subPos, subHeading, range, radiusPixels,
                out Vector2 uiPos, out float relAngle, out _)) continue;

            float alpha = TailAlpha(relAngle);
            if (alpha <= 0.01f) continue;

            _pool[idx].Show(uiPos, blipColor, 0f, c.IsMine ? mineScale : shipScale, alpha);

            // Проверка наведения (расстояние до мыши < 20 px)
            if (!c.IsMine && Vector2.Distance(mouseLocal, uiPos) < 20f)
                hovered = c;

            idx++;
        }

        for (int i = idx; i < _pool.Count; i++) _pool[i].Hide();

        UpdateTooltip(hovered);
    }

    private Camera GetCanvasCamera()
    {
        if (_canvasCamera != null) return _canvasCamera;
        var canvas = radarArea.GetComponentInParent<Canvas>();
        if (canvas == null) return null;
        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        _canvasCamera = canvas.worldCamera;
        return _canvasCamera;
    }
    private float TailAlpha(float contactAngleDeg)
    {
        if (persistentBlips) return 1f;
        float diff = ((_sweepAngle - contactAngleDeg) % 360f + 360f) % 360f;
        if (diff >= tailAngleDeg) return 0f;
        return 1f - diff / tailAngleDeg;
    }

    private bool TryGetBlipData(Vector3 targetWorld, Vector3 subWorld, float subHeading,
        float rangeMeters, float radiusPixels,
        out Vector2 uiPosition, out float relativeAngleDeg, out float normalizedDistance)
    {
        Vector3 delta = targetWorld - subWorld;
        delta.y = 0f;
        float distance = delta.magnitude;
        if (distance > rangeMeters || distance < 0.01f)
        {
            uiPosition = default; relativeAngleDeg = 0f; normalizedDistance = 1f;
            return false;
        }
        float worldBearing = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
        relativeAngleDeg = ((Mathf.DeltaAngle(subHeading, worldBearing) % 360f) + 360f) % 360f;
        normalizedDistance = distance / rangeMeters;
        float relRad = relativeAngleDeg * Mathf.Deg2Rad;
        uiPosition = new Vector2(
            Mathf.Sin(relRad) * normalizedDistance * radiusPixels,
            Mathf.Cos(relRad) * normalizedDistance * radiusPixels);
        return true;
    }

    private void UpdateTooltip(RadarContact hovered)
    {
        if (tooltipText == null) return;

        if (hovered != _hoveredContact)
        {
            _hoveredContact = hovered;
            _hoverTimer = 0f;
        }

        if (hovered == null || hovered.IsMine)
        {
            tooltipText.text = string.Empty;
            return;
        }

        if (GameDifficulty.Mode == DifficultyMode.Casual)
        {
            var sub = SubmarineController.Instance;
            float bearing = 0f;
            float range = 0f;

            if (sub != null)
            {
                Vector3 delta = hovered.WorldPos - sub.transform.position;
                delta.y = 0f;
                range = delta.magnitude;
                float worldBearing = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                bearing = Mathf.DeltaAngle(sub.HeadingDegrees, worldBearing);
            }

            tooltipText.text =
                $"ID: {hovered.Id}\n" +
                $"Пеленг: {bearing:F0}°\n" +
                $"Дистанция: {range:F0} м\n" +
                $"Скорость: {hovered.SpeedKnots:F1} уз\n" +
                $"Курс: {hovered.CourseDegrees:F0}°";
        }
        else
        {
            tooltipText.text = $"Контакт #{hovered.Id}";
        }

        // Dwell → пин (на любой сложности)
        _hoverTimer += Time.deltaTime;
        if (_hoverTimer >= pinDwellSeconds)
        {
            _hoverTimer = 0f;  // сбрасываем ДО вызова
            MapView.Instance?.AddPinForShip(hovered.Id, hovered.WorldPos);
        }
    }
}