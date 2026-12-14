using DG.Tweening;
using UnityEngine;

/// <summary>
/// Starts the screen black and fades it in when the scene opens.
/// </summary>
public class ScreenFader : MonoBehaviour
{
    [SerializeField] private UnityEngine.UI.Image overlay;
    [SerializeField] private float fadeInDuration = 0.9f;

    public void Configure(UnityEngine.UI.Image overlayImage)
    {
        overlay = overlayImage;
    }

    private void Start()
    {
        if (overlay == null) return;

        Time.timeScale = 1f; // coming back from a paused game must not freeze the fade

        overlay.gameObject.SetActive(true);
        overlay.raycastTarget = true; // block clicks until the menu is visible
        Color black = Color.black;
        overlay.color = black;
        overlay.DOFade(0f, fadeInDuration)
            .SetEase(Ease.OutSine)
            .OnComplete(() => overlay.gameObject.SetActive(false));
    }

    private void OnDestroy()
    {
        if (overlay != null) overlay.DOKill();
    }
}
