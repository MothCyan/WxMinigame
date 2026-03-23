using UnityEngine;

/// <summary>
/// 全伤害提升1：再次提升所有伤害（幅度较小）
/// </summary>
public class AllHurtUp1 : BaseSkill
{
    public override void SkillEnable()
    {
        SkillsData itemData = DataManager.Instance.GetData<SkillsData>("skill_tbskill", Data.id);
        if (itemData == null) { Debug.LogError($"[AllHurtUp1] 找不到技能数据 id={Data.id}"); return; }

        PlayerData.Instance.SetAllHurt(itemData.Amplification);
    }
}
