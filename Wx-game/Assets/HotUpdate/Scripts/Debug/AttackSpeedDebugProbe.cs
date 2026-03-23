using System.Text;
using UnityEngine;

/// <summary>
/// 开局攻速异常排查探针：只打印一次，输出普攻与技能相关的 PlayerPrefs/最终间隔。
/// 挂到 GameScene 任意常驻物体(例如 GameRoot/Player)上即可。
/// </summary>
public class AttackSpeedDebugProbe : MonoBehaviour
{
    [Tooltip("是否在 Start 时打印一次（建议开）。")]
    public bool logOnStart = true;

    [Tooltip("额外也在第一帧 Update 打印一次（用于确认异步初始化后值是否变化）。")]
    public bool logOnFirstUpdate = true;

    [Header("附加调试")]
    [Tooltip("是否额外枚举并打印所有 PlayerPrefs keys（可能很多，仅用于排查‘隐藏key影响属性’）。")]
    public bool dumpAllPlayerPrefsKeys = false;

    private bool _loggedStart;
    private bool _loggedUpdate;

    private void Start()
    {
        if (!logOnStart) return;
        LogOnce("Start", dumpAllPlayerPrefsKeys);
        _loggedStart = true;
    }

    private void Update()
    {
        if (!logOnFirstUpdate) return;
        if (_loggedUpdate) return;
        // 避免同一帧 Start+Update 两次都打
        if (_loggedStart && Time.frameCount <= 1) return;
        LogOnce("FirstUpdate", dumpAllPlayerPrefsKeys);
        _loggedUpdate = true;
    }

    [ContextMenu("Log Now")]
    public void LogNow() => LogOnce("ContextMenu", dumpAllPlayerPrefsKeys);

    private static void LogOnce(string phase, bool dumpAllKeys)
    {
        var sb = new StringBuilder(1024);
        sb.AppendLine($"[AttackSpeedDebugProbe] ===== {phase} frame={Time.frameCount} time={Time.time:F3} =====");

        // 1) 永久天赋：普攻攻速倍率
        float globalAtkSpdAmp = PlayerPrefs.GetFloat("Global_AttackspeedAmp", 0f);
        sb.AppendLine($"Global_AttackspeedAmp={globalAtkSpdAmp:F4} (final multiplier=1+amp={1f + globalAtkSpdAmp:F4})");

        // 2) PlayerData 是否存在（如果为 null，说明单例没起，攻速应该不会被天赋影响）
        if (PlayerData.Instance != null)
            sb.AppendLine($"PlayerData.AttackspeedAmplification={PlayerData.Instance.AttackspeedAmplification:F4} (_temp + Global_AttackspeedAmp)");
        else
            sb.AppendLine("PlayerData.Instance = null");

        // 3) 普攻组件是否存在
        var pa = Object.FindFirstObjectByType<PlayerAttack>();
        if (pa != null)
            sb.AppendLine($"PlayerAttack found: YES (base AttackSpeed={pa.AttackSpeed:F4})");
        else
            sb.AppendLine("PlayerAttack found: NO");

        if (pa != null && PlayerData.Instance != null)
        {
            float finalAttackSpeed = pa.AttackSpeed * (1f + PlayerData.Instance.AttackspeedAmplification);
            float interval = finalAttackSpeed > 0 ? 1f / finalAttackSpeed : float.PositiveInfinity;
            sb.AppendLine($"PlayerAttack.finalAttackSpeed={finalAttackSpeed:F4} bullets/s");
            sb.AppendLine($"PlayerAttack.attackInterval={interval:F4}s");
        }

        // 4) 技能天赋：会影响“技能触发频率/阈值”的 key（这些不是普攻，但玩家常体感为‘攻速很快’）
        sb.AppendLine("--- Skill Talent Keys (AttackSpeed) ---");
        foreach (string skill in new[] { "水魔法", "浪潮魔法", "光柱", "圣剑", "雷球" })
        {
            string k = $"Talent_{skill}_AttackSpeed";
            float v = PlayerPrefs.GetFloat(k, 0f);
            sb.AppendLine($"{k}={v:F4}");
        }

        // 5) 可选：枚举所有 PlayerPrefs keys
        // 说明：Unity 没有公开 API 枚举 PlayerPrefs。Editor 用 UnityEditor.PlayerPrefs 也不行。
        // 因此这里仅输出一个提示，避免你以为会自动列出来。
        if (dumpAllKeys)
        {
            sb.AppendLine("--- dumpAllPlayerPrefsKeys=ON ---");
            sb.AppendLine("Unity PlayerPrefs 在运行时无法安全枚举所有 key（无公开 API）。建议你手动搜索工程里 SetFloat/SetInt/SetString 的 key 进行排查。");
        }

        Debug.Log(sb.ToString());
    }
}
