using UnityEngine;

/// <summary>
/// 商店解锁服务：负责“是否已购买”的存档，以及把技能从默认不可抽取变为可抽取。
/// </summary>
public static class StoreUnlockService
{
    private const string PrefPrefix = "Store_Bought_";

    private static string GetBoughtKey(string itemId) => PrefPrefix + itemId;

    public static bool IsBought(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return false;
        return PlayerPrefs.GetInt(GetBoughtKey(itemId), 0) == 1;
    }

    public static void MarkBought(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return;
        PlayerPrefs.SetInt(GetBoughtKey(itemId), 1);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 尝试购买：金币足够则扣除并永久解锁。
    /// 返回 true 表示购买成功。
    /// </summary>
    public static bool TryBuy(StoreItemData item, out string reason)
    {
        reason = string.Empty;
        if (item == null)
        {
            reason = "商品为空";
            return false;
        }

        // 兼容旧字段
        item.ApplyLegacyFallbackIfNeeded();

        if (string.IsNullOrEmpty(item.itemId))
        {
            reason = "itemId 为空（无法存档）";
            return false;
        }

        // 已购买
        if (item.onlyBuyOnce && IsBought(item.itemId))
        {
            reason = "已购买";
            return false;
        }

        if (CurrencyData.Instance == null)
        {
            reason = "CurrencyData 不存在";
            return false;
        }

        // ===== 扣费 =====
        switch (item.currencyType)
        {
            case StoreCurrencyType.Coin:
                if (CurrencyData.Instance.Coin < item.price) { reason = "金币不足"; return false; }
                CurrencyData.Instance.AddCoin(-item.price);
                break;

            case StoreCurrencyType.Diamond:
                if (CurrencyData.Instance.Diamond < item.price) { reason = "钻石不足"; return false; }
                CurrencyData.Instance.AddDiamond(-item.price);
                break;
        }

        // ===== 发奖 =====
        switch (item.rewardType)
        {
            case StoreRewardType.UnlockSkillExtract:
            {
                if (item.rewardSkill == null) { reason = "未配置 rewardSkill"; return false; }
                item.rewardSkill.CanExtractInStart = true;

                // 运行时同步，保证本次立刻生效
                if (SkillManager.Instance != null)
                {
                    BaseSkill skill = SkillManager.Instance.GetSkill(item.rewardSkill);
                    if (skill != null) skill.CanExtract = true;
                }
                break;
            }

            case StoreRewardType.UnlockInitialSkill:
            {
                // 这里只负责“永久解锁标记”，具体开局如何给技能你后面接入。
                // 先用 PlayerPrefs 记录，Key 规则：InitialSkill_Unlocked_{skillId}
                if (item.rewardSkill == null) { reason = "未配置 rewardSkill"; return false; }
                PlayerPrefs.SetInt($"InitialSkill_Unlocked_{item.rewardSkill.id}", 1);
                PlayerPrefs.Save();
                break;
            }

            case StoreRewardType.AddCoin:
                CurrencyData.Instance.AddCoin(Mathf.Max(0, item.rewardAmount));
                break;

            case StoreRewardType.AddDiamond:
                CurrencyData.Instance.AddDiamond(Mathf.Max(0, item.rewardAmount));
                break;

            case StoreRewardType.AddTalentPoints:
                CurrencyData.Instance.AddTalentPoints(Mathf.Max(0, item.rewardAmount));
                break;
        }

        MarkBought(item.itemId);
        return true;
    }
}
