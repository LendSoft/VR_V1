using UnityEngine;


// Идентификатор предмета нужен для проверки правильного места в аптечке.
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable))]
public class KitItem : MonoBehaviour
{
    public string itemId;
    [HideInInspector] public bool packed;
    public void LockInSlot(Transform slot)
    {
        packed = true;
        transform.SetParent(slot, true);
        transform.position = slot.position;
        transform.rotation = slot.rotation;
        var grab = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        grab.enabled = false;
        var body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }
}