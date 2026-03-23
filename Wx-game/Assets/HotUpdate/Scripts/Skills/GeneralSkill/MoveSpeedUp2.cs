using UnityEngine;

/// <summary>
/// 移动速度强化2：大幅提升移动速度
/// </summary>
public class MoveSpeedUp2 : BaseSkill
{
    public override void SkillEnable()
    {
        SkillsData itemData = DataManager.Instance.GetData<SkillsData>("skill_tbskill", Data.id);
        if (itemData == null) { Debug.LogError($"[MoveSpeedUp2] 找不到技能数据 id={Data.id}"); return; }

        PlayerData.Instance.SetMoveSpeed(itemData.Amplification);
    }
}
