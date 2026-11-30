using UnityEngine;

[CreateAssetMenu(fileName = "InteractableData", menuName = "Scriptable Objects/Interactable")]
public class InteractableData : ScriptableObject
{
    public string Name;

    [SerializeField]
    private string interactPromptText;

    public virtual string InteractPromptText => interactPromptText;
}
