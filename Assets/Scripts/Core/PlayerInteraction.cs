using UnityEngine;

/// <summary>
/// Raycast из камеры. Находит IInteractable в радиусе, показывает подсказку через TMP_Text в мире.
/// E — взаимодействовать.
/// </summary>
public class PlayerInteraction : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float interactRange = 3f;
    [SerializeField] private LayerMask interactableMask = ~0;
    [SerializeField] private TMPro.TextMeshProUGUI promptText;

    private IInteractable _current;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
    }

    private void Update()
    {
        if (playerCamera == null) return;

        // Если курсор отпущен — не показываем подсказки и не перехватываем E
        if (CursorManager.Instance != null && !CursorManager.Instance.IsCaptured)
        {
            ClearCurrent();
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactableMask,
                            QueryTriggerInteraction.Collide))
        {
            var interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable != _current)
            {
                _current?.OnHoverExit();
                _current = interactable;
                _current?.OnHoverEnter();
                UpdatePrompt();
            }

            if (_current != null && Input.GetKeyDown(KeyCode.E))
                _current.Interact(gameObject);
        }
        else
        {
            ClearCurrent();
        }
    }

    private void ClearCurrent()
    {
        if (_current == null) return;
        _current.OnHoverExit();
        _current = null;
        UpdatePrompt();
    }

    private void UpdatePrompt()
    {
        if (promptText == null) return;
        promptText.text = _current != null ? $"[E] {_current.GetInteractionText()}" : string.Empty;
    }
}