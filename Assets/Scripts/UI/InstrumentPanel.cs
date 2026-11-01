using UnityEngine;

public enum InstrumentSource
{
    Speed,
    Depth,
    Diesel,
    Battery,
    Oxygen
}

/// <summary>
/// Универсальный скрипт для прибора. Читает источник (скорость, глубина,
/// топливо и т.д.) и обновляет одну стрелку — GaugeNeedle.
/// GaugeNeedle сам разберётся, вращать стрелку или двигать.
/// </summary>
public class InstrumentPanel : MonoBehaviour
{
    [Header("Источник данных")]
    [SerializeField] private InstrumentSource source;

    [Header("Стрелка")]
    [SerializeField] private GaugeNeedle gauge;

    private SubmarineController _sub;
    private SubmarineResources _res;

    private void Start()
    {
        _sub = SubmarineController.Instance;
        _res = FindFirstObjectByType<SubmarineResources>();
    }

    private void Update()
    {
        float value = source switch
        {
            InstrumentSource.Speed => _sub != null ? _sub.SpeedKnots : 0f,
            InstrumentSource.Depth => _sub != null ? _sub.DepthMeters : 0f,
            InstrumentSource.Diesel => _res != null ? _res.Diesel : 0f,
            InstrumentSource.Battery => _res != null ? _res.Battery : 0f,
            InstrumentSource.Oxygen => _res != null ? _res.Oxygen : 0f,
            _ => 0f
        };

        if (gauge != null) gauge.SetValue(value);
    }
}