using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Punches the control's scale every time it is clicked (buttons, toggles, option cyclers).
/// Uses unscaled time, so it also works on the Pause menu.
/// </summary>
[RequireComponent(typeof(UnityEngine.UI.Selectable))]
public class ButtonPunch : MonoBehaviour, IPointerClickHandler, ISubmitHandler
{
    [SerializeField] private float strength = 0.15f;
    [SerializeField] private float duration = 0.25f;
    [SerializeField] private int vibrato = 8;
    [SerializeField] private float elasticity = 0.8f;

    private UnityEngine.UI.Selectable selectable;

    private void Awake()
    {
        selectable = GetComponent<UnityEngine.UI.Selectable>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && selectable.IsInteractable()) Punch();
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (selectable.IsInteractable()) Punch();
    }

    private void OnDestroy()
    {
        transform.DOKill();
    }

    public void Punch()
    {
        // Finish any running punch first, so mashing the button never makes it drift in size.
        transform.DOKill(true);
        transform.DOPunchScale(Vector3.one * strength, duration, vibrato, elasticity).SetUpdate(true);
    }
}
