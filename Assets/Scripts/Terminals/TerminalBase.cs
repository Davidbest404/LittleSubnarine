using UnityEngine;

/// <summary>
/// Базовый класс терминалов. Открывает/закрывает World Space Canvas,
/// блокирует движение игрока, управляет курсором.
/// Открытие/закрытие — по E.
/// </summary>
public abstract class TerminalBase : MonoBehaviour, IInteractable
{
    [SerializeField] protected Canvas worldCanvas;
    [SerializeField] protected string terminalName = "Терминал";

    protected bool IsOpen { get; private set; }

    public string GetInteractionText() => IsOpen ? "Закрыть" : "Открыть";
    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public void Interact(GameObject interactor)
    {
        if (IsOpen) Close();
        else Open(interactor);
    }

    protected virtual void Open(GameObject interactor)
    {
        if (IsOpen) return;
        IsOpen = true;

        if (worldCanvas != null) worldCanvas.gameObject.SetActive(true);

        var pc = interactor.GetComponent<PlayerController>();
        if (pc == null) pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.CanMove = false;

        CursorManager.Instance?.SetCaptured(false);

        OnOpened();
    }

    public virtual void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;

        if (worldCanvas != null) worldCanvas.gameObject.SetActive(false);

        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.CanMove = true;

        CursorManager.Instance?.SetCaptured(true);

        OnClosed();
    }

    protected abstract void OnOpened();
    protected abstract void OnClosed();

    protected virtual void Awake()
    {
        if (worldCanvas != null) worldCanvas.gameObject.SetActive(false);
    }
}