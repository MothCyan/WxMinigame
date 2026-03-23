using System.Collections;
using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YooAsset;
using DG.Tweening;
using TMPro;
using UnityEngine.Events;

public class MainPanel : MonoBehaviour
{
    public Button BtnTalent;
    public Button BtnStartGame;
    public Button BtnExitGame;
    public Button BtnStore;

    [Header("UI 显示")]
    public TextMeshProUGUI TextCoin;
    public TextMeshProUGUI TextStamina;
    public TextMeshProUGUI TextDiamond;

    [Header("动效")]
    public CanvasGroup canvasGroup;
    public float fadeInDuration = 0.9f;
    public float fadeOutDuration = 0.9f;

    [Header("局外等级")]
    public TextMeshProUGUI TextLevel;
    [Tooltip("经验进度条（ImageType=Filled，Fill Method=Horizontal）")]
    public Image ImageExpBar;

    // Start is called before the first frame update
    void Start()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        // 淡入动效
        canvasGroup.alpha = 0;
        DOTween.To(() => canvasGroup.alpha, x => canvasGroup.alpha = x, 1, fadeInDuration).SetUpdate(true);

        // 确保局外等级从存档加载（避免首次进入主界面时仍是默认值）
        if (OutGameProgression.Instance != null)
            OutGameProgression.Instance.Load();

        // 更新 UI
        UpdateUI();

        // 订阅事件
        CurrencyData.Instance.onCoinChanged.AddListener((value) => UpdateUI());
        CurrencyData.Instance.onStaminaChanged.AddListener((value) => UpdateUI());
        CurrencyData.Instance.onDiamondChanged.AddListener((value) => UpdateUI());

        BtnTalent.onClick.AddListener(() =>
        {
            UIManager.Instance.ShowPanel("TalentPanel");
        });
        BtnStartGame.onClick.AddListener(() =>
        {
            // 检查体力是否足够（进游戏消耗 10 点体力）
            if (CurrencyData.Instance.Stamina < 10)
            {
                Debug.LogWarning("[MainPanel] 体力不足，需要 10 点，当前 " + CurrencyData.Instance.Stamina);
                return;
            }
            // 扣除体力
            CurrencyData.Instance.AddStamina(-10);
            StartCoroutine(StartGame());
        });
        BtnExitGame.onClick.AddListener(() =>
        {
            Application.Quit();
        });
        BtnStore.onClick.AddListener(() =>
        {
            UIManager.Instance.ShowPanel("StorePanel");
        });
    }

    private void UpdateUI()
    {
        if (TextCoin != null)
            TextCoin.text = CurrencyData.Instance.Coin.ToString();
        if (TextStamina != null)
            TextStamina.text = CurrencyData.Instance.Stamina.ToString();
        if (TextDiamond != null)
            TextDiamond.text = CurrencyData.Instance.Diamond.ToString();

        if (OutGameProgression.Instance != null)
        {
            if (TextLevel != null)
                TextLevel.text = OutGameProgression.Instance.Level.ToString();

            if (ImageExpBar != null)
            {
                int need = OutGameProgression.Instance.ExpToNext;
                if (need <= 0)
                {
                    ImageExpBar.fillAmount = 1f;
                }
                else
                {
                    float t = Mathf.Clamp01(OutGameProgression.Instance.Exp / (float)need);
                    ImageExpBar.fillAmount = t;
                }
            }
        }
    }

    private void OnDestroy()
    {
        // 取消监听事件
        if (CurrencyData.Instance != null)
        {
            CurrencyData.Instance.onCoinChanged.RemoveListener((value) => UpdateUI());
            CurrencyData.Instance.onStaminaChanged.RemoveListener((value) => UpdateUI());
            CurrencyData.Instance.onDiamondChanged.RemoveListener((value) => UpdateUI());
        }
    }

    public IEnumerator StartGame()
    {
        // 淡出动效
        if (canvasGroup != null)
        {
            DOTween.To(() => canvasGroup.alpha, x => canvasGroup.alpha = x, 0, fadeOutDuration).SetUpdate(true);
            yield return new WaitForSecondsRealtime(fadeOutDuration);
        }

        SceneHandle handle2 = GameRoot.Instance.Package.LoadSceneAsync("GameScene", LoadSceneMode.Single);
        yield return handle2;
    }
}
