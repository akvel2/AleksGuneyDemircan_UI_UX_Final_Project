using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Plays a sound, at a slightly random pitch, when the control is clicked.
/// </summary>
[RequireComponent(typeof(UnityEngine.UI.Selectable))]
public class ButtonSound : MonoBehaviour, IPointerClickHandler, ISubmitHandler
{
    [SerializeField] private AudioClip clickClip;
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;
    [Tooltip("Each click picks a random pitch between these two values.")]
    [SerializeField] private Vector2 pitchRange = new Vector2(0.85f, 1.15f);

    private UnityEngine.UI.Selectable selectable;

    public void Configure(AudioClip clip)
    {
        clickClip = clip;
    }

    private void Awake()
    {
        selectable = GetComponent<UnityEngine.UI.Selectable>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && selectable.IsInteractable()) Play();
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (selectable.IsInteractable()) Play();
    }

    private void Play()
    {
        UIAudio.PlaySfx(clickClip, volume, Random.Range(pitchRange.x, pitchRange.y));
    }
}
