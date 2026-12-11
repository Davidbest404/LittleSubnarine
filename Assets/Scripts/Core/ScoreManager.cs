using UnityEngine;

/// <summary>
/// Бесконечный счёт. Начисляет очки за потопленных противников,
/// штрафует за гражданских и пропущенных военных. Ведёт репутацию.
/// </summary>
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [Header("Очки")]
    [SerializeField] private int pointsPerMilitarySunk = 100;
    [SerializeField] private int pointsPerPirateSunk = 50;
    [SerializeField] private int penaltyPerCivilianSunk = -200;
    [SerializeField] private int penaltyPerMilitarySkipped = -50;

    [Header("Репутация")]
    [SerializeField] private int reputationStart = 100;
    [SerializeField] private int reputationPerCorrect = 1;
    [SerializeField] private int reputationPerCivilianSunk = -10;
    [SerializeField] private int reputationPerMilitarySkipped = -5;
    [SerializeField] private int reputationMin = 0;
    [SerializeField] private int reputationMax = 200;

    public int Score { get; private set; }
    public int Reputation { get; private set; }
    public int MilitarySunk { get; private set; }
    public int PirateSunk { get; private set; }
    public int CivilianSunk { get; private set; }
    public int MilitarySkipped { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Reputation = reputationStart;
    }

    private void Update()
    {
        var spawner = ConvoySpawner.Instance;
        if (spawner == null) return;

        var convoys = spawner.Convoys;
        for (int c = 0; c < convoys.Count; c++)
        {
            var ships = convoys[c].Ships;
            for (int s = 0; s < ships.Count; s++)
            {
                var ship = ships[s];
                if (ship.ScoreProcessed) continue;

                if (ship.IsSunk)
                {
                    OnShipSunk(ship);
                    ship.ScoreProcessed = true;
                }
                else if (ship.Departed)
                {
                    if (ship.Type == ShipType.Military) OnMilitarySkipped(ship);
                    ship.ScoreProcessed = true;
                }
            }
        }
    }

    private void OnShipSunk(ShipData ship)
    {
        switch (ship.Type)
        {
            case ShipType.Military:
                Score += pointsPerMilitarySunk;
                MilitarySunk++;
                Reputation = Mathf.Clamp(Reputation + reputationPerCorrect, reputationMin, reputationMax);
                Debug.Log($"[Score] Военный #{ship.Id} потоплен. +{pointsPerMilitarySunk}. Всего: {Score}");
                break;

            case ShipType.Pirate:
                Score += pointsPerPirateSunk;
                PirateSunk++;
                Reputation = Mathf.Clamp(Reputation + reputationPerCorrect, reputationMin, reputationMax);
                Debug.Log($"[Score] Пират #{ship.Id} потоплен. +{pointsPerPirateSunk}. Всего: {Score}");
                break;

            case ShipType.Civilian:
                Score += penaltyPerCivilianSunk;
                CivilianSunk++;
                Reputation = Mathf.Clamp(Reputation + reputationPerCivilianSunk, reputationMin, reputationMax);
                Debug.Log($"[Score] ГРАЖДАНСКИЙ #{ship.Id} потоплен! {penaltyPerCivilianSunk}. Всего: {Score}");
                break;
        }
    }

    private void OnMilitarySkipped(ShipData ship)
    {
        Score += penaltyPerMilitarySkipped;
        MilitarySkipped++;
        Reputation = Mathf.Clamp(Reputation + reputationPerMilitarySkipped, reputationMin, reputationMax);
        Debug.Log($"[Score] Военный #{ship.Id} ушёл безнаказанным. {penaltyPerMilitarySkipped}. Всего: {Score}");
    }
}