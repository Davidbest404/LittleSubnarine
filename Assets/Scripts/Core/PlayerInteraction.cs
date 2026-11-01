using UnityEngine;
using TMPro;

/// <summary>
/// Raycast из камеры, поиск IInteractable, обработка E с удержанием.
/// При нажатии E — OnInteractStart. Пока E зажат — OnInteractHold + подсказка обновляется.
/// При отпускании — OnInteractEnd.
/// Пока E зажат, объект фиксирован: игрок может отвести прицел, но взаимодействие
/// продолжается с тем же объектом до отпускания E.
/// </summary>
public class PlayerInteraction : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private TextMeshProUGUI promptText;

    [Header("Настройки")]
    [SerializeField] private float interactRange = 3f;
    [SerializeField] private LayerMask interactableMask = ~0;

    private IInteractable _current;
    private bool _isHolding;

    private void Update()
    {
        if (playerCamera == null) return;

        // Обработка удержания — независимо от того, куда смотрит игрок
        if (_isHolding)
        {
            if (_current != null)
            {
                _current.OnInteractHold(gameObject, Time.deltaTime);
                if (promptText != null) promptText.text = _current.GetInteractionText();
            }

            if (Input.GetKeyUp(KeyCode.E))
            {
                _current?.OnInteractEnd(gameObject);
                _isHolding = false;
            }
            return;
        }

        // Если курсор отпущен — очищаем подсказку, не ищем интерактив
        if (CursorManager.Instance != null && !CursorManager.Instance.IsCaptured)
        {
            ClearCurrent();
            return;
        }

        // Обычный поиск под прицелом
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        IInteractable found = null;
        if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactableMask))
            found = hit.collider.GetComponentInParent<IInteractable>();

        if (found != _current)
        {
            _current?.OnHoverExit();
            _current = found;
            _current?.OnHoverEnter();
            if (promptText != null)
                promptText.text = _current != null ? $"[E] {_current.GetInteractionText()}" : string.Empty;
        }

        // Нажатие E — старт взаимодействия
        if (_current != null && Input.GetKeyDown(KeyCode.E))
        {
            _current.OnInteractStart(gameObject);
            _isHolding = true;
            if (promptText != null) promptText.text = _current.GetInteractionText();
        }
    }

    private void ClearCurrent()
    {
        if (_current != null) _current.OnHoverExit();
        _current = null;
        if (promptText != null) promptText.text = string.Empty;
    }
}