using UnityEngine;

/// <summary>
/// 通用强化：强化移动速度（基础技能，开放后续升级）
/// </summary>
public class MoveSpeedUp : BaseSkill
{
    public override void SkillEnable()
    {
        SkillsData itemData = DataManager.Instance.GetData<SkillsData>("skill_tbskill", Data.id);
        if (itemData == null) { Debug.LogError($"[MoveSpeedUp] 找不到技能数据 id={Data.id}"); return; }

        PlayerData.Instance.SetMoveSpeed(itemData.Amplification);
    }
}
