using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

public class GameOverPanel : MonoBehaviour
{
    public Button BtnExit;

    [Header("结算显示(TextMeshPro)")]
    public TextMeshProUGUI TextCoin;
    public TextMeshProUGUI TextTalentPoints;
    public TextMeshProUGUI TextOutExp;
    public TextMeshProUGUI TextKillCount;  // 本局击杀数
    public TextMeshProUGUI TextCurrentLevel;  // 当前等级
    public TextMeshProUGUI TextCoinReward;  // 金币奖励动效（大字）

    [Header("结算提交")]
    [Tooltip("勾选后：打开结算面板时自动把本局累计提交到局外系统（加金币/加局外经验），再刷新显示")]
    public bool submitOnShow = true;

    [Header("动效")]
    public CanvasGroup canvasGroup;
    public float fadeInDuration = 1f;
    public float scaleDuration = 1.2f;
    public Vector3 startScale = new Vector3(0.5f, 0.5f, 1f);

    void Start()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        // 初始状态
        canvasGroup.alpha = 0;
        transform.localScale = startScale;

        // 淡入动效
        DOTween.To(() => canvasGroup.alpha, x => canvasGroup.alpha = x, 1, fadeInDuration).SetUpdate(true);

        // 放大动效
        transform.DOScale(Vector3.one, scaleDuration).SetUpdate(true);

        // 先刷新结算面板显示（显示本局临时数据）
        RefreshSettlementTexts();

        // 再提交入账（会 ResetRun 清零本局累计），避免面板显示被清零
        if (submitOnShow && CurrencyData.Instance != null)
        {
            CurrencyData.Instance.SubmitRunToOutGame(submitTalentPoints: true);
        }

        // 删除管理器
        if (PoolManager.Instance != null)
            PoolManager.Instance.DestroyInstance();
        if (UIManager.Instance != null)
            UIManager.Instance.DestroyInstance();

        BtnExit.onClick.AddListener(() =>
        {
            Time.timeScale = 1;
            GameRoot.Instance.Package.LoadSceneAsync("MainScene", LoadSceneMode.Single);
        });
    }

    private void RefreshSettlementTexts()
    {
        // UI 口径：显示“本局临时结算数据”。
        // 当前优先读 CurrencyData（新口径）；若为空则回退读 InGameRunData（旧口径）。

        int coinThisRun = 0;
        int outExpThisRun = 0;
        int tpThisRun = 0;
        int killCount = 0;

        if (CurrencyData.Instance != null)
        {
            coinThisRun = CurrencyData.Instance.CoinThisRun;
            outExpThisRun = CurrencyData.Instance.OutExpThisRun;
            tpThisRun = CurrencyData.Instance.TalentPointsThisRun;
        }
        else if (InGameRunData.Instance != null)
        {
            coinThisRun = InGameRunData.Instance.CoinThisRun;
            outExpThisRun = InGameRunData.Instance.OutExpThisRun;
            tpThisRun = InGameRunData.Instance.TalentPointsThisRun;
        }

        // 击杀数来自 InGameRunData
        if (InGameRunData.Instance != null)
            killCount = InGameRunData.Instance.KillCountThisRun;

        // 显示三项基本信息
        if (TextCoin != null) TextCoin.text = coinThisRun.ToString();
        if (TextOutExp != null) TextOutExp.text = outExpThisRun.ToString();
        if (TextTalentPoints != null) TextTalentPoints.text = tpThisRun.ToString();

        // 显示击杀数和当前等级
        if (TextKillCount != null) TextKillCount.text = killCount.ToString();
        if (TextCurrentLevel != null && OutGameProgression.Instance != null)
            TextCurrentLevel.text = OutGameProgression.Instance.Level.ToString();

        // 金币奖励动效：大字显示 +X 金币，然后渐隐
        if (TextCoinReward != null && coinThisRun > 0)
        {
            TextCoinReward.text = $"+{coinThisRun}";
            TextCoinReward.gameObject.SetActive(true);
            
            // 初始化：小尺寸 + 透明
            TextCoinReward.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
            CanvasGroup rewardCanvasGroup = TextCoinReward.GetComponent<CanvasGroup>();
            if (rewardCanvasGroup == null)
                rewardCanvasGroup = TextCoinReward.gameObject.AddComponent<CanvasGroup>();
            rewardCanvasGroup.alpha = 0;

            // 组合动效：放大 + 淡入
            TextCoinReward.transform.DOScale(Vector3.one, 0.5f).SetUpdate(true);
            DOTween.To(() => rewardCanvasGroup.alpha, x => rewardCanvasGroup.alpha = x, 1f, 0.5f).SetUpdate(true);

            // 1 秒后淡出
            DOTween.Sequence()
                .SetUpdate(true)
                .AppendInterval(1f)
                .Append(DOTween.To(() => rewardCanvasGroup.alpha, x => rewardCanvasGroup.alpha = x, 0f, 0.5f))
                .OnComplete(() => TextCoinReward.gameObject.SetActive(false));
        }
    }
}
