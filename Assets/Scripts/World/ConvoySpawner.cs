using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Спавнит конвои (списки ShipData) на границе карты, двигает их.
/// До 3 конвоев одновременно. Состав — 1..7 кораблей. Скорость — 7..12 узлов.
/// Никаких GameObject'ов — только данные.
/// </summary>
public class ConvoySpawner : MonoBehaviour
{
    public static ConvoySpawner Instance { get; private set; }

    [Header("Спавн")]
    [SerializeField] private int maxConvoys = 3;
    [SerializeField] private float spawnCheckInterval = 30f;
    [SerializeField] private Vector2Int shipCountRange = new Vector2Int(1, 7);
    [SerializeField] private Vector2 speedRangeKnots = new Vector2(7f, 12f);
    [SerializeField] private float shipFormationSpread = 200f;

    [Header("Отладка")]
    [SerializeField] private float debugLogInterval = 15f;

    private readonly List<Convoy> _convoys = new();
    private float _spawnTimer;
    private float _debugTimer;

    public IReadOnlyList<Convoy> Convoys => _convoys;

    public IEnumerable<ShipData> AllShips
    {
        get
        {
            foreach (var c in _convoys)
                foreach (var s in c.Ships)
                    yield return s;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        if (MapGenerator.Instance == null)
        {
            Debug.LogError("[ConvoySpawner] Нужен MapGenerator в сцене!");
            return;
        }
        SpawnConvoy();
    }

    private void Update()
    {
        _spawnTimer -= Time.deltaTime;
        if (_spawnTimer <= 0f)
        {
            _spawnTimer = spawnCheckInterval;
            if (_convoys.Count < maxConvoys) SpawnConvoy();
        }

        foreach (var c in _convoys) c.Tick(Time.deltaTime);

        // Удаляем конвои, где все корабли неактивны
        _convoys.RemoveAll(c => c.IsEmpty);

        if (debugLogInterval > 0f)
        {
            _debugTimer += Time.deltaTime;
            if (_debugTimer >= debugLogInterval)
            {
                _debugTimer = 0f;
                int activeShips = 0;
                foreach (var s in AllShips) if (s.IsActive) activeShips++;
                Debug.Log($"[ConvoySpawner] Конвоев: {_convoys.Count}, активных кораблей: {activeShips}");
            }
        }
    }

    private void SpawnConvoy()
    {
        if (MapGenerator.Instance == null) return;

        var border = MapGenerator.Instance.BorderPoints;
        if (border == null || border.Count == 0) return;

        int startIdx = Random.Range(0, border.Count);
        Vector3 startPos = border[startIdx];

        int destIdx = (startIdx + border.Count / 2) % border.Count;
        int offset = Random.Range(-border.Count / 8, border.Count / 8 + 1);
        destIdx = (destIdx + offset + border.Count) % border.Count;
        Vector3 destPos = border[destIdx];

        int shipCount = Random.Range(shipCountRange.x, shipCountRange.y + 1);

        // Распределяем типы: ~50% гражданские, ~30% военные, ~20% пираты
        float r = Random.value;
        ShipType convoyType = r < 0.5f ? ShipType.Civilian
                            : r < 0.8f ? ShipType.Military
                            : ShipType.Pirate;

        var convoy = new Convoy();

        for (int i = 0; i < shipCount; i++)
        {
            float speed = Random.Range(speedRangeKnots.x, speedRangeKnots.y);
            Vector3 spread = Random.insideUnitSphere * shipFormationSpread;
            spread.y = 0f;

            int id = Random.Range(1000, 9999);

            var ship = new ShipData
            {
                Id = id,
                Type = convoyType,
                SpeedKnots = speed,
                WorldPosition = startPos + spread,
                FollowsRoute = convoyType != ShipType.Pirate
            };

            ship.Document = ShipDocumentGenerator.Generate(
                id, convoyType, 0f, speed, 1945);

            if (ship.FollowsRoute)
                ship.SetDestination(destPos + spread);
            else
                ship.SetDestination(ship.WorldPosition + Random.insideUnitSphere * 1000f);

            convoy.Ships.Add(ship);
        }

        _convoys.Add(convoy);
        Debug.Log($"[ConvoySpawner] {convoyType}, {shipCount} кор.");
    }

    private void OnDrawGizmos()
    {
        foreach (var convoy in _convoys)
        {
            foreach (var ship in convoy.Ships)
            {
                if (!ship.IsActive) continue;

                Color c = ship.Type switch
                {
                    ShipType.Civilian => Color.green,
                    ShipType.Military => Color.yellow,
                    ShipType.Pirate => Color.red,
                    _ => Color.white
                };
                Gizmos.color = c;
                Gizmos.DrawSphere(ship.WorldPosition, 50f);
            }
        }
    }
}

/// <summary>Конвой — набор кораблей, движущихся к общим точкам назначения.</summary>
public class Convoy
{
    public List<ShipData> Ships = new();
    public bool IsEmpty => Ships.TrueForAll(s => !s.IsActive);
    public void Tick(float deltaTime)
    {
        foreach (var ship in Ships) ship.Tick(deltaTime);
    }
}