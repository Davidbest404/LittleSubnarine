using System.Collections.Generic;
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

    private struct RadarContact
    {
        public Vector3 WorldPos;
        public bool IsMine;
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
        _sweepAngle = (_sweepAngle + sweepSpeedDegPerSec * Time.deltaTime) % 360f;
        if (sweepNeedle != null)
            sweepNeedle.localRotation = Quaternion.Euler(0f, 0f, -_sweepAngle);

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
    }

    private void RefreshContacts()
    {
        _contacts.Clear();
        if (ConvoySpawner.Instance != null)
        {
            foreach (var ship in ConvoySpawner.Instance.AllShips)
            {
                if (!ship.IsActive) continue;
                _contacts.Add(new RadarContact { WorldPos = ship.WorldPosition, IsMine = false });
            }
        }
        if (MineField.Instance != null)
        {
            foreach (var mine in MineField.Instance.Mines)
            {
                if (mine.Triggered) continue;
                _contacts.Add(new RadarContact { WorldPos = mine.Position, IsMine = true });
            }
        }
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

        float range = sub.DepthMeters <= surfaceDepthThreshold
            ? surfaceRangeMeters : underwaterRangeMeters;
        float radiusPixels = radarArea.rect.width * 0.5f - edgePaddingPixels;
        Vector3 subPos = sub.transform.position;
        float subHeading = sub.HeadingDegrees;

        int idx = 0;

        foreach (var c in _contacts)
        {
            if (idx >= _pool.Count) break;
            if (!TryGetBlipData(c.WorldPos, subPos, subHeading, range, radiusPixels,
                out Vector2 uiPos, out float relAngle, out float _)) continue;

            float alpha = TailAlpha(relAngle);
            if (alpha <= 0.01f) continue;

            float scale = c.IsMine ? mineScale : shipScale;
            _pool[idx].Show(uiPos, blipColor, 0f, scale, alpha);
            idx++;
        }

        foreach (var n in _noiseBlips)
        {
            if (idx >= _pool.Count) break;
            float alpha = TailAlpha(n.AngleDeg) * noiseMaxAlpha;
            if (alpha <= 0.01f) continue;

            float rad = n.AngleDeg * Mathf.Deg2Rad;
            Vector2 uiPos = new Vector2(
                Mathf.Sin(rad) * n.NormalizedDist * radiusPixels,
                Mathf.Cos(rad) * n.NormalizedDist * radiusPixels);

            _pool[idx].Show(uiPos, blipColor, 0f, noiseScale, alpha);
            idx++;
        }

        for (int i = idx; i < _pool.Count; i++) _pool[i].Hide();
    }

    private float TailAlpha(float contactAngleDeg)
    {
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
}