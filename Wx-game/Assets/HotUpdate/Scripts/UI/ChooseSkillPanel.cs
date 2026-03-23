using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class ChooseSkillPanel : MonoBehaviour
{
    public List<SkillOption> skillOptions = new List<SkillOption>(3);

    [Header("刷新")]
    public UnityEngine.UI.Button btnRefresh;
    [Tooltip("刷新按钮点击后是否立即隐藏/失活")]
    public bool disableRefreshAfterClick = true;
    [Tooltip("刷新动效时长")]
    public float refreshDuration = 0.35f;
    public Ease refreshEase = Ease.InOutSine;

    private List<SkillData> _currentSkills;

    [Header("DOTween 动效")]
    public float enterDuration = 0.8f;
    public float exitDuration = 0.6f;
    public float enterStagger = 0.18f;
    public Ease enterEase = Ease.OutBack;
    public Ease exitEase = Ease.InBack;

    private bool _closing;
    private bool _refreshing;

    void Start()
    {
        if (btnRefresh != null)
        {
            btnRefresh.onClick.RemoveAllListeners();
            btnRefresh.onClick.AddListener(() =>
            {
                if (_closing || _refreshing) return;
                StartCoroutine(RefreshOnce());
            });
        }

        ExtractAndBindSkills();
        PlayEnterAnim();
    }

    private void ExtractAndBindSkills()
    {
        _currentSkills = SkillManager.Instance.RandomExtractSkills(3);

        for (int i = 0; i < skillOptions.Count; i++)
        {
            if (skillOptions[i] == null) continue;

            skillOptions[i].skillData = _currentSkills[i];
            skillOptions[i].Init();

            int idx = i; // 避免闭包问题
            skillOptions[i].BtnSkill.onClick.RemoveAllListeners();
            skillOptions[i].BtnSkill.onClick.AddListener(() =>
            {
                if (_closing || _refreshing) return;
                _closing = true;
                PlayExitAnimAndClose(idx);
                SkillManager.Instance.EnableSkill(_currentSkills[idx]);
            });
        }
    }

    private IEnumerator RefreshOnce()
    {
        _refreshing = true;

        if (btnRefresh != null && disableRefreshAfterClick)
            btnRefresh.interactable = false;

        // 刷新动效：先整体缩小/淡出一点，再重新抽取并弹回
        Sequence seq = DOTween.Sequence().SetUpdate(true);
        for (int i = 0; i < skillOptions.Count; i++)
        {
            var opt = skillOptions[i];
            if (opt == null) continue;
            var t = opt.transform;
            DOTween.Kill(t);

            seq.Join(t.DOScale(0.92f, refreshDuration).SetEase(refreshEase));
        }

        bool done = false;
        seq.OnComplete(() => done = true);
        while (!done) yield return null;

        ExtractAndBindSkills();

        Sequence seq2 = DOTween.Sequence().SetUpdate(true);
        for (int i = 0; i < skillOptions.Count; i++)
        {
            var opt = skillOptions[i];
            if (opt == null) continue;
            var t = opt.transform;
            DOTween.Kill(t);

            seq2.Join(t.DOScale(1f, refreshDuration).SetEase(enterEase));
        }

        done = false;
        seq2.OnComplete(() => done = true);
        while (!done) yield return null;

        _refreshing = false;
    }

    private void PlayEnterAnim()
    {
        // 进入动效：从 0.85 缩放到 1，并带一点上移
        for (int i = 0; i < skillOptions.Count; i++)
        {
            var opt = skillOptions[i];
            if (opt == null) continue;

            var t = opt.transform;
            DOTween.Kill(t);

            Vector3 endPos = t.localPosition;
            t.localScale = Vector3.one * 0.85f;
            t.localPosition = endPos + new Vector3(0f, -30f, 0f);

            Sequence seq = DOTween.Sequence().SetUpdate(true);
            seq.AppendInterval(i * enterStagger);
            seq.Append(t.DOLocalMoveY(endPos.y, enterDuration).SetEase(enterEase));
            seq.Join(t.DOScale(1f, enterDuration).SetEase(enterEase));
        }
    }

    private void PlayExitAnimAndClose(int selectedIndex)
    {
        // 退出动效：选中的放大淡出，其余缩小淡出；全部结束后再恢复 timeScale 并关面板
        Sequence all = DOTween.Sequence().SetUpdate(true);

        for (int i = 0; i < skillOptions.Count; i++)
        {
            var opt = skillOptions[i];
            if (opt == null) continue;

            var t = opt.transform;
            DOTween.Kill(t);

            float scale = (i == selectedIndex) ? 1.08f : 0.9f;
            float moveY = (i == selectedIndex) ? 20f : -10f;

            all.Join(t.DOScale(scale, exitDuration).SetEase(exitEase));
            all.Join(t.DOLocalMoveY(t.localPosition.y + moveY, exitDuration).SetEase(exitEase));
        }

        all.OnComplete(() =>
        {
            UIManager.Instance.RemovePanel("ChooseSkillPanel");
            Time.timeScale = 1f; // 动效结束才恢复
            _closing = false;
        });
    }
}
