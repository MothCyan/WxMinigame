using System;
using UnityEngine;

/// <summary>
/// 天赋节点数据，对应 JSON 表中的一行
/// JSON 字段名必须与此处公共字段名完全一致（大小写）
/// </summary>
[Serializable]
public class TalentData : ITableRow
{
    public int id;             // 表主键，与 TalentNode.skillId 对应
    public string description; // 天赋描述文字
    public string key;         // PlayerPrefs key，例如 "Global_AttackPowerAmp" 或 "Talent_水魔法_Scale"
    public float value;        // 增幅值

    // 注意：当前 JSON 中没有 skillType 字段，保留该字段会导致 JsonUtility 解析失败（array 为空）
    // 如需启用，请确保 JSON 每行都包含 "skillType" 字段
    // public SkillType skillType; // 天赋所属技能类型

    // 实现 ITableRow 接口
    public int Id => id;
}

/// <summary>
/// JsonUtility 不支持顶层数组，需要 Wrapper 包一层
/// </summary>
[Serializable]
public class TalentDataWrapper
{
    public TalentData[] array;
}
