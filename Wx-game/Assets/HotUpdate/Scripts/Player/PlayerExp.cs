using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 玩家经验 & 等级管理脚本
/// 挂在玩家 GameObject 上
/// </summary>
public class PlayerExp : MonoBehaviour
{
    public static PlayerExp Instance { get; private set; }
    [Header("经验条 UI")]
    [Tooltip("Image 的 ImageType 设为 Filled，Fill Method 设为 Horizontal")]
    public Image expBarImage;        // 经验条 Image（fillAmount 控制进度）

    [Header("等级配置")]
    public int maxLevel = 20;           // 最大等级

    [Header("每级所需经验（升级曲线）")]
    [Tooltip("expPerLevel[i] = 升到 i+2 级所需经验（i=0 对应从1升到2级）")]
    public int[] expPerLevel = new int[]
    {
        100, 150, 220, 300, 400,   // Lv1→2  Lv2→3  ...  Lv5→6
        520, 660, 820, 1000, 1200, // Lv6→7  ...         Lv10→11
        1450, 1730, 2050, 2420, 2850, // Lv11→12 ...     Lv15→16
        3350, 3930, 4600, 5380, 6270  // Lv16→17 ...     Lv20（满级）
    };

    [Header("运行时状态（只读）")]
    [SerializeField] private int _level = 1;
    [SerializeField] private int _currentExp = 0;

    public int Level    => _level;
    public int CurrentExp => _currentExp;

    /// <summary>当前等级升级所需总经验（满级返回 0）</summary>
    public int ExpToNextLevel
    {
        get
        {
            if (_level >= maxLevel) return 0;
            int idx = Mathf.Clamp(_level - 1, 0, expPerLevel.Length - 1);
            return expPerLevel[idx];
        }
    }

    [Header("事件回调")]
    /// <summary>(currentExp, expToNext) 经验变化时触发（刷新经验条 UI）</summary>
    public UnityEvent<int, int> onExpChanged;
    /// <summary>(newLevel) 升级时触发（弹出技能选择等）</summary>
    public UnityEvent<int> onLevelUp;

    [Header("等级显示（TextMeshPro）")]
    public TextMeshProUGUI levelText;

    void Start()
    {
        Instance = this;
        RefreshBar();
        onExpChanged?.Invoke(_currentExp, ExpToNextLevel);
        // 同步等级显示
        if (levelText != null) levelText.text = _level.ToString();
    }

    /// <summary>刷新经验条 fillAmount</summary>
    private void RefreshBar()
    {
        if (expBarImage != null)
        {
            int need = ExpToNextLevel;
            expBarImage.fillAmount = need > 0 ? (float)_currentExp / need : 1f;
        }
        if (levelText != null) levelText.text = _level.ToString();
    }

    /// <summary>
    /// 获得经验值（自动应用 ExpAmplification 加成）
    /// </summary>
    /// <param name="baseExp">基础经验值</param>
    public void GainExp(int baseExp)
    {
        if (_level >= maxLevel) return;

        // 应用经验加成
        float amp = PlayerData.Instance != null ? PlayerData.Instance.ExpAmplification : 0f;
        int finalExp = Mathf.RoundToInt(baseExp * (1f + amp));

        _currentExp += finalExp;

        // 连续升级检查
        while (_level < maxLevel && _currentExp >= ExpToNextLevel)
        {
            _currentExp -= ExpToNextLevel;
            _level++;
            Debug.Log($"[PlayerExp] 升级！当前等级：{_level}");
            onLevelUp?.Invoke(_level);

            // 打开技能选择面板
            UIManager.Instance.ShowPanel("ChooseSkillPanel");
            Time.timeScale = 0f; // 暂停游戏，等待玩家选择技能
        }

        // 满级时清零溢出经验
        if (_level >= maxLevel)
            _currentExp = 0;

        RefreshBar();
        onExpChanged?.Invoke(_currentExp, ExpToNextLevel);
    }

    /// <summary>
    /// 重置经验和等级（每局开始时调用）
    /// </summary>
    public void ResetExp()
    {
        _level      = 1;
        _currentExp = 0;
        RefreshBar();
        onExpChanged?.Invoke(_currentExp, ExpToNextLevel);
    }
}
