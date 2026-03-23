using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// 商店面板：负责关闭 + 把 StoreItemData 注入到 StoreItemView。
/// 购买逻辑在 StoreItemView 内部处理。
/// </summary>
public class StorePanel : MonoBehaviour
{
    [Header("商品数据（在 Inspector 里拖 StoreItemData 资产进来）")]
    public List<StoreItemData> items = new List<StoreItemData>();

    [Header("要注入的格子（不填则自动从子节点 GetComponentsInChildren 获取）")]
    public List<StoreItemView> views = new List<StoreItemView>();

    [Header("UI")]
    public Button btnClose;

    [Header("动画")]
    public float AnimDuration = 0.25f;
    public float AnimOffsetY = 600f;

    private CanvasGroup _cg;
    private RectTransform _rt;
    private Vector2 _anchoredPos;
    private Tweener _moveTween;
    private Tweener _fadeTween;

    private void Awake()
    {
        _rt = transform as RectTransform;
        _cg = GetComponent<CanvasGroup>();
        if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();

        if (_rt != null) _anchoredPos = _rt.anchoredPosition;
    }

    private void OnEnable()
    {
        PlayOpenAnim();
        Inject();
    }

    private void Start()
    {
        if (btnClose != null)
        {
            btnClose.onClick.RemoveAllListeners();
            btnClose.onClick.AddListener(PlayCloseAndRemove);
        }

        // 兜底：有些情况下 OnEnable 时引用还没准备好
        Inject();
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
            UIManager.Instance.RemovePanel("StorePanel");
            return;
        }

        KillTweens();

        _fadeTween = DOTween.To(() => _cg.alpha, x => _cg.alpha = x, 0f, AnimDuration).SetUpdate(true);
        _moveTween = DOTween.To(() => _rt.anchoredPosition, x => _rt.anchoredPosition = x, _anchoredPos - new Vector2(0f, AnimOffsetY), AnimDuration)
            .SetEase(Ease.InCubic)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                UIManager.Instance.RemovePanel("StorePanel");
            });
    }

    private void Inject()
    {
        if (items == null || items.Count == 0)
        {
            Debug.LogWarning("[StorePanel] items 为空，无法注入 StoreItemData。");
            return;
        }

        if (views == null) views = new List<StoreItemView>();
        if (views.Count == 0)
        {
            views.AddRange(GetComponentsInChildren<StoreItemView>(true));
        }

        if (views.Count == 0)
        {
            Debug.LogWarning("[StorePanel] 未找到 StoreItemView，无法注入数据。");
            return;
        }

        int count = Mathf.Min(items.Count, views.Count);
        for (int i = 0; i < count; i++)
        {
            if (views[i] == null) continue;
            views[i].Bind(items[i]);
        }

        // 如果 view 比 item 多，把多的置灰/禁用
        for (int i = count; i < views.Count; i++)
        {
            if (views[i] != null)
                views[i].Bind(null);
        }
    }
}
