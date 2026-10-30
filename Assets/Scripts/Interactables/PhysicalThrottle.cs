using UnityEngine;

/// <summary>
/// Рычаг с N позициями. E — следующая позиция (по кругу).
/// Визуал: дочерний объект leverHandle вращается по оси X.
/// Вызывает SubmarineController.SetTargetSpeed.
/// </summary>
public class PhysicalThrottle : MonoBehaviour, IInteractable
{
    public enum ThrottleMode { Speed, Depth }

    [Header("Что управляет")]
    [SerializeField] private ThrottleMode mode = ThrottleMode.Speed;
    [SerializeField] private string label = "Рычаг хода";

    [Header("Позиции")]
    [SerializeField] private int positions = 5;
    [Tooltip("Для режима Speed — максимальная скорость в узлах.")]
    [SerializeField] private float maxSpeedKnots = 12f;
    [Tooltip("Для режима Depth — максимальная глубина в метрах.")]
    [SerializeField] private float maxDepthMeters = 200f;

    [Header("Визуал")]
    [SerializeField] private Transform leverHandle;
    [SerializeField] private float leverAngleRange = 90f;

    private int _currentPos;

    public string GetInteractionText() => $"{label}: {_currentPos}/{positions - 1}";

    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public void Interact(GameObject interactor)
    {
        _currentPos = (_currentPos + 1) % positions;
        Apply();
    }

    private void Apply()
    {
        float t = (float)_currentPos / (positions - 1);
        var sub = SubmarineController.Instance;
        if (sub != null)
        {
            if (mode == ThrottleMode.Speed) sub.SetTargetSpeed(t * maxSpeedKnots);
            else sub.SetTargetDepth(t * maxDepthMeters);
        }
        if (leverHandle != null)
        {
            float angle = Mathf.Lerp(-leverAngleRange * 0.5f, leverAngleRange * 0.5f, t);
            leverHandle.localRotation = Quaternion.Euler(angle, 0f, 0f);
        }
    }

    public void DebugSetPosition(int pos)
    {
        _currentPos = Mathf.Clamp(pos, 0, positions - 1);
        Apply();
    }
}