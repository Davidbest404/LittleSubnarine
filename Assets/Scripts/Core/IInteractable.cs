using UnityEngine;

public interface IInteractable
{
    string GetInteractionText();
    void OnHoverEnter();
    void OnHoverExit();
    void Interact(GameObject interactor);
}