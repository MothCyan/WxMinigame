using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 商店商品条目视图（一个格子）。
/// 购买逻辑收敛在本类中：点击购买 -> TryBuy -> 更新自身状态。
/// </summary>
public class StoreItemView : MonoBehaviour
{
    public Image icon;
    public TextMeshProUGUI textName;
    public TextMeshProUGUI textDesc;
    public TextMeshProUGUI textPrice;
    public Button btnBuy;

    [Header("可选：提示文本（不填则 Debug.Log）")]
    public TextMeshProUGUI textTip;

    private StoreItemData _item;

    public void Bind(StoreItemData item)
    {
        _item = item;

        if (_item == null)
        {
            if (icon != null) icon.sprite = null;
            if (textName != null) textName.text = string.Empty;
            if (textDesc != null) textDesc.text = string.Empty;
            if (textPrice != null) textPrice.text = string.Empty;
            if (btnBuy != null)
            {
                btnBuy.onClick.RemoveAllListeners();
                btnBuy.interactable = false;
            }
            return;
        }

        // 兼容旧字段
        _item.ApplyLegacyFallbackIfNeeded();

        if (icon != null) icon.sprite = _item.icon;
        if (textName != null) textName.text = string.IsNullOrEmpty(_item.displayName) ? _item.name : _item.displayName;
        if (textDesc != null) textDesc.text = _item.description;

        // 价格显示：金币 / 钻石
        if (textPrice != null)
        {
            string currency = _item.currencyType == StoreCurrencyType.Diamond ? "钻石" : "金币";
            textPrice.text = $"{_item.price} {currency}";
        }

        if (btnBuy != null)
        {
            btnBuy.onClick.RemoveAllListeners();
            btnBuy.onClick.AddListener(OnClickBuy);
        }

        RefreshBoughtState();
    }

    private void OnClickBuy()
    {
        if (_item == null) return;

        bool ok = StoreUnlockService.TryBuy(_item, out string reason);
        if (!ok)
        {
            ShowTip(string.IsNullOrEmpty(reason) ? "购买失败" : reason);
            RefreshBoughtState();
            return;
        }

        ShowTip($"购买成功：{(string.IsNullOrEmpty(_item.displayName) ? _item.name : _item.displayName)}");
        RefreshBoughtState();
    }

    private void RefreshBoughtState()
    {
        if (_item == null || btnBuy == null) return;

        // 只对“限购一次”的商品进行持久化购买判断
        bool bought = _item.onlyBuyOnce && StoreUnlockService.IsBought(_item.itemId);

        btnBuy.interactable = !bought;
    }

    private void ShowTip(string msg)
    {
        if (textTip != null)
            textTip.text = msg;
        else
            Debug.Log($"[StoreItemView] {msg}");
    }
}
