using UnityEngine;

/// <summary>
/// Физический кноб для ввода числа в TDC.
/// Удержание E — управление, A/D — изменение значения.
/// Значение сохраняется после отпускания E.
/// </summary>
public class TorpedoKnob : MonoBehaviour, IInteractable
{
    [Header("Ссылки")]
    [SerializeField] private Transform knobVisual;

    [Header("Диапазон значений")]
    [SerializeField] private float minValue = 0f;
    [SerializeField] private float maxValue = 100f;
    [SerializeField] private float valuePerSec = 20f;

    [Header("Визуал")]
    [SerializeField] private LocalRotationAxis rotationAxis = LocalRotationAxis.Y;
    [SerializeField] private float rotationSign = 1f;
    [SerializeField] private float maxVisualAngle = 270f;

    [Header("Подпись")]
    [SerializeField] private string label = "Кноб";
    [SerializeField] private string unit = "";
    [SerializeField] private int decimals = 0;

    public float Value { get; private set; }

    private Quaternion _initialRot;
    private bool _held;

    private void Awake()
    {
        if (knobVisual != null) _initialRot = knobVisual.localRotation;
        Value = minValue;
        UpdateVisual();
    }

    public string GetInteractionText()
    {
        if (!_held)
            return $"{label}: {Value.ToString("F" + decimals)}{unit}";

        return $"A/D: {label} ({Value.ToString("F" + decimals)}{unit})";
    }

    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public void OnInteractStart(GameObject interactor)
    {
        _held = true;
        CursorManager.Instance?.SetCaptured(true);

        var pc = interactor.GetComponent<PlayerController>()
                 ?? FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.CanMove = false;
    }

    public void OnInteractHold(GameObject interactor, float deltaTime)
    {
        if (!_held) return;

        float input = 0f;
        if (Input.GetKey(KeyCode.A)) input -= 1f;
        if (Input.GetKey(KeyCode.D)) input += 1f;

        Value = Mathf.Clamp(Value + input * valuePerSec * deltaTime, minValue, maxValue);
        UpdateVisual();
    }

    public void OnInteractEnd(GameObject interactor)
    {
        _held = false;
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.CanMove = true;
    }

    private void UpdateVisual()
    {
        if (knobVisual == null) return;

        float t = Mathf.InverseLerp(minValue, maxValue, Value);
        float angle = Mathf.Lerp(-maxVisualAngle * 0.5f, maxVisualAngle * 0.5f, t) * rotationSign;

        Quaternion delta = rotationAxis switch
        {
            LocalRotationAxis.X => Quaternion.Euler(angle, 0f, 0f),
            LocalRotationAxis.Y => Quaternion.Euler(0f, angle, 0f),
            LocalRotationAxis.Z => Quaternion.Euler(0f, 0f, angle),
            _ => Quaternion.identity
        };

        knobVisual.localRotation = _initialRot * delta;
    }
}