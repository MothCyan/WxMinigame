using UnityEngine;

/// <summary>
/// 全伤害提升2：大幅提升所有伤害（幅度较小但累积可观）
/// </summary>
public class AllHurtUp2 : BaseSkill
{
    public override void SkillEnable()
    {
        SkillsData itemData = DataManager.Instance.GetData<SkillsData>("skill_tbskill", Data.id);
        if (itemData == null) { Debug.LogError($"[AllHurtUp2] 找不到技能数据 id={Data.id}"); return; }

        PlayerData.Instance.SetAllHurt(itemData.Amplification);
    }
}
