using DG.Tweening;
using UnityEngine;

/// <summary>
/// Punches the button's scale every time it is clicked.
/// Uses unscaled time, so it also works on the Pause menu.
/// </summary>
[RequireComponent(typeof(UnityEngine.UI.Button))]
public class ButtonPunch : MonoBehaviour
{
    [SerializeField] private float strength = 0.15f;
    [SerializeField] private float duration = 0.25f;
    [SerializeField] private int vibrato = 8;
    [SerializeField] private float elasticity = 0.8f;

    private UnityEngine.UI.Button button;

    private void Awake()
    {
        button = GetComponent<UnityEngine.UI.Button>();
        button.onClick.AddListener(Punch);
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(Punch);
        }
        transform.DOKill();
    }

    public void Punch()
    {
        // Finish any running punch first, so mashing the button never makes it drift in size.
        transform.DOKill(true);
        transform.DOPunchScale(Vector3.one * strength, duration, vibrato, elasticity).SetUpdate(true);
    }
}
