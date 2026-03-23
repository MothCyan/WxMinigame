using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GrindingMonster : MonoBehaviour
{
    [Header("刷怪设置")]
    // 刷怪的最小距离
    public float MinSpawnDistance = 5f;
    // 刷怪的最大距离
    public float MaxSpawnDistance = 10f;
    // 刷怪间隔（秒）
    public float SpawnInterval = 1f;
    // 刷怪的敌人池名称
    public string EnemyPoolName = "NormalEnemy";

    [Header("地图边界")]
    public Rect MapBounds = new Rect(0f, 0f, 20f, 20f); // 世界坐标的矩形区域 (xMin, yMin, width, height)

    [Header("刷怪加速设置")]
    // 每次刷怪后间隔缩短的量
    public float SpawnIntervalDecrement = 0.01f;
    // 最小刷怪间隔
    public float MinSpawnInterval = 0.3f;

    [Header("敌人难度曲线")]
    // 每隔多少秒提升一次难度
    public float DifficultyIncreaseInterval = 30f;
    // 每次难度提升的属性倍率增幅
    public float DifficultyMultiplierPerLevel = 0.1f;

    [Header("浮动敌人（5级解锁）")]
    [Tooltip("对象池名称（需与 PoolManager 中注册的一致）")]
    public string FloatingEnemyPoolName = "FloatingEnemy";

    [Tooltip("达到该等级后开始刷浮动敌人（含）")]
    public int FloatingEnemyUnlockLevel = 5;

    [Tooltip("浮动敌人刷怪间隔（秒）")]
    public float FloatingEnemySpawnInterval = 10f;

    [Header("前期节奏（新手期）")]
    [Tooltip("前期持续时间（秒）。在此期间降低刷怪速率并降低敌人血量")]
    public float EarlyGameDuration = 60f;

    [Tooltip("前期刷怪间隔倍率（>1 更慢）。例如 2 表示慢一倍")]
    public float EarlyGameSpawnIntervalMultiplier = 2f;

    [Tooltip("前期敌人血量倍率（0.5 表示减半）")]
    [Range(0.1f, 1f)]
    public float EarlyGameHpMultiplier = 0.75f;

    [Header("前期血量曲线（普通/蝙蝠）")]
    [Tooltip("普通怪：1级血量")]
    public float NormalHpAtLevel1 = 12f;

    [Tooltip("普通怪：5级血量（上限）")]
    public float NormalHpAtLevel5 = 30f;

    [Tooltip("蝙蝠：1级血量")]
    public float BatHpAtLevel1 = 10f;

    [Tooltip("蝙蝠：5级血量（上限）")]
    public float BatHpAtLevel5 = 25f;

    [Header("刷怪加速（基于玩家等级）")]
    [Tooltip("玩家达到该等级后开始加快刷怪节奏")]
    public int SpeedUpSpawnAtPlayerLevel = 3;

    [Tooltip("达到等级后，额外增加的每次刷怪间隔缩短量")]
    public float ExtraSpawnIntervalDecrementAfterLevel = 0.01f;

    [Header("浮动敌人刷新控制")]
    [Tooltip("浮动敌人最小刷新间隔（秒），防止后期刷怪间隔过小导致浮动敌人过密")]
    public float FloatingEnemyMinSpawnInterval = 6f;

    // 游戏进行的累计时间（秒）
    private float elapsedTime = 0f;
    // 浮动敌人计时器
    private float floatingEnemyTimer = 0f;
    private float _lastWaitInterval = 0f;

    private void Start()
    {
        StartCoroutine(SpawnRoutine());
    }

    private int GetPlayerLevel()
    {
        // 以局内等级为准
        if (PlayerExp.Instance != null)
            return PlayerExp.Instance.Level;
        return 1;
    }

    private IEnumerator SpawnRoutine()
    {
        elapsedTime = 0f;
        floatingEnemyTimer = 0f;
        _lastWaitInterval = 0f;
        while (true)
        {
            int playerLevel = GetPlayerLevel();

            // 3级后：不再套用前期慢速倍率
            bool isEarlySlow = elapsedTime < EarlyGameDuration && playerLevel < SpeedUpSpawnAtPlayerLevel;

            float waitInterval = SpawnInterval;
            if (isEarlySlow)
                waitInterval *= EarlyGameSpawnIntervalMultiplier;

            _lastWaitInterval = waitInterval;

            yield return new WaitForSeconds(waitInterval);
            elapsedTime += waitInterval;

            if (!PoolManager.Instance.CanGetObj) continue;

            // 常规刷怪（普通 + 蝙蝠）
            SpawnEnemy();

            // 3级后：加快刷怪（更快把 SpawnInterval 往 MinSpawnInterval 压）
            float decrement = SpawnIntervalDecrement;
            if (playerLevel >= SpeedUpSpawnAtPlayerLevel)
                decrement += ExtraSpawnIntervalDecrementAfterLevel;

            SpawnInterval = Mathf.Max(MinSpawnInterval, SpawnInterval - decrement);

            // 浮动敌人：5级后刷新
            TrySpawnFloatingEnemy();
        }
    }

    private float GetHpMultiplier(int difficulty)
    {
        // 难度倍率
        float difficultyMultiplier = 1f + difficulty * DifficultyMultiplierPerLevel;

        // 前期血量减半
        if (elapsedTime < EarlyGameDuration)
            difficultyMultiplier *= EarlyGameHpMultiplier;

        return difficultyMultiplier;
    }

    private float GetSpawnHp(BaseEnemy baseEnemy, float hpMultiplier)
    {
        if (baseEnemy == null || baseEnemy.enemyData == null)
            return 0f;

        // 注意：不要修改 enemyData.MaxHP（ScriptableObject 资源），否则会导致越刷越高/污染资产。
        return baseEnemy.enemyData.MaxHP * hpMultiplier;
    }

    private float GetEarlyHpByLevel(bool isBat, int level)
    {
        // 只对 1~5 级做曲线
        int lv = Mathf.Clamp(level, 1, 5);
        float t = (lv - 1) / 4f; // 1->0, 5->1

        if (isBat)
            return Mathf.Lerp(BatHpAtLevel1, BatHpAtLevel5, t);

        return Mathf.Lerp(NormalHpAtLevel1, NormalHpAtLevel5, t);
    }

    private void ApplyHpToSpawnedEnemy(GameObject obj, float hpMultiplier)
    {
        if (obj == null) return;

        BaseEnemy baseEnemy = obj.GetComponent<BaseEnemy>();
        if (baseEnemy == null || baseEnemy.enemyData == null) return;

        float hp = GetSpawnHp(baseEnemy, hpMultiplier);

        // 设置实例 HP
        baseEnemy.CurrentHP = hp;

        // 同步 FSM 黑板（如果已经初始化过 FSM）
        if (baseEnemy.fSM != null)
            baseEnemy.fSM.SetBlackboardValue<float>("HP", hp);
        else
        {
            FSM fsm = obj.GetComponent<FSM>();
            if (fsm != null)
                fsm.SetBlackboardValue<float>("HP", hp);
        }
    }

    private void SpawnEnemy()
    {
        Vector3 spawnPos;
        int attempts = 0;
        const int maxAttempts = 10; // 防止无限循环

        do
        {
            // 随机距离（在 Min ~ Max 之间）
            float distance = Random.Range(MinSpawnDistance, MaxSpawnDistance);

            // 随机选择 X 或 Y 轴偏移方向，正负随机
            Vector2 spawnOffset;
            float sign = Random.value > 0.5f ? 1f : -1f;
            if (Random.value > 0.5f)
                spawnOffset = new Vector2(sign * distance, Random.Range(-distance, distance));
            else
                spawnOffset = new Vector2(Random.Range(-distance, distance), sign * distance);

            spawnPos = transform.position + (Vector3)spawnOffset;
            attempts++;
        } while (!IsWithinBounds(spawnPos) && attempts < maxAttempts);

        if (attempts >= maxAttempts)
        {
            Debug.LogWarning("[GrindingMonster] 无法在边界内找到合适位置，跳过刷怪");
            return;
        }

        // 计算当前难度等级（每 DifficultyIncreaseInterval 秒提升一次）
        int difficulty = (int)(elapsedTime / DifficultyIncreaseInterval);
        int level = difficulty + 1;
        float hpMultiplier = GetHpMultiplier(difficulty);

        // 刷普通敌人
        GameObject enemy = PoolManager.Instance.GetObj(EnemyPoolName);
        if (enemy != null)
        {
            enemy.transform.position = spawnPos;

            // 1~5 级：强制血量曲线（12 -> 30）
            if (level <= 5)
            {
                BaseEnemy baseEnemy = enemy.GetComponent<BaseEnemy>();
                if (baseEnemy != null)
                {
                    float hp = GetEarlyHpByLevel(isBat: false, level);
                    baseEnemy.CurrentHP = hp;
                    FSM fsm = enemy.GetComponent<FSM>();
                    if (fsm != null) fsm.SetBlackboardValue<float>("HP", hp);
                }
            }
            else
            {
                ApplyHpToSpawnedEnemy(enemy, hpMultiplier);
            }
        }

        // 刷蝙蝠
        GameObject bat = PoolManager.Instance.GetObj("Bat");
        if (bat != null)
        {
            Vector3 batPos;
            attempts = 0;
            do
            {
                // Bat 单独随机一个坐标
                float batDistance = Random.Range(MinSpawnDistance, MaxSpawnDistance);
                float batSign = Random.value > 0.5f ? 1f : -1f;
                Vector2 batOffset;
                if (Random.value > 0.5f)
                    batOffset = new Vector2(batSign * batDistance, Random.Range(-batDistance, batDistance));
                else
                    batOffset = new Vector2(Random.Range(-batDistance, batDistance), batSign * batDistance);
                batPos = transform.position + (Vector3)batOffset;
                attempts++;
            } while (!IsWithinBounds(batPos) && attempts < maxAttempts);

            if (attempts < maxAttempts)
            {
                bat.transform.position = batPos;

                // 1~5 级：强制血量曲线（10 -> 25）
                if (level <= 5)
                {
                    BaseEnemy batEnemy = bat.GetComponent<BaseEnemy>();
                    if (batEnemy != null)
                    {
                        float hp = GetEarlyHpByLevel(isBat: true, level);
                        batEnemy.CurrentHP = hp;
                        FSM fsm = bat.GetComponent<FSM>();
                        if (fsm != null) fsm.SetBlackboardValue<float>("HP", hp);
                    }
                }
                else
                {
                    ApplyHpToSpawnedEnemy(bat, hpMultiplier);
                }
            }
        }
    }

    private void TrySpawnFloatingEnemy()
    {
        // 计算当前难度等级（每 DifficultyIncreaseInterval 秒提升一次）
        int difficulty = (int)(elapsedTime / DifficultyIncreaseInterval);
        int level = difficulty + 1;

        if (level < FloatingEnemyUnlockLevel)
            return;

        // 关键修复：按真实时间累加（waitInterval），而不是按 SpawnInterval 累加
        floatingEnemyTimer += Mathf.Max(0f, _lastWaitInterval);

        float targetInterval = Mathf.Max(FloatingEnemyMinSpawnInterval, FloatingEnemySpawnInterval);
        if (floatingEnemyTimer < targetInterval)
            return;

        floatingEnemyTimer = 0f;

        if (!PoolManager.Instance.CanGetObj)
            return;

        Vector3 spawnPos;
        int attempts = 0;
        const int maxAttempts = 10;
        do
        {
            float distance = Random.Range(MinSpawnDistance, MaxSpawnDistance);
            Vector2 spawnOffset;
            float sign = Random.value > 0.5f ? 1f : -1f;
            if (Random.value > 0.5f)
                spawnOffset = new Vector2(sign * distance, Random.Range(-distance, distance));
            else
                spawnOffset = new Vector2(Random.Range(-distance, distance), sign * distance);

            spawnPos = transform.position + (Vector3)spawnOffset;
            attempts++;
        } while (!IsWithinBounds(spawnPos) && attempts < maxAttempts);

        if (attempts >= maxAttempts)
            return;

        float hpMultiplier = GetHpMultiplier(difficulty);

        GameObject floatingEnemy = PoolManager.Instance.GetObj(FloatingEnemyPoolName);
        if (floatingEnemy != null)
        {
            floatingEnemy.transform.position = spawnPos;
            ApplyHpToSpawnedEnemy(floatingEnemy, hpMultiplier);
        }
    }

    private bool IsWithinBounds(Vector3 pos)
    {
        return pos.x >= MapBounds.xMin && pos.x <= MapBounds.xMax &&
               pos.y >= MapBounds.yMin && pos.y <= MapBounds.yMax;
    }

    // 在 Scene 视图中可视化刷怪范围
    private void OnDrawGizmos()
    {
        // 画圆形范围
        Gizmos.color = Color.green;
        DrawCircle(transform.position, MinSpawnDistance);
        Gizmos.color = Color.red;
        DrawCircle(transform.position, MaxSpawnDistance);

        // 画矩形边界
        Gizmos.color = Color.blue;
        DrawRect(MapBounds);
    }

    private void DrawCircle(Vector3 center, float radius)
    {
        int segments = 36;
        float angleStep = 360f / segments;
        Vector3 prevPoint = center + new Vector3(radius, 0, 0);
        for (int i = 1; i <= segments; i++)
        {
            float rad = i * angleStep * Mathf.Deg2Rad;
            Vector3 newPoint = center + new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, 0);
            Gizmos.DrawLine(prevPoint, newPoint);
            prevPoint = newPoint;
        }
    }

    private void DrawRect(Rect rect)
    {
        Vector3 bottomLeft = new Vector3(rect.xMin, rect.yMin, 0);
        Vector3 bottomRight = new Vector3(rect.xMax, rect.yMin, 0);
        Vector3 topRight = new Vector3(rect.xMax, rect.yMax, 0);
        Vector3 topLeft = new Vector3(rect.xMin, rect.yMax, 0);

        Gizmos.DrawLine(bottomLeft, bottomRight);
        Gizmos.DrawLine(bottomRight, topRight);
        Gizmos.DrawLine(topRight, topLeft);
        Gizmos.DrawLine(topLeft, bottomLeft);
    }
}
