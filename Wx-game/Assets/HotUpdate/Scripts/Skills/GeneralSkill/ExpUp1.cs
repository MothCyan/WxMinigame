using UnityEngine;

/// <summary>
/// 经验获取强化1：再次提升经验获取效率
/// </summary>
public class ExpUp1 : BaseSkill
{
    public override void SkillEnable()
    {
        SkillsData itemData = DataManager.Instance.GetData<SkillsData>("skill_tbskill", Data.id);
        if (itemData == null) { Debug.LogError($"[ExpUp1] 找不到技能数据 id={Data.id}"); return; }

        PlayerData.Instance.SetExp(itemData.Amplification);
    }
}
