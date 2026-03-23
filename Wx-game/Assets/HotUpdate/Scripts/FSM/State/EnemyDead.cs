using System.Collections;
using UnityEngine;

public class EnemyDead : State
{
    
    public void ChooseState(FSM fsm, StateType stateType)
    {

    }

    public void OnEnter(FSM fsm)
    {
        fsm.GetComponent<Collider2D>().enabled = false;
        fsm.StartCoroutine(DeadRoutine(fsm));
    }

    private IEnumerator DeadRoutine(FSM fsm)
    {
        yield return new WaitForSeconds(0f);

        // 本局累计局外经验（回主菜单后提交到 OutGameProgression）
        if (CurrencyData.Instance != null)
            CurrencyData.Instance.AddOutExpThisRun(10);

        // 击杀奖励 1-3 金币（只记数值，不生成金币物体）
        if (CurrencyData.Instance != null)
            CurrencyData.Instance.AddCoinThisRun(Random.Range(1, 4));

        // 记录击杀数
        if (InGameRunData.Instance != null)
            InGameRunData.Instance.AddKillCount();

        // 掉落经验球
        GameObject expOrb = PoolManager.Instance.GetObj("ExpOrb");
        if (expOrb != null)
            expOrb.transform.position = fsm.transform.position;

        // 10% 概率掉落血量道具
        if (Random.value <= 0.1f)
        {
            GameObject hpItem = PoolManager.Instance.GetObj("HpItem");
            if (hpItem != null)
                hpItem.transform.position = fsm.transform.position;
        }

        // 回收敌人对象
        PoolManager.Instance.RecycleObj("NormalEnemy", fsm.gameObject);
    }

    public void OnExit(FSM fsm) { }

    public void OnUpdate(FSM fsm)
    {

    }
}
