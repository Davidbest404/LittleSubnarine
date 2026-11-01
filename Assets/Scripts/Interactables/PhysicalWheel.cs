using UnityEngine;

/// <summary>
/// ‘изический штурвал. ”держание E Ч управление, A/D Ч поворот.
/// ¬изуал вращаетс€ вокруг выбранной оси модели, ќ“Ќќ—»“≈Ћ№Ќќ исходного
/// поворота (исходный поворот модели никогда не затираетс€).
/// ѕосле отпускани€ E штурвал остаЄтс€ в текущем положении, подлодка продолжает поворот.
/// </summary>
public class PhysicalWheel : MonoBehaviour, IInteractable
{
    [Header("—сылки")]
    [SerializeField] private Transform wheelVisual;
    [SerializeField] private SubmarineController sub;

    [Header("ќсь вращени€ визуала (в локальном пространстве модели)")]
    [Tooltip("ƒл€ стандартного Cylinder, лежащего как колесо через поворот X=90∞, " +
             "правильна€ ось Ч Y (ось цилиндра).")]
    [SerializeField] private LocalRotationAxis rotationAxis = LocalRotationAxis.Y;

    [Tooltip("Ќаправление вращени€ визуала. ≈сли крутитс€ не в ту сторону Ч поставьте -1.")]
    [SerializeField] private float rotationSign = 1f;

    [Header("Ќастройки")]
    [SerializeField] private float rotationSpeedDegPerSec = 90f;
    [SerializeField] private float maxWheelRotation = 90f;
    [SerializeField] private float headingChangeRate = 5f;

    private bool _isHeld;
    private float _wheelAngle;
    private Quaternion _initialLocalRotation;

    private void Awake()
    {
        if (wheelVisual != null)
            _initialLocalRotation = wheelVisual.localRotation;
    }

    public string GetInteractionText()
    {
        if (!_isHeld) return $"¬з€ть штурвал (угол {_wheelAngle:F0}∞)";
        return $"A/D Ч руль ({_wheelAngle:F0}∞)";
    }

    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public void OnInteractStart(GameObject interactor)
    {
        _isHeld = true;
        CursorManager.Instance?.SetCaptured(true);

        var pc = interactor.GetComponent<PlayerController>() ?? FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.CanMove = false;
    }

    public void OnInteractHold(GameObject interactor, float deltaTime)
    {
        if (!_isHeld) return;

        float input = 0f;
        if (Input.GetKey(KeyCode.A)) input -= 1f;
        if (Input.GetKey(KeyCode.D)) input += 1f;

        _wheelAngle = Mathf.Clamp(
            _wheelAngle + input * rotationSpeedDegPerSec * deltaTime,
            -maxWheelRotation, maxWheelRotation);

        UpdateVisual();
    }

    public void OnInteractEnd(GameObject interactor)
    {
        _isHeld = false;
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.CanMove = true;
    }

    private void Update()
    {
        // Ёффект рул€ действует посто€нно, пока штурвал отклонЄн.
        if (sub == null) sub = SubmarineController.Instance;
        if (sub == null || maxWheelRotation <= 0f) return;
        if (Mathf.Approximately(_wheelAngle, 0f)) return;

        float headingDelta = (_wheelAngle / maxWheelRotation) * headingChangeRate * Time.deltaTime;
        sub.SetTargetHeading(sub.HeadingDegrees + headingDelta);
    }

    private void UpdateVisual()
    {
        if (wheelVisual == null) return;

        float signed = _wheelAngle * rotationSign;

        Quaternion delta = rotationAxis switch
        {
            LocalRotationAxis.X => Quaternion.Euler(signed, 0f, 0f),
            LocalRotationAxis.Y => Quaternion.Euler(0f, signed, 0f),
            LocalRotationAxis.Z => Quaternion.Euler(0f, 0f, signed),
            _ => Quaternion.identity
        };

        // ¬ј∆Ќќ: _initialLocalRotation * delta Ч дельта примен€етс€ в локальной
        // системе самой модели, поэтому базовый поворот не тер€етс€.
        wheelVisual.localRotation = _initialLocalRotation * delta;
    }
}