using DG.Tweening;
using UnityEngine;

/// <summary>
/// 道具/经验球吸附脚本
/// 挂在经验球等可拾取物体的 GameObject 上
/// 不自行检测玩家距离，由 PlayerItemDetector 主动调用 TryAttract / Collect
/// </summary>
public class ItemAttractor : MonoBehaviour, IRecycle
{
    [Header("对象池键名（对应 PoolManager 中注册的名称）")]
    public string poolKey = "ExpOrb";

    [Header("经验值")]
    public int expValue = 10;

    [Header("回收半径")]
    public float collectRadius = 1.5f;

    [Header("DOTween 吸附参数")]
    [Tooltip("每次 DoMove 的持续时间（越小越快追）")]
    public float moveDuration = 0.3f;

    private bool _moving = false;

    // ── IRecycle 接口 ────────────────────────────────────────────
    /// <summary>从对象池取出时调用，重置状态</summary>
    public void OnEnter()
    {
        _moving = false;
        // GetObj 内部先 SetActive(true) 再调 OnEnter，此时位置还没赋值
        // 先藏到屏幕外，避免在调用方设置 position 之前渲染出来
        transform.position = new Vector3(-99999f, -99999f, 0f);
    }

    /// <summary>回收回对象池时调用，清理 Tween</summary>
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

    // ── Unity 回调 ──────────────────────────────────────────────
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
                         PlayerExp.Instance?.GainExp(expValue);
                         PoolManager.Instance.RecycleObj(poolKey, gameObject);
                     }
                     else
                     {
                         MoveToPlayer(); // 玩家跑远了继续追
                     }
                 });
    }
}
