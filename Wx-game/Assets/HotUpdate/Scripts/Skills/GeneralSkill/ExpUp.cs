using UnityEngine;

/// <summary>
/// 通用强化：加大经验获取效率（基础技能）
/// 使用时需在经验系统中乘以 PlayerData.Instance.ExpAmplification
/// </summary>
public class ExpUp : BaseSkill
{
    public override void SkillEnable()
    {
        SkillsData itemData = DataManager.Instance.GetData<SkillsData>("skill_tbskill", Data.id);
        if (itemData == null) { Debug.LogError($"[ExpUp] 找不到技能数据 id={Data.id}"); return; }

        PlayerData.Instance.SetExp(itemData.Amplification);
    }
}
