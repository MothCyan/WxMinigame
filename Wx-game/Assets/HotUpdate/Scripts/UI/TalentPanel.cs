using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;
using DG.Tweening;

public class TalentPanel : MonoBehaviour
{
    [Header("UI 显示")]
    public TextMeshProUGUI TextTalentPoints;
    public Button BtnClose;

    [Header("动画")]
    public float AnimDuration = 0.25f;
    public float AnimOffsetY = 600f;

    private CanvasGroup _cg;
    private RectTransform _rt;
    private Vector2 _anchoredPos;
    private Tweener _moveTween;
    private Tweener _fadeTween;

    void Awake()
    {
        _rt = transform as RectTransform;
        _cg = GetComponent<CanvasGroup>();
        if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();

        if (_rt != null) _anchoredPos = _rt.anchoredPosition;
    }

    void OnEnable()
    {
        PlayOpenAnim();
    }

    void Start()
    {
        if (BtnClose != null)
        {
            BtnClose.onClick.AddListener(PlayCloseAndRemove);
        }

        UpdateUI();

        // 订阅事件
        if (CurrencyData.Instance != null)
        {
            CurrencyData.Instance.onTalentPointsChanged.AddListener((value) => UpdateUI());
        }
    }

    private void OnDisable()
    {
        KillTweens();
    }

    private void KillTweens()
    {
        _moveTween?.Kill();
        _fadeTween?.Kill();
        _moveTween = null;
        _fadeTween = null;
    }

    private void PlayOpenAnim()
    {
        if (_rt == null) return;

        KillTweens();

        _cg.alpha = 0f;
        _rt.anchoredPosition = _anchoredPos - new Vector2(0f, AnimOffsetY);

        _fadeTween = DOTween.To(() => _cg.alpha, x => _cg.alpha = x, 1f, AnimDuration).SetUpdate(true);
        _moveTween = DOTween.To(() => _rt.anchoredPosition, x => _rt.anchoredPosition = x, _anchoredPos, AnimDuration)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true);
    }

    private void PlayCloseAndRemove()
    {
        if (_rt == null)
        {
            UIManager.Instance.RemovePanel("TalentPanel");
            return;
        }

        KillTweens();

        // 向下滑出 + 淡出
        _fadeTween = DOTween.To(() => _cg.alpha, x => _cg.alpha = x, 0f, AnimDuration).SetUpdate(true);
        _moveTween = DOTween.To(() => _rt.anchoredPosition, x => _rt.anchoredPosition = x, _anchoredPos - new Vector2(0f, AnimOffsetY), AnimDuration)
            .SetEase(Ease.InCubic)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                UIManager.Instance.RemovePanel("TalentPanel");
            });
    }

    private void UpdateUI()
    {
        if (TextTalentPoints != null && CurrencyData.Instance != null)
            TextTalentPoints.text = $"{CurrencyData.Instance.TalentPoints}";
    }

    private void OnDestroy()
    {
        // 取消监听事件
        if (CurrencyData.Instance != null)
        {
            CurrencyData.Instance.onTalentPointsChanged.RemoveListener((value) => UpdateUI());
        }
    }
}
