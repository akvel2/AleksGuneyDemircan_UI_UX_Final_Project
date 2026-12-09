using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Keeps a button's label in step with its sprite states:
/// recolours it on hover and nudges it down-right when pressed,
/// matching the pressed sprite, which loses its shadow and shifts.
/// </summary>
[RequireComponent(typeof(UnityEngine.UI.Button))]
public class ButtonLabelStates : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private Color normalColor = new Color32(0xED, 0xE2, 0xC8, 0xFF);
    [SerializeField] private Color hoverColor = new Color32(0x23, 0x1A, 0x16, 0xFF);
    [SerializeField] private Vector2 pressedOffset = new Vector2(8f, -8f);
    [SerializeField, Range(0f, 1f)] private float disabledAlpha = 0.4f;

    private UnityEngine.UI.Button button;
    private Vector2 baseLabelPosition;
    private bool hovered;
    private bool pressed;

    public void Configure(TMP_Text labelText, Color normal, Color hover)
    {
        label = labelText;
        normalColor = normal;
        hoverColor = hover;
    }

    private void Awake()
    {
        button = GetComponent<UnityEngine.UI.Button>();
        if (label != null)
        {
            baseLabelPosition = label.rectTransform.anchoredPosition;
        }
    }

    private void OnEnable()
    {
        hovered = false;
        pressed = false;
        Refresh();
    }

    public void OnPointerEnter(PointerEventData eventData) { hovered = true; Refresh(); }
    public void OnPointerExit(PointerEventData eventData) { hovered = false; pressed = false; Refresh(); }
    public void OnPointerDown(PointerEventData eventData) { pressed = true; Refresh(); }
    public void OnPointerUp(PointerEventData eventData) { pressed = false; Refresh(); }

    private void Refresh()
    {
        if (label == null)
        {
            return;
        }

        bool interactable = button == null || button.IsInteractable();
        Color colour = normalColor;
        if (!interactable)
        {
            colour.a *= disabledAlpha;
        }
        else if (hovered && !pressed)
        {
            colour = hoverColor;
        }

        label.color = colour;
        label.rectTransform.anchoredPosition = baseLabelPosition + (interactable && pressed ? pressedOffset : Vector2.zero);
    }
}
