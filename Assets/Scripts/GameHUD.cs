using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// Greybox HUD: health, wave and score, a wave banner and the end message.
/// </summary>
public class GameHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private CanvasGroup bannerGroup;
    [SerializeField] private TMP_Text bannerText;
    [SerializeField] private CanvasGroup endGroup;
    [SerializeField] private TMP_Text endTitleText;
    [SerializeField] private TMP_Text endHintText;

    private Sequence bannerSequence;

    public void Configure(TMP_Text health, TMP_Text wave, TMP_Text score, CanvasGroup banner, TMP_Text bannerLabel,
        CanvasGroup end, TMP_Text endTitle, TMP_Text endHint)
    {
        healthText = health;
        waveText = wave;
        scoreText = score;
        bannerGroup = banner;
        bannerText = bannerLabel;
        endGroup = end;
        endTitleText = endTitle;
        endHintText = endHint;
    }

    private void Awake()
    {
        bannerGroup.alpha = 0f;
        endGroup.alpha = 0f;
    }

    public void SetHealth(int health)
    {
        healthText.text = $"HEALTH {Mathf.Max(0, health)}";
        Punch(healthText.transform);
    }

    public void SetWave(int wave, int totalWaves)
    {
        waveText.text = $"WAVE {wave}/{totalWaves}";
    }

    public void SetScore(int score)
    {
        scoreText.text = $"SCORE {score}";
        Punch(scoreText.transform);
    }

    public void ShowBanner(string text)
    {
        bannerText.text = text;
        bannerSequence?.Kill();
        bannerGroup.alpha = 0f;
        bannerSequence = DOTween.Sequence()
            .Append(bannerGroup.DOFade(1f, 0.3f))
            .AppendInterval(1f)
            .Append(bannerGroup.DOFade(0f, 0.4f));
    }

    public void ShowEnd(string title, int score)
    {
        bannerSequence?.Kill();
        bannerGroup.alpha = 0f;
        endTitleText.text = title;
        endHintText.text = $"SCORE {score}\nR  RESTART      ESC  MAIN MENU";
        endGroup.DOFade(1f, 0.5f);
    }

    private static void Punch(Transform target)
    {
        target.DOKill(true);
        target.DOPunchScale(Vector3.one * 0.25f, 0.25f, 6, 0.6f);
    }

    private void OnDestroy()
    {
        bannerSequence?.Kill();
        if (endGroup != null) endGroup.DOKill();
    }
}
