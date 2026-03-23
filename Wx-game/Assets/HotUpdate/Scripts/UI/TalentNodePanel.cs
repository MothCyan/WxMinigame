using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using DG.Tweening.Core;
using DG.Tweening.Plugins.Options;

public class TalentNodePanel : MonoBehaviour
{
    public TalentNode currentNode;
    public TextMeshProUGUI TextDescription;
    public TextMeshProUGUI TextCost;
    public Button BtnEnable;
    public Button BtnClose;

    [Header("动画")]
    public float AnimDuration = 0.25f;
    public float AnimOffsetX = 600f;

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

        // 避免预制体忘拖引用
        if (BtnClose == null)
            BtnClose = transform.Find("BtnClose")?.GetComponent<Button>();
    }

    void OnEnable()
    {
        BindClose();
        PlayOpenAnim();
    }

    private void OnDisable()
    {
        UnbindClose();
        KillTweens();
    }

    private void BindClose()
    {
        if (BtnClose == null) return;
        BtnClose.onClick.RemoveListener(PlayCloseAndRemove);
        BtnClose.onClick.AddListener(PlayCloseAndRemove);
    }

    private void UnbindClose()
    {
        if (BtnClose == null) return;
        BtnClose.onClick.RemoveListener(PlayCloseAndRemove);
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
        _rt.anchoredPosition = _anchoredPos + new Vector2(AnimOffsetX, 0f);

        _fadeTween = DOTween.To(() => _cg.alpha, x => _cg.alpha = x, 1f, AnimDuration).SetUpdate(true);
        _moveTween = DOTween.To(() => _rt.anchoredPosition, x => _rt.anchoredPosition = x, _anchoredPos, AnimDuration)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true);
    }

    private void PlayCloseAndRemove()
    {
        if (_rt == null)
        {
            UIManager.Instance.RemovePanel("TalentNodePanel");
            return;
        }

        KillTweens();

        _fadeTween = DOTween.To(() => _cg.alpha, x => _cg.alpha = x, 0f, AnimDuration).SetUpdate(true);
        _moveTween = DOTween.To(() => _rt.anchoredPosition, x => _rt.anchoredPosition = x, _anchoredPos + new Vector2(AnimOffsetX, 0f), AnimDuration)
            .SetEase(Ease.InCubic)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                UIManager.Instance.RemovePanel("TalentNodePanel");
            });
    }

    public void UpdatePanel()
    {
        if (currentNode == null) return;

        if (TextDescription != null)
            TextDescription.text = currentNode.talentData != null ? currentNode.talentData.description : string.Empty;

        if (TextCost != null)
            TextCost.text = $"Cost: {currentNode.cost}";

        if (BtnEnable != null)
        {
            BtnEnable.onClick.RemoveAllListeners();
            BtnEnable.onClick.AddListener(() =>
            {
                currentNode.EnableEffect();
                RefreshEnableButtonState();
            });
        }

        RefreshEnableButtonState();
        BindClose();
    }

    private void RefreshEnableButtonState()
    {
        if (BtnEnable == null || currentNode == null) return;

        bool enabled = currentNode.IsEnabled;
        bool unlocked = currentNode.CanEnable;

        // 未解锁 或 已启用 -> 直接不可点
        if (!unlocked || enabled)
        {
            BtnEnable.interactable = false;
            return;
        }

        // 天赋点不足 -> 不可点
        if (CurrencyData.Instance == null)
        {
            BtnEnable.interactable = false;
            return;
        }

        BtnEnable.interactable = CurrencyData.Instance.TalentPoints >= currentNode.cost;
    }
}
