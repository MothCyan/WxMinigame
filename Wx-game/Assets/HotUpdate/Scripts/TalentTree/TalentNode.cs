using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TalentNode : MonoBehaviour
{
    public TalentNode[] nextNodes;
    public bool CanEnable;
    public int skillId;
    [Tooltip("解锁此天赋节点所需天赋点数")]
    public int cost = 1;
    public Button button;
    public TalentData talentData; // 运行时自动从表中填充，也可在 Inspector 手动覆盖

    [Header("显示")]
    [Tooltip("已激活节点显示颜色（默认白色）")]
    public Color EnabledColor = Color.white;

    // 天赋表在 DataManager 中的表名，与 YooAsset 资源名一致
    private const string TableName = "talent_tbtalent";

    private const string PrefEnabledPrefix = "TalentNode_Enabled_";
    private const string PrefUnlockedPrefix = "TalentNode_Unlocked_";

    private static string GetEnabledKey(int id) => PrefEnabledPrefix + id;
    private static string GetUnlockedKey(int id) => PrefUnlockedPrefix + id;

#if UNITY_EDITOR
    // 编辑器测试用：每次进入播放模式就重置一次（避免上次测试存档影响本次）
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetTalentNodeEnabledFlagsInEditor()
    {
        const int maxScanId = 5000;
        for (int i = 0; i <= maxScanId; i++)
        {
            string key = GetEnabledKey(i);
            if (PlayerPrefs.HasKey(key))
                PlayerPrefs.DeleteKey(key);

            string unlockKey = GetUnlockedKey(i);
            if (PlayerPrefs.HasKey(unlockKey))
                PlayerPrefs.DeleteKey(unlockKey);
        }

        // 同时清理天赋效果加成（否则即使节点没 enable，也可能因为上次测试写入的 key 还在而表现为“属性存在”）
        // 目前工程里天赋效果 key 大多形如：Global_xxx 以及 Talent_技能_xxx
        foreach (string k in new[]
                 {
                     "Global_AttackspeedAmp",
                     "Global_AttackPowerAmp",
                     "Global_MoveSpeedAmp",
                     "Global_RemoteskillsAmp",
                     "Global_ShortrangeSkillAmp",
                     "Global_NormalAttackAmp",
                     "Global_ExpAmp",
                     "Global_AllHurtAmp",
                 })
        {
            if (PlayerPrefs.HasKey(k)) PlayerPrefs.DeleteKey(k);
        }

        foreach (string skill in new[] { "水魔法", "浪潮魔法", "光柱", "圣剑", "雷球" })
        {
            string k1 = $"Talent_{skill}_HurtAmp";
            string k2 = $"Talent_{skill}_Scale";
            string k3 = $"Talent_{skill}_AttackSpeed";
            if (PlayerPrefs.HasKey(k1)) PlayerPrefs.DeleteKey(k1);
            if (PlayerPrefs.HasKey(k2)) PlayerPrefs.DeleteKey(k2);
            if (PlayerPrefs.HasKey(k3)) PlayerPrefs.DeleteKey(k3);
        }

        PlayerPrefs.Save();
    }
#endif

    public bool IsEnabled
    {
        get => PlayerPrefs.GetInt(GetEnabledKey(skillId), 0) == 1;
        private set
        {
            PlayerPrefs.SetInt(GetEnabledKey(skillId), value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public bool IsUnlocked
    {
        get => PlayerPrefs.GetInt(GetUnlockedKey(skillId), 0) == 1;
        private set
        {
            PlayerPrefs.SetInt(GetUnlockedKey(skillId), value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    IEnumerator Start()
    {
        Debug.Log($"[TalentNode] 开始加载表 {TableName}，skillId: {skillId}");

        // 注意：Inspector 的 CanEnable 只表示“初始可点击/可启用”（用于根节点/调试），不写入持久化。
        // 持久化解锁只能由 EnableEffect 解锁后置节点时写入 IsUnlocked。
        // 若你需要某些根节点永久初始解锁，请在首次进入游戏时单独初始化 IsUnlocked（或在存档里配置）。
        if (!CanEnable)
            CanEnable = IsUnlocked;

        button = GetComponent<Button>();
        if (button != null)
            button.onClick.AddListener(OpenTalentNodePanel);

        RefreshVisual();

        // 若 Inspector 已手动赋值则跳过自动读表
        //if (talentData != null) yield break;

        // 等待表加载完成（若未加载则先加载）
        if (!DataManager.Instance.IsLoaded(TableName))
        {
            Debug.Log($"[TalentNode] 表 {TableName} 未加载，开始加载...");
            yield return DataManager.Instance.LoadTable<TalentData>(
                TableName,
                json => JsonUtility.FromJson<TalentDataWrapper>("{\"array\":" + json + "}").array
            );

            // 关键：确认 DataManager 是否真的把表缓存进去了
            if (!DataManager.Instance.IsLoaded(TableName))
            {
                Debug.LogError($"[TalentNode] 表 {TableName} LoadTable 调用结束但仍未处于 Loaded 状态：可能资源加载失败或解析为空（请看 DataManager 的错误日志）");
                yield break;
            }

            Debug.Log($"[TalentNode] 表 {TableName} 已处于 Loaded 状态");
        }

        // 根据 skillId 从表中读取并赋值
        TalentData data = DataManager.Instance.GetData<TalentData>(TableName, skillId);
        if (data != null)
        {
            talentData = data;
            Debug.Log($"[TalentNode] 成功加载 talentData for skillId {skillId}: {data.description}");
        }
        else
        {
            Debug.LogWarning($"[TalentNode] GetData 返回空：table={TableName}, skillId={skillId}。\n" +
                             $"1) 确认 talent_tbtalent.json 中是否存在 id={skillId}\n" +
                             $"2) 若 skillId=0 则必然为空（需要在预制体里配置）\n" +
                             $"3) 若表已 Loaded 但查不到该 id，则是 id 不匹配/重复/被覆盖");
        }
    }
    public void OpenTalentNodePanel()
    {
        GameObject panel = UIManager.Instance.GetPanel("TalentNodePanel");
        if (panel != null && panel.activeSelf)
        {
            // 已经打开，更新节点引用并刷新面板
            TalentNodePanel tnp = panel.GetComponent<TalentNodePanel>();
            if (tnp != null)
            {
                tnp.currentNode = this;
                tnp.UpdatePanel();
            }
        }
        else
        {
            // 打开面板（如果未加载则加载并激活，如果已加载则激活）
            UIManager.Instance.ShowPanel("TalentNodePanel", false);
            // 等待面板加载/激活完成后设置节点
            StartCoroutine(SetNodeAfterPanelOpen());
        }
    }

    private IEnumerator SetNodeAfterPanelOpen()
    {
        yield return null; // 等待一帧，确保面板已加载并激活
        GameObject panel = UIManager.Instance.GetPanel("TalentNodePanel");
        if (panel != null)
        {
            TalentNodePanel tnp = panel.GetComponent<TalentNodePanel>();
            if (tnp != null)
            {
                tnp.currentNode = this;
                tnp.UpdatePanel();
            }
        }
    }

    public void EnableEffect()
    {
        // 已启用则不允许重复启用
        if (IsEnabled)
        {
            Debug.LogWarning($"[TalentNode] 该天赋已启用，skillId={skillId}");
            return;
        }

        // 还没解锁/不可点也不允许启用
        if (!CanEnable)
        {
            Debug.LogWarning($"[TalentNode] 该天赋尚未解锁，skillId={skillId}");
            return;
        }

        // 检查天赋点是否充足（从 CurrencyData 统一读取）
        if (CurrencyData.Instance == null)
        {
            Debug.LogWarning("[TalentNode] CurrencyData 实例不存在");
            return;
        }

        int currentPoints = CurrencyData.Instance.TalentPoints;
        if (currentPoints < cost)
        {
            Debug.LogWarning($"[TalentNode] 天赋点不足，需要 {cost} 点，当前 {currentPoints} 点");
            return;
        }

        // 扣除天赋点（从 CurrencyData 统一操作）
        CurrencyData.Instance.AddTalentPoints(-cost);

        // 解锁后续节点
        foreach (var node in nextNodes)
        {
            node.CanEnable = true;
            node.IsUnlocked = true;
        }

        // 应用天赋效果
        if (talentData != null && !string.IsNullOrEmpty(talentData.key))
        {
            PlayerPrefs.SetFloat(talentData.key, PlayerPrefs.GetFloat(talentData.key, 0f) + talentData.value);
        }

        // 持久化“本节点已启用”
        IsEnabled = true;
        PlayerPrefs.Save();

        RefreshVisual();
    }

    private void RefreshVisual()
    {
        if (!IsEnabled) return;

        // 优先改 Image（节点通常是 Image+Button）
        Image img = GetComponent<Image>();
        if (img != null)
        {
            img.color = EnabledColor;
            return;
        }

        // 次选：改 Button 的 ColorBlock（如果没有 Image）
        if (button != null)
        {
            var cb = button.colors;
            cb.normalColor = EnabledColor;
            cb.highlightedColor = EnabledColor;
            cb.selectedColor = EnabledColor;
            cb.pressedColor = EnabledColor;
            button.colors = cb;
        }
    }
}
