using UnityEngine;

/// <summary>
/// 局内结算数据（每一局运行时累计）。
/// 
/// 说明：该类已被 CurrencyData 中的本局临时字段（CoinThisRun/OutExpThisRun/TalentPointsThisRun）替代。
/// 为兼容旧代码暂时保留，但请尽量迁移到 CurrencyData。
/// </summary>
public class InGameRunData : BaseSingleton<InGameRunData>
{
    /// <summary>本局累计的"局外经验"（用于局外升级）</summary>
    public int OutExpThisRun { get; private set; }

    /// <summary>本局累计金币（回主菜单后可用于结算发放）</summary>
    public int CoinThisRun { get; private set; }

    /// <summary>
    /// 本局累计技能点/天赋点（局内临时结算用）。
    /// 注意：目前仅做"本局累计与显示"，是否提交到永久系统由你后续决定。
    /// </summary>
    public int TalentPointsThisRun { get; private set; }

    /// <summary>本局击杀敌人数（用于结算显示）</summary>
    public int KillCountThisRun { get; private set; }

    // 击杀里程碑奖励：达到指定击杀数时，奖励 1 点技能点（本局临时）。
    private const int KillMilestone1 = 100;
    private const int KillMilestone2 = 1000;
    private bool _killMilestone1Granted;
    private bool _killMilestone2Granted;

    public void ResetRun()
    {
        OutExpThisRun = 0;
        CoinThisRun = 0;
        TalentPointsThisRun = 0;
        KillCountThisRun = 0;

        _killMilestone1Granted = false;
        _killMilestone2Granted = false;
    }

    public void AddOutExp(int amount)
    {
        if (amount > 0)
            OutExpThisRun += amount;
    }

    public void AddCoin(int amount)
    {
        if (amount > 0)
            CoinThisRun += amount;
    }

    public void AddTalentPoints(int amount)
    {
        if (amount > 0)
            TalentPointsThisRun += amount;
    }

    public void AddKillCount(int amount = 1)
    {
        if (amount <= 0) return;

        int prev = KillCountThisRun;
        KillCountThisRun += amount;

        TryGrantKillMilestoneReward(prev, KillCountThisRun);
    }

    private void TryGrantKillMilestoneReward(int prevKillCount, int currentKillCount)
    {
        // 兜底
        if (currentKillCount <= prevKillCount) return;

        // 100 击杀
        if (!_killMilestone1Granted && prevKillCount < KillMilestone1 && currentKillCount >= KillMilestone1)
        {
            _killMilestone1Granted = true;
            GrantTalentPointThisRun(1);
        }

        // 1000 击杀
        if (!_killMilestone2Granted && prevKillCount < KillMilestone2 && currentKillCount >= KillMilestone2)
        {
            _killMilestone2Granted = true;
            GrantTalentPointThisRun(1);
        }
    }

    private void GrantTalentPointThisRun(int amount)
    {
        if (amount <= 0) return;

        // 新口径：本局临时技能点统一记到 CurrencyData（用于结算面板显示/提交）。
        if (CurrencyData.Instance != null)
        {
            CurrencyData.Instance.AddTalentPointsThisRun(amount);
        }
        else
        {
            // 兼容：若 CurrencyData 尚未初始化，就回退记到旧的 InGameRunData 字段。
            AddTalentPoints(amount);
        }
    }

    /// <summary>
    /// 把局内累计的局外经验提交到局外系统，提交后自动清空本局数据。
    /// 
    /// 注意：当前天赋点已统一到 CurrencyData，不再通过此类处理。
    /// </summary>
    public void SubmitToOutGame()
    {
        if (OutExpThisRun > 0)
            OutGameProgression.Instance.AddExp(OutExpThisRun);

        if (CoinThisRun > 0)
            CurrencyData.Instance.AddCoin(CoinThisRun);

        // TalentPointsThisRun：暂不自动提交，避免与 PlayerPrefs("TalentPoints") / CurrencyData.TalentPoints 的双口径冲突。

        ResetRun();

        // 结算提交完成后销毁该单例（避免跨局残留）
        Destroy(gameObject);
    }
}
