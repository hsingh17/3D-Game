using UnityEngine;

public interface IInteractable
{
    bool IsInteractable { get; set; }
    InteractableData InteractableData { get; }

    void Interact(GameObject interactor);
}
