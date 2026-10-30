using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// ‘изическа€ кнопка. E Ч нажать, вызывает UnityEvent.
/// </summary>
public class PhysicalButton : MonoBehaviour, IInteractable
{
    [SerializeField] private string label = " нопка";
    [SerializeField] private UnityEvent onPressed;
    [SerializeField] private float cooldown = 0.5f;

    private float _lastPress = -999f;

    public string GetInteractionText() => label;
    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public void Interact(GameObject interactor)
    {
        if (Time.time - _lastPress < cooldown) return;
        _lastPress = Time.time;
        Debug.Log($"[Button] {label} нажата.");
        onPressed?.Invoke();
    }
}