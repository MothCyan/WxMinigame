using UnityEngine;

/// <summary>
/// 局外成长/升级（与局内 PlayerExp 区分）。
/// - Exp：局外经验（比如击杀怪物、结算等增加）
/// - Level：局外等级
/// - 每次升级奖励钻石
/// 
/// 存档：直接写入 PlayerPrefs（后续如果你有正式存档系统再替换这里）。
/// </summary>
public class OutGameProgression : BaseSingleton<OutGameProgression>
{
    private const string PrefLevel = "Out_Level";
    private const string PrefExp = "Out_Exp";

    [Header("局外等级上限")]
    [SerializeField] private int _maxLevel = 100;

    [Header("每次局外升级奖励钻石")]
    [SerializeField] private int _diamondPerLevelUp = 10;

    [Header("局外升级曲线：每级所需经验")]
    [Tooltip("expPerLevel[i] = 从 (i+1) 升到 (i+2) 需要的经验")]
    [SerializeField] private int[] _expPerLevel = new int[]
    {
        200, 300, 450, 600, 800,
        1050, 1350, 1700, 2100, 2600,
        3200, 3900, 4700, 5600, 6600
    };

    public int Level { get; private set; }
    public int Exp { get; private set; }

    public int ExpToNext
    {
        get
        {
            if (Level >= _maxLevel) return 0;
            int idx = Mathf.Clamp(Level - 1, 0, _expPerLevel.Length - 1);
            return _expPerLevel[idx];
        }
    }

    void Start()
    {
        Load();
    }

    public void Load()
    {
        Level = Mathf.Max(1, PlayerPrefs.GetInt(PrefLevel, 1));
        Exp = Mathf.Max(0, PlayerPrefs.GetInt(PrefExp, 0));
    }

    public void Save()
    {
        PlayerPrefs.SetInt(PrefLevel, Level);
        PlayerPrefs.SetInt(PrefExp, Exp);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 增加局外经验，并自动处理升级与奖励。
    /// </summary>
    public void AddExp(int amount)
    {
        if (amount <= 0) return;
        if (Level >= _maxLevel) return;

        Exp += amount;

        while (Level < _maxLevel && Exp >= ExpToNext)
        {
            Exp -= ExpToNext;
            Level++;

            // 升级奖励钻石（使用 AddDiamond() 方法，自动触发事件和存档）
            CurrencyData.Instance.AddDiamond(_diamondPerLevelUp);
        }

        if (Level >= _maxLevel) Exp = 0;

        Save();
    }

    public void ResetAll()
    {
        Level = 1;
        Exp = 0;
        Save();
    }
}
