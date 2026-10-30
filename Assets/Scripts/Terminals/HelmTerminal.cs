using UnityEngine;
using TMPro;

/// <summary>
/// Терминал управления: экран с показаниями + управление через физические элементы
/// (штурвал, рычаг хода, рычаг глубины, кнопка «Всплыть»).
/// Сам терминал НЕ управляет подлодкой — только отображает.
/// </summary>
public class HelmTerminal : TerminalBase
{
    [Header("Дисплей — TMP_Text")]
    [SerializeField] private TMP_Text speedText;
    [SerializeField] private TMP_Text headingText;
    [SerializeField] private TMP_Text depthText;

    [Header("Стрелки приборов (опционально)")]
    [SerializeField] private GaugeNeedle depthNeedle;
    [SerializeField] private GaugeNeedle speedNeedle;

    private SubmarineController _sub;

    private void Start()
    {
        _sub = SubmarineController.Instance;
    }

    protected override void OnOpened() { }
    protected override void OnClosed() { }

    private void Update()
    {
        if (!IsOpen || _sub == null) return;

        if (speedText != null)
            speedText.text = $"СКОРОСТЬ\n{_sub.SpeedKnots:F1} уз";
        if (headingText != null)
            headingText.text = $"КУРС\n{_sub.HeadingDegrees:F0}°";
        if (depthText != null)
            depthText.text = $"ГЛУБИНА\n{_sub.DepthMeters:F1} м";

        if (depthNeedle != null)
            depthNeedle.SetNormalizedValue(_sub.DepthMeters / 200f);
        if (speedNeedle != null)
            speedNeedle.SetNormalizedValue(_sub.SpeedKnots / _sub.MaxSpeedKnots);
    }
}