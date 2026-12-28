using UnityEngine;

// Триггер принимает только нужный предмет и только когда его отпустили.
[RequireComponent(typeof(Collider))]
public class PackingSlot : MonoBehaviour
{
    public string requiredItemId;
    public PackingController controller;
    bool complete;
    void OnTriggerEnter(Collider other) => TryPack(other);
    void OnTriggerStay(Collider other) => TryPack(other);
    void TryPack(Collider other)
    {
        if (complete) return;
        var item = other.GetComponentInParent<KitItem>();
        if (item == null || item.packed || item.itemId != requiredItemId) return;
        var grab = item.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        if (grab != null && grab.isSelected) return;
        item.LockInSlot(transform);
        complete = true;
        if (controller != null) controller.ItemPacked(requiredItemId);
    }
}