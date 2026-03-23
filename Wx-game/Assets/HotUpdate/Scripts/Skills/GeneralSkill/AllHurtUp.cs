using UnityEngine;

/// <summary>
/// 通用强化：全伤害提升（基础技能，幅度较小，对所有技能类型生效）
/// </summary>
public class AllHurtUp : BaseSkill
{
    public override void SkillEnable()
    {
        SkillsData itemData = DataManager.Instance.GetData<SkillsData>("skill_tbskill", Data.id);
        if (itemData == null) { Debug.LogError($"[AllHurtUp] 找不到技能数据 id={Data.id}"); return; }

        PlayerData.Instance.SetAllHurt(itemData.Amplification);
    }
}
