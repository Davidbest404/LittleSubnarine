using UnityEngine;

/// <summary>
/// Штурвал. E — взять/отпустить. Пока взят:
/// движение мыши влево/вправо крутит штурвал и меняет курс.
/// ESC тоже отпускает.
/// </summary>
public class PhysicalWheel : MonoBehaviour, IInteractable
{
    [SerializeField] private Transform wheelVisual;
    [SerializeField] private float degreesPerMouseUnit = 30f;
    [SerializeField] private float maxWheelRotation = 360f;
    [SerializeField] private float headingChangeRate = 5f;

    private bool _isHeld;
    private float _wheelAngle;

    public string GetInteractionText() => _isHeld ? "Отпустить штурвал" : "Взять штурвал";
    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public void Interact(GameObject interactor)
    {
        _isHeld = !_isHeld;
        if (!_isHeld) ReturnWheelToCenter();
    }

    private void Update()
    {
        if (!_isHeld)
        {
            if (wheelVisual != null && Mathf.Abs(_wheelAngle) > 0.5f)
            {
                _wheelAngle = Mathf.MoveTowards(_wheelAngle, 0f, 120f * Time.deltaTime);
                wheelVisual.localRotation = Quaternion.Euler(0f, 0f, -_wheelAngle);
                ApplyHeading(Time.deltaTime);
            }
            return;
        }

        // Отпускаем на ESC
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            _isHeld = false;
            ReturnWheelToCenter();
            return;
        }

        float mouseX = Input.GetAxis("Mouse X") * degreesPerMouseUnit * Time.deltaTime;
        _wheelAngle = Mathf.Clamp(_wheelAngle + mouseX, -maxWheelRotation, maxWheelRotation);

        if (wheelVisual != null)
            wheelVisual.localRotation = Quaternion.Euler(0f, 0f, -_wheelAngle);

        ApplyHeading(Time.deltaTime);
    }

    private void ApplyHeading(float dt)
    {
        float headingDelta = (_wheelAngle / maxWheelRotation) * headingChangeRate * dt * 60f;
        var sub = SubmarineController.Instance;
        if (sub != null)
            sub.SetTargetHeading(sub.HeadingDegrees + headingDelta);
    }

    private void ReturnWheelToCenter()
    {
        _wheelAngle = 0f;
    }
}