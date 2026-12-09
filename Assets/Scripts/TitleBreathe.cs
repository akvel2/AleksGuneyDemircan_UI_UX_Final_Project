using DG.Tweening;
using UnityEngine;

/// <summary>
/// Slowly scales the object up and down forever, like breathing.
/// </summary>
public class TitleBreathe : MonoBehaviour
{
    [SerializeField] private float scaleTo = 1.04f;
    [SerializeField] private float duration = 2.4f;

    private Vector3 baseScale;
    private Tween breathTween;

    private void Awake()
    {
        baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        transform.localScale = baseScale;
        breathTween = transform.DOScale(baseScale * scaleTo, duration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true);
    }

    private void OnDisable()
    {
        breathTween?.Kill();
        transform.localScale = baseScale;
    }
}
