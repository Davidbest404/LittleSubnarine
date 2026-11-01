using UnityEngine;

/// <summary>
/// ¬сЄ, с чем игрок может взаимодействовать по E.
/// OnInteractStart Ч при нажатии E.
/// OnInteractHold Ч пока E удерживаетс€ (вызываетс€ каждый кадр).
/// OnInteractEnd Ч при отпускании E.
///  нопки используют только OnInteractStart. –ычаги/штурвалы Ч все три.
/// </summary>
public interface IInteractable
{
    string GetInteractionText();
    void OnHoverEnter();
    void OnHoverExit();

    void OnInteractStart(GameObject interactor);
    void OnInteractHold(GameObject interactor, float deltaTime) { }
    void OnInteractEnd(GameObject interactor) { }
}