using UnityEngine;

/// <summary>
/// 浮动敌人（FloatingEnemy）
/// 特点：在向角色移动时会做轻微的上下浮动动作
/// 用途：增加敌人类型多样性
/// </summary>
public class FloatingEnemy : BaseEnemy
{
    /// <summary>浮动幅度（上下摆动的距离）</summary>
    [SerializeField] private float floatAmplitude = 0.5f;
    
    /// <summary>浮动速度（摆动的快慢）</summary>
    [SerializeField] private float floatSpeed = 3f;
    
    /// <summary>移动速度</summary>
    [SerializeField] private float moveSpeed = 2.5f;
    
    /// <summary>初始 Y 坐标（用于计算浮动）</summary>
    private float baseYPosition;
    
    private void Start()
    {
        // 记录初始位置的 Y 坐标作为浮动的基准
        baseYPosition = transform.position.y;
    }
    
    /// <summary>
    /// 移动逻辑（应在 FSM 的 EnemyMove 状态中调用）
    /// 这个方法可以替代 EnemyMove 的标准移动，或者在 EnemyMove 中额外调用
    /// </summary>
    public void FloatingMove()
    {
        // 获取玩家位置
        Vector2 playerPos = PlayerMove.PlayerPosition;
        
        // 计算朝向玩家的方向（仅水平方向）
        Vector2 direction = (playerPos - (Vector2)transform.position).normalized;
        
        // 水平移动
        Vector3 newPos = transform.position + (Vector3)direction * moveSpeed * Time.deltaTime;
        
        // 计算浮动 Y 值（使用 Sin 波形）
        float floatY = baseYPosition + Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
        
        // 应用浮动 Y 坐标
        newPos.y = floatY;
        
        transform.position = newPos;
        
        // 根据移动方向翻转 X 轴
        if (direction.x > 0)
            transform.localScale = new Vector3(-Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
        else if (direction.x < 0)
            transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
    }
}
