using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 浮动敌人移动状态
/// 特点：敌人在向玩家移动时会上下浮动
/// </summary>
public class FloatingEnemyMove : State
{
    // 敌人移动速度
    public float MoveSpeed = 2.5f;

    [Header("朝向")]
    [Tooltip("若精灵默认面向左边，请勾选此项（会反转翻转规则）")]
    public bool SpriteFacesLeftByDefault = false;
    
    public void ChooseState(FSM fsm, StateType stateType)
    {

    }

    public void OnEnter(FSM fsm)
    {
        fsm.GetComponent<Collider2D>().enabled = true;
        fsm.OnValueChanged += OnValueChanged;
    }

    public void OnExit(FSM fsm)
    {
        fsm.OnValueChanged -= OnValueChanged;
    }

    public void OnUpdate(FSM fsm)
    {
        // 获取敌人的 Transform
        Transform enemyTransform = fsm.GetComponent<Transform>();

        // 获取玩家位置
        Vector2 playerPos = PlayerMove.PlayerPosition;

        // 正常追踪：X/Y 都朝向玩家
        Vector2 direction = (playerPos - (Vector2)enemyTransform.position).normalized;

        // 移动
        enemyTransform.position += (Vector3)direction * MoveSpeed * Time.deltaTime;

        // 根据移动方向翻转 X 轴（修正反向问题）
        if (direction.x != 0f)
        {
            float absX = Mathf.Abs(enemyTransform.localScale.x);
            float sign = (direction.x >= 0f) ? 1f : -1f;

            // 默认：direction.x > 0 表示朝右（+X）
            // 若美术资源默认面朝左，则反转
            if (SpriteFacesLeftByDefault) sign *= -1f;

            enemyTransform.localScale = new Vector3(absX * sign, enemyTransform.localScale.y, enemyTransform.localScale.z);
        }
    }
    
    public void OnValueChanged(FSM fsm)
    {
        fsm.GetBlackboardValue<float>("HP", out float hp);
        if (hp <= 0)
        {
            fsm.ChangeState(StateType.Dead);
        }
    }
}
