using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Физическая кнопка. Реагирует только на нажатие E (одноразово).
/// Удержание E не имеет эффекта.
/// </summary>
public class PhysicalButton : MonoBehaviour, IInteractable
{
    [SerializeField] private string buttonLabel = "Кнопка";
    [SerializeField] private UnityEvent onPressed;
    [SerializeField] private float pressCooldown = 0.5f;

    private float _lastPress = -100f;

    public string GetInteractionText() => buttonLabel;
    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public void OnInteractStart(GameObject interactor)
    {
        if (Time.unscaledTime - _lastPress < pressCooldown) return;
        _lastPress = Time.unscaledTime;
        onPressed?.Invoke();
    }
}