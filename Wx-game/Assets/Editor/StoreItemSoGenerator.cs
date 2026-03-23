#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class StoreItemSoGenerator
{
    private const string DefaultOutputDir = "Assets/HotUpdate/StoreItems";

    [MenuItem("Tools/Store/Generate Sample Store Items")]
    public static void GenerateSampleStoreItems()
    {
        EnsureDir(DefaultOutputDir);

        // 不依赖 Resources：直接在工程里按名称查找 SkillData 资源
        SkillData thunderBall = FindSkillDataByName("雷球");
        SkillData holySword = FindSkillDataByName("圣剑");

        if (thunderBall == null)
            Debug.LogError("[StoreItemSoGenerator] 未找到 SkillData：雷球（请确认有名为‘雷球’的 SkillData 资产，或改 FindSkillDataByName 的入参）");
        if (holySword == null)
            Debug.LogError("[StoreItemSoGenerator] 未找到 SkillData：圣剑（请确认有名为‘圣剑’的 SkillData 资产，或改 FindSkillDataByName 的入参）");

        CreateUnlockSkillItem(
            assetName: "SI_Unlock_雷球",
            itemId: "unlock_skill_thunder_ball",
            displayName: "雷球（解锁抽取）",
            desc: "永久解锁：升级三选一中可以抽到【雷球】",
            currency: StoreCurrencyType.Coin,
            price: 500,
            skill: thunderBall);

        CreateUnlockSkillItem(
            assetName: "SI_Unlock_圣剑",
            itemId: "unlock_skill_holy_sword",
            displayName: "圣剑（解锁抽取）",
            desc: "永久解锁：升级三选一中可以抽到【圣剑】",
            currency: StoreCurrencyType.Coin,
            price: 800,
            skill: holySword);

        CreateCurrencyExchangeItem(
            assetName: "SI_Diamond_TalentPoints",
            itemId: "diamond_buy_talent_points_5",
            displayName: "钻石购买技能点",
            desc: "获得 5 技能点",
            payCurrency: StoreCurrencyType.Diamond,
            payPrice: 10,
            rewardType: StoreRewardType.AddTalentPoints,
            rewardAmount: 5);

        CreateCurrencyExchangeItem(
            assetName: "SI_Diamond_Coin",
            itemId: "diamond_buy_coin_2000",
            displayName: "钻石购买金币",
            desc: "获得 2000 金币",
            payCurrency: StoreCurrencyType.Diamond,
            payPrice: 10,
            rewardType: StoreRewardType.AddCoin,
            rewardAmount: 2000);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[StoreItemSoGenerator] 已生成示例商品SO到：{DefaultOutputDir}");
    }

    private static SkillData FindSkillDataByName(string assetName)
    {
        // 先按类型查，再按名称筛
        string[] guids = AssetDatabase.FindAssets($"t:{nameof(SkillData)} {assetName}");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            SkillData sd = AssetDatabase.LoadAssetAtPath<SkillData>(path);
            if (sd == null) continue;

            // 兼容：资产文件名 或 SkillData.skillName
            if (sd.name == assetName || sd.skillName == assetName)
                return sd;
        }

        // 实在没有就返回第一个（给用户一个容错）
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            return AssetDatabase.LoadAssetAtPath<SkillData>(path);
        }

        return null;
    }

    private static void CreateUnlockSkillItem(
        string assetName,
        string itemId,
        string displayName,
        string desc,
        StoreCurrencyType currency,
        int price,
        SkillData skill)
    {
        StoreItemData so = ScriptableObject.CreateInstance<StoreItemData>();
        so.itemId = itemId;
        so.displayName = displayName;
        so.description = desc;
        so.icon = skill != null ? skill.icon : null;
        so.currencyType = currency;
        so.price = price;
        so.rewardType = StoreRewardType.UnlockSkillExtract;
        so.rewardSkill = skill;
        so.rewardAmount = 0;
        so.onlyBuyOnce = true;

        CreateOrReplaceAsset(so, Path.Combine(DefaultOutputDir, assetName + ".asset"));
    }

    private static void CreateCurrencyExchangeItem(
        string assetName,
        string itemId,
        string displayName,
        string desc,
        StoreCurrencyType payCurrency,
        int payPrice,
        StoreRewardType rewardType,
        int rewardAmount)
    {
        StoreItemData so = ScriptableObject.CreateInstance<StoreItemData>();
        so.itemId = itemId;
        so.displayName = displayName;
        so.description = desc;
        so.icon = null;
        so.currencyType = payCurrency;
        so.price = payPrice;
        so.rewardType = rewardType;
        so.rewardAmount = rewardAmount;
        so.rewardSkill = null;
        so.onlyBuyOnce = false; // 兑换类一般可重复购买，你可按需求改

        CreateOrReplaceAsset(so, Path.Combine(DefaultOutputDir, assetName + ".asset"));
    }

    private static void EnsureDir(string dir)
    {
        if (AssetDatabase.IsValidFolder(dir)) return;

        string parent = "Assets";
        string[] parts = dir.Replace("\\", "/").Split('/');
        for (int i = 1; i < parts.Length; i++)
        {
            string next = parent + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(parent, parts[i]);
            parent = next;
        }
    }

    private static void CreateOrReplaceAsset(Object asset, string assetPath)
    {
        assetPath = assetPath.Replace("\\", "/");

        // 确保输出目录存在
        string dir = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
        if (!string.IsNullOrEmpty(dir)) EnsureDir(dir);

        Object existing = AssetDatabase.LoadAssetAtPath<Object>(assetPath);
        if (existing != null)
            AssetDatabase.DeleteAsset(assetPath);

        AssetDatabase.CreateAsset(asset, assetPath);
        Debug.Log($"[StoreItemSoGenerator] CreateAsset: {assetPath}");
    }
}
#endif
