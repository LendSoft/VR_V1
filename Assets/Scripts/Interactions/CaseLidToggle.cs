using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// One selection toggles the first-aid case lid; the lid is not held or dragged.
[RequireComponent(typeof(XRSimpleInteractable))]
[RequireComponent(typeof(HingeJoint))]
public class CaseLidToggle : MonoBehaviour
{
    public HingeJoint hinge;
    public float openAngle = 112f;
    public float springStrength = 80f;
    public float springDamping = 14f;

    bool isOpen;
    XRSimpleInteractable interactable;

    void Awake()
    {
        if (hinge == null) hinge = GetComponent<HingeJoint>();
        interactable = GetComponent<XRSimpleInteractable>();
        if (hinge == null) return;

        hinge.useMotor = false;
        hinge.useSpring = true;
        var limits = hinge.limits;
        limits.min = 0f;
        limits.max = openAngle;
        hinge.limits = limits;
        SetTarget(false);
    }

    void OnEnable()
    {
        if (interactable == null) interactable = GetComponent<XRSimpleInteractable>();
        if (interactable != null) interactable.selectEntered.AddListener(OnSelected);
    }

    void OnDisable()
    {
        if (interactable != null) interactable.selectEntered.RemoveListener(OnSelected);
    }

    void OnSelected(SelectEnterEventArgs _)
    {
        isOpen = !isOpen;
        SetTarget(isOpen);
    }

    void SetTarget(bool open)
    {
        if (hinge == null) return;
        var spring = hinge.spring;
        spring.spring = springStrength;
        spring.damper = springDamping;
        spring.targetPosition = open ? openAngle : 0f;
        hinge.spring = spring;
    }
}