using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class CurrencyData : BaseSingleton<CurrencyData>
{
    public int Coin = 0;
    public int Diamond = 0;
    public int Stamina = 0;
    public int Exp = 0; // 局外经验（与局内 PlayerExp 区分）
    public int TalentPoints = 0; // 天赋点

    private const string PrefCoin = "Currency_Coin";
    private const string PrefDiamond = "Currency_Diamond";
    private const string PrefStamina = "Currency_Stamina";
    private const string PrefTalentPoints = "Currency_TalentPoints";
    private const string PrefLastTime = "Currency_LastTime";

    public int MaxStamina = 100; // 体力上限
    public float StaminaRecoveryRate = 1f / 60f; // 每秒恢复 1/60 点体力（每分钟 1 点）

    // 事件
    public UnityEvent<int> onCoinChanged = new UnityEvent<int>();
    public UnityEvent<int> onStaminaChanged = new UnityEvent<int>();
    public UnityEvent<int> onDiamondChanged = new UnityEvent<int>();
    public UnityEvent<int> onTalentPointsChanged = new UnityEvent<int>();

    // BaseSingleton<T>.Awake() 不可重写，这里用 Start 做首次加载
    private void Start()
    {
        Load();
        RecoverStaminaOffline();
    }

    /// <summary>
    /// 应用退出时调用，保存离线时间戳
    /// </summary>
    private void OnApplicationQuit()
    {
        SaveLastTime();
    }

    public void Load()
    {
        Coin = PlayerPrefs.GetInt(PrefCoin, Coin);
        Diamond = PlayerPrefs.GetInt(PrefDiamond, Diamond);
        Stamina = PlayerPrefs.GetInt(PrefStamina, Stamina);
        TalentPoints = PlayerPrefs.GetInt(PrefTalentPoints, TalentPoints);
    }

    public void Save()
    {
        PlayerPrefs.SetInt(PrefCoin, Coin);
        PlayerPrefs.SetInt(PrefDiamond, Diamond);
        PlayerPrefs.SetInt(PrefStamina, Stamina);
        PlayerPrefs.SetInt(PrefTalentPoints, TalentPoints);
        PlayerPrefs.Save();
    }

    private void SaveLastTime()
    {
        PlayerPrefs.SetString(PrefLastTime, System.DateTime.Now.ToString());
        PlayerPrefs.Save();
    }

    private void RecoverStaminaOffline()
    {
        string lastTimeStr = PlayerPrefs.GetString(PrefLastTime, "");
        if (!string.IsNullOrEmpty(lastTimeStr))
        {
            if (System.DateTime.TryParse(lastTimeStr, out System.DateTime lastTime))
            {
                System.TimeSpan offlineTime = System.DateTime.Now - lastTime;
                int recoveryAmount = Mathf.FloorToInt((float)offlineTime.TotalSeconds * StaminaRecoveryRate);
                Stamina = Mathf.Min(MaxStamina, Stamina + recoveryAmount);
                Save();
                Debug.Log($"[CurrencyData] 离线恢复体力 {recoveryAmount} 点，当前体力 {Stamina}");
                onStaminaChanged.Invoke(Stamina); // 触发事件
            }
        }
        SaveLastTime(); // 更新当前时间
    }

    public void AddDiamond(int amount)
    {
        if (amount == 0) return;
        Diamond += amount;
        if (Diamond < 0) Diamond = 0;
        Save();
        onDiamondChanged.Invoke(Diamond); // 触发事件
    }

    public void AddCoin(int amount)
    {
        if (amount == 0) return;
        Coin += amount;
        if (Coin < 0) Coin = 0;
        Save();
        onCoinChanged.Invoke(Coin); // 触发事件
    }

    public void AddStamina(int amount)
    {
        if (amount == 0) return;
        Stamina += amount;
        Stamina = Mathf.Clamp(Stamina, 0, MaxStamina);
        Save();
        onStaminaChanged.Invoke(Stamina); // 触发事件
    }

    public void AddTalentPoints(int amount)
    {
        if (amount == 0) return;
        TalentPoints += amount;
        if (TalentPoints < 0) TalentPoints = 0;
        Save();
        onTalentPointsChanged.Invoke(TalentPoints); // 触发事件
    }

    // ===== 本局临时结算(不存档) =====
    [Tooltip("本局累计金币（仅用于局内结算显示/提交）")]
    public int CoinThisRun { get; private set; }

    [Tooltip("本局累计的局外经验（用于提交给 OutGameProgression）")]
    public int OutExpThisRun { get; private set; }

    [Tooltip("本局累计技能点/天赋点（仅用于局内结算显示/提交）")]
    public int TalentPointsThisRun { get; private set; }

    public void ResetRun()
    {
        CoinThisRun = 0;
        OutExpThisRun = 0;
        TalentPointsThisRun = 0;
    }

    public void AddCoinThisRun(int amount)
    {
        if (amount > 0) CoinThisRun += amount;
    }

    public void AddOutExpThisRun(int amount)
    {
        if (amount > 0) OutExpThisRun += amount;
    }

    public void AddTalentPointsThisRun(int amount)
    {
        if (amount > 0) TalentPointsThisRun += amount;
    }

    /// <summary>
    /// 提交本局累计到永久系统（局外经验/金币/天赋点），然后清空本局累计。
    /// </summary>
    public void SubmitRunToOutGame(bool submitTalentPoints = false)
    {
        if (OutExpThisRun > 0 && OutGameProgression.Instance != null)
            OutGameProgression.Instance.AddExp(OutExpThisRun);

        if (CoinThisRun > 0)
            AddCoin(CoinThisRun);

        if (submitTalentPoints && TalentPointsThisRun > 0)
            AddTalentPoints(TalentPointsThisRun);

        ResetRun();
    }
}
