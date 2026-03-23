using DG.Tweening;
using UnityEngine;

/// <summary>
/// 血量道具吸附脚本（模仿 ItemAttractor）
/// 由 PlayerItemDetector 检测到后调用 StartMove
/// 飞到玩家附近后恢复血量并回收对象池
/// </summary>
public class HpItemAttractor : MonoBehaviour, IRecycle
{
    [Header("对象池键名（对应 PoolManager 中注册的名称）")]
    public string poolKey = "HpItem";

    [Header("恢复血量")]
    public int healValue = 10;

    [Header("回收半径")]
    public float collectRadius = 1.5f;

    [Header("DOTween 吸附参数")]
    [Tooltip("每次 DoMove 的持续时间（越小越快追）")]
    public float moveDuration = 0.3f;

    private bool _moving = false;

    public void OnEnter()
    {
        _moving = false;
        // 避免 GetObj 先 SetActive(true) 导致闪现
        transform.position = new Vector3(-99999f, -99999f, 0f);
    }

    public void OnExit()
    {
        DOTween.Kill(transform);
        _moving = false;
    }

    private void OnDisable()
    {
        DOTween.Kill(transform);
        _moving = false;
    }

    // 由 PlayerItemDetector 调用
    public void StartMove()
    {
        if (_moving) return;
        _moving = true;
        MoveToPlayer();
    }

    private void MoveToPlayer()
    {
        DOTween.Kill(transform);
        transform.DOMove(PlayerMove.PlayerPosition, moveDuration)
                 .SetEase(Ease.InQuad)
                 .OnComplete(() =>
                 {
                     float dist = Vector2.Distance(transform.position, PlayerMove.PlayerPosition);
                     if (dist < collectRadius)
                     {
                         // 按玩家等级动态调整拾取回血数值
                         int finalHeal = healValue;
                         int level = PlayerExp.Instance != null ? PlayerExp.Instance.Level : 1;
                         if (level >= 10) finalHeal = 5;
                         else if (level >= 5) finalHeal = 7;

                         PlayerHp hp = FindObjectOfType<PlayerHp>();
                         hp?.Heal(finalHeal);
                         PoolManager.Instance.RecycleObj(poolKey, gameObject);
                     }
                     else
                     {
                         MoveToPlayer();
                     }
                 });
    }
}
