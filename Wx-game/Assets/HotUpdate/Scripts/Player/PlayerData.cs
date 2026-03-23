using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerData : BaseSingleton<PlayerData>
{
    // 本局临时加成（技能升级等，重启后清零）
    private float _attackspeedAmp;
    private float _attackPowerAmp;
    private float _moveSpeedAmp;
    private float _remoteskillsAmp;
    private float _shortrangeSkillAmp;
    private float _normalAttackAmp;
    private float _expAmp;          // 经验获取效率加成
    private float _allHurtAmp;      // 全局所有伤害加成（幅度较小）

    // 最终值 = 临时值 + PlayerPrefs永久天赋值
    public float AttackspeedAmplification     => _attackspeedAmp     + PlayerPrefs.GetFloat("Global_AttackspeedAmp",     0f);
    public float AttackPowerAmplification     => _attackPowerAmp     + PlayerPrefs.GetFloat("Global_AttackPowerAmp",     0f);
    public float MoveSpeedAmplification       => _moveSpeedAmp       + PlayerPrefs.GetFloat("Global_MoveSpeedAmp",       0f);
    public float RemoteskillsAmplification    => _remoteskillsAmp    + PlayerPrefs.GetFloat("Global_RemoteskillsAmp",    0f);
    public float ShortrangeSkillAmplification => _shortrangeSkillAmp + PlayerPrefs.GetFloat("Global_ShortrangeSkillAmp", 0f);
    public float NormalAttackAmplification    => _normalAttackAmp    + PlayerPrefs.GetFloat("Global_NormalAttackAmp",    0f);
    /// <summary>经验获取效率加成，最终经验 = 基础经验 * (1 + ExpAmplification)</summary>
    public float ExpAmplification             => _expAmp             + PlayerPrefs.GetFloat("Global_ExpAmp",             0f);
    /// <summary>全伤害加成，叠加在所有技能/普攻之上，幅度应较小</summary>
    public float AllHurtAmplification         => _allHurtAmp         + PlayerPrefs.GetFloat("Global_AllHurtAmp",         0f);

    // 临时加成累加（本局有效）
    public void SetAttackSpeed(float value)     => _attackspeedAmp     += value;
    public void SetAttackPower(float value)     => _attackPowerAmp     += value;
    public void SetMoveSpeed(float value)       => _moveSpeedAmp       += value;
    public void SetRemoteSkills(float value)    => _remoteskillsAmp    += value;
    public void SetShortrangeSkill(float value) => _shortrangeSkillAmp += value;
    public void SetNormalAttack(float value)    => _normalAttackAmp    += value;
    public void SetExp(float value)             => _expAmp             += value;
    public void SetAllHurt(float value)         => _allHurtAmp         += value;

    /// <summary>重置本局临时加成（回合开始时调用，从PlayerPrefs重新加载天赋基础值）</summary>
    public void Reset()
    {
        _attackspeedAmp     = 0;
        _attackPowerAmp     = 0;
        _moveSpeedAmp       = 0;
        _remoteskillsAmp    = 0;
        _shortrangeSkillAmp = 0;
        _normalAttackAmp    = 0;
        _expAmp             = 0;
        _allHurtAmp         = 0;
        // 此时属性值自动等于 PlayerPrefs 天赋值，无需额外操作
        // AttackPowerAmplification = 0 + PlayerPrefs["Global_AttackPowerAmp"]
    }

    // ===== 天赋点管理 =====
    /// <summary>
    /// 获取当前天赋点（从 CurrencyData 统一读取）
    /// </summary>
    public int TalentPoints
    {
        get => CurrencyData.Instance != null ? CurrencyData.Instance.TalentPoints : 0;
        set
        {
            if (CurrencyData.Instance != null)
                CurrencyData.Instance.TalentPoints = value;
        }
    }

    /// <summary>增加天赋点（从 CurrencyData 统一操作）</summary>
    public void AddTalentPoints(int amount)
    {
        if (CurrencyData.Instance != null)
            CurrencyData.Instance.AddTalentPoints(amount);
    }

    /// <summary>清除所有永久天赋存档（慎用）</summary>
    public void ResetTalent()
    {
        PlayerPrefs.SetFloat("Global_AttackspeedAmp",     0f);
        PlayerPrefs.SetFloat("Global_AttackPowerAmp",     0f);
        PlayerPrefs.SetFloat("Global_MoveSpeedAmp",       0f);
        PlayerPrefs.SetFloat("Global_RemoteskillsAmp",    0f);
        PlayerPrefs.SetFloat("Global_ShortrangeSkillAmp", 0f);
        PlayerPrefs.SetFloat("Global_NormalAttackAmp",    0f);
        PlayerPrefs.SetFloat("Global_ExpAmp",             0f);
        PlayerPrefs.SetFloat("Global_AllHurtAmp",         0f);
        // 天赋点已改为从 CurrencyData 管理
        if (CurrencyData.Instance != null)
            CurrencyData.Instance.TalentPoints = 0;
        foreach (string skill in new[] { "水魔法", "浪潮魔法", "光柱", "圣剑", "雷球" })
        {
            PlayerPrefs.SetFloat($"Talent_{skill}_HurtAmp",     0f);
            PlayerPrefs.SetFloat($"Talent_{skill}_Scale",       0f);
            PlayerPrefs.SetFloat($"Talent_{skill}_AttackSpeed", 0f);
        }
        PlayerPrefs.Save();
    }
}
