using UnityEngine;

/// <summary>
/// ‘изический рычаг хода. ”держание E Ч управление, A/D Ч изменение скорости.
/// ¬изуал вращаетс€ вокруг выбранной оси модели, ќ“Ќќ—»“≈Ћ№Ќќ исходного
/// поворота (исходный наклон рычага не затираетс€).
/// ѕосле отпускани€ E значение сохран€етс€.
/// </summary>
public class PhysicalThrottle : MonoBehaviour, IInteractable
{
    [Header("—сылки")]
    [SerializeField] private Transform leverVisual;
    [SerializeField] private SubmarineController sub;

    [Header("ќсь вращени€ визуала (в локальном пространстве модели)")]
    [Tooltip("ƒл€ вертикального Capsule (ось Y), качающегос€ вперЄд-назад, " +
             "правильна€ ось Ч X.")]
    [SerializeField] private LocalRotationAxis rotationAxis = LocalRotationAxis.X;

    [Tooltip("Ќаправление наклона. ≈сли рычаг уходит вверх при увеличении хода Ч поставьте -1.")]
    [SerializeField] private float rotationSign = 1f;

    [Header("Ќастройки")]
    [SerializeField] private float changeSpeedKnotsPerSec = 2f;
    [SerializeField] private float maxLeverAngle = 45f;

    private bool _isHeld;
    private float _targetSpeed;
    private Quaternion _initialLocalRotation;

    private void Awake()
    {
        if (leverVisual != null)
            _initialLocalRotation = leverVisual.localRotation;
    }

    public string GetInteractionText()
    {
        if (!_isHeld) return "¬з€ть рычаг хода";
        float display = sub != null ? _targetSpeed : 0f;
        float max = sub != null ? sub.MaxSpeedKnots : 12f;
        return $"’од: A/D ({display:F1}/{max:F0} уз)";
    }

    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public void OnInteractStart(GameObject interactor)
    {
        if (sub == null) sub = SubmarineController.Instance;
        _isHeld = true;
        _targetSpeed = sub != null ? sub.SpeedKnots : 0f;
        CursorManager.Instance?.SetCaptured(true);

        var pc = interactor.GetComponent<PlayerController>() ?? FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.CanMove = false;
    }

    public void OnInteractHold(GameObject interactor, float deltaTime)
    {
        if (!_isHeld || sub == null) return;

        float input = 0f;
        if (Input.GetKey(KeyCode.A)) input -= 1f;
        if (Input.GetKey(KeyCode.D)) input += 1f;

        _targetSpeed = Mathf.Clamp(
            _targetSpeed + input * changeSpeedKnotsPerSec * deltaTime,
            0f, sub.MaxSpeedKnots);
        sub.SetTargetSpeed(_targetSpeed);

        UpdateVisual();
    }

    public void OnInteractEnd(GameObject interactor)
    {
        _isHeld = false;
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.CanMove = true;
    }

    private void UpdateVisual()
    {
        if (leverVisual == null || sub == null || sub.MaxSpeedKnots <= 0f) return;

        float t = _targetSpeed / sub.MaxSpeedKnots;
        // Ќаклон вперЄд Ч отрицательный угол вокруг выбранной оси
        float signed = -maxLeverAngle * t * rotationSign;

        Quaternion delta = rotationAxis switch
        {
            LocalRotationAxis.X => Quaternion.Euler(signed, 0f, 0f),
            LocalRotationAxis.Y => Quaternion.Euler(0f, signed, 0f),
            LocalRotationAxis.Z => Quaternion.Euler(0f, 0f, signed),
            _ => Quaternion.identity
        };

        leverVisual.localRotation = _initialLocalRotation * delta;
    }
}