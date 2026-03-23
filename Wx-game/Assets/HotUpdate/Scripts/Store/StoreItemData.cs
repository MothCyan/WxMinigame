using UnityEngine;

public enum StoreCurrencyType
{
    Coin,
    Diamond
}

public enum StoreRewardType
{
    UnlockSkillExtract,      // 解锁：让 SkillData 可抽取（用于升级三选一池）
    AddCoin,                 // 兑换金币
    AddDiamond,              // 兑换钻石（预留）
    AddTalentPoints,         // 兑换技能点/天赋点
    UnlockInitialSkill        // 解锁初始技能（进入局内时默认给的技能，后续你再接入开局逻辑）
}

/// <summary>
/// 商店商品配置：支持多货币、多类型商品。
/// 
/// 说明：目前项目对“技能是否可抽取”的口径是 SkillData.CanExtractInStart。
/// 永久商品推荐配合 StoreUnlockService 的 PlayerPrefs 存档。
/// </summary>
[CreateAssetMenu(fileName = "StoreItemData", menuName = "ScriptableObjects/Store/Store Item", order = 200)]
public class StoreItemData : ScriptableObject
{
    [Header("唯一ID（用于存档key/调试）")]
    public string itemId;

    [Header("展示")]
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;

    [Header("货币与价格")]
    public StoreCurrencyType currencyType = StoreCurrencyType.Coin;
    public int price = 0;

    [Header("商品类型")]
    public StoreRewardType rewardType = StoreRewardType.UnlockSkillExtract;

    [Header("奖励参数")]
    [Tooltip("用于 AddCoin/AddDiamond/AddTalentPoints 的数量")]
    public int rewardAmount = 0;

    [Tooltip("用于解锁技能（可抽取 / 初始技能）")]
    public SkillData rewardSkill;

    [Header("购买限制")]
    [Tooltip("是否只能买一次（永久解锁一般为 true）")]
    public bool onlyBuyOnce = true;

    // ===== 兼容旧字段（不建议新商品继续使用） =====
    [Header("兼容旧字段")]
    [Tooltip("旧字段：金币价格。保留是为了不让旧资源丢数据。新配置请用 currencyType+price")]
    public int priceCoin = 0;

    [Tooltip("旧字段：解锁目标技能。保留是为了不让旧资源丢数据。新配置请用 rewardType+rewardSkill")]
    public SkillData unlockSkill;

    /// <summary>
    /// 兼容：把旧字段映射成新字段（当新字段未配置时）。
    /// </summary>
    public void ApplyLegacyFallbackIfNeeded()
    {
        if (price == 0 && priceCoin > 0)
        {
            currencyType = StoreCurrencyType.Coin;
            price = priceCoin;
        }

        if (rewardSkill == null && unlockSkill != null)
        {
            rewardType = StoreRewardType.UnlockSkillExtract;
            rewardSkill = unlockSkill;
        }
    }
}
