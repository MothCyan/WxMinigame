using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Cinemachine;

/// <summary>
/// 玩家血量管理脚本
/// 挂在玩家 GameObject 上
/// </summary>
public class PlayerHp : MonoBehaviour
{
    [Header("基础属性")]
    public int maxHp = 100;
    public int currentHp;

    [Header("血条 UI")]
    [Tooltip("Image 的 ImageType 设为 Filled，Fill Method 设为 Horizontal")]
    public Image hpBarImage;

    [Header("无敌帧")]
    public float invincibleDuration = 1f;
    private float _invincibleTimer = 0f;

    [Header("碰撞伤害")]
    [Tooltip("碰到敌人每次受到的固定伤害")]
    public int contactDamage = 10;

    [Header("等级伤害递增")]
    [Tooltip("按局内等级递增的受伤值：1级=Base，MaxLevel=Max。")]
    public bool useLevelScaledDamage = true;
    [Tooltip("1级受到的基础伤害")]
    public int baseDamageAtLevel1 = 10;
    [Tooltip("达到 maxDamageLevel 时的伤害上限")]
    public int maxDamageAtMaxLevel = 30;
    [Tooltip("达到上限伤害的等级（含）。例如 15 表示 15 级到达 maxDamageAtMaxLevel")]
    public int maxDamageLevel = 15;

    private int GetScaledDamage(int rawDamage)
    {
        if (!useLevelScaledDamage) return rawDamage;

        int level = PlayerExp.Instance != null ? PlayerExp.Instance.Level : 1;
        int lv = Mathf.Clamp(level, 1, Mathf.Max(1, maxDamageLevel));

        // 约定：当传入的是“基础伤害”（通常是 contactDamage），用 baseDamageAtLevel1 替换 rawDamage。
        // 这样你改 contactDamage 也不会引入两套来源。
        int baseDmg = baseDamageAtLevel1;

        if (maxDamageLevel <= 1) return maxDamageAtMaxLevel;

        float t = (lv - 1f) / (maxDamageLevel - 1f);
        int scaled = Mathf.RoundToInt(Mathf.Lerp(baseDmg, maxDamageAtMaxLevel, t));
        return Mathf.Max(0, scaled);
    }

    [Header("受伤抖动")]
    [Tooltip("场景中的 CinemachineVirtualCamera")]
    public CinemachineVirtualCamera virtualCamera;
    public float shakeAmplitude = 3f;
    public float shakeFrequency = 3f;
    public float shakeDuration = 0.2f;
    private float _shakeTimer = 0f;
    private CinemachineBasicMultiChannelPerlin _perlin;

    [Header("受伤红色暗角")]
    [Tooltip("暗角最大透明度")]
    [Range(0f, 1f)] public float vignetteMaxAlpha = 0.5f;
    [Tooltip("淡出持续时间（秒）")]
    public float vignetteFadeTime = 0.5f;
    private float _vignetteTimer = 0f;
    private float _currentAlpha  = 0f;
    private Image _vignetteImage; // 运行时自动创建

    [Header("事件回调")]
    public UnityEvent<int, int> onHpChanged;
    public UnityEvent onDead;

    public bool IsDead       => currentHp <= 0;
    public bool IsInvincible => _invincibleTimer > 0f;

    void Start()
    {
        currentHp = maxHp;

        // 缓存 Perlin Noise 组件用于抖动
        if (virtualCamera != null)
            _perlin = virtualCamera.GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>();

        // 初始不抖
        if (_perlin != null)
        {
            _perlin.m_AmplitudeGain = 0f;
            _perlin.m_FrequencyGain = 0f;
        }

        // 动态创建红色暗角 Image（找场景中的 Canvas，自动挂上去）
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas != null)
        {
            GameObject go = new GameObject("HitVignette", typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            go.transform.SetAsLastSibling();

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _vignetteImage = go.GetComponent<Image>();
            _vignetteImage.color = new Color(0.8f, 0f, 0f, 0f);
            _vignetteImage.raycastTarget = false;

            // 不需要 Sprite，直接用纯色（全屏红色半透明遮罩）
        }

        RefreshBar();
        onHpChanged?.Invoke(currentHp, maxHp);
    }

    void OnDestroy()
    {
        if (_vignetteImage != null)
            Destroy(_vignetteImage.gameObject);
    }

    void Update()
    {
        if (_invincibleTimer > 0f)
            _invincibleTimer -= Time.deltaTime;

        // 抖动计时归零后停止
        if (_shakeTimer > 0f)
        {
            _shakeTimer -= Time.deltaTime;
            if (_shakeTimer <= 0f && _perlin != null)
            {
                _perlin.m_AmplitudeGain = 0f;
                _perlin.m_FrequencyGain = 0f;
            }
        }

        // 红色暗角淡出
        if (_vignetteTimer > 0f && _vignetteImage != null)
        {
            _vignetteTimer -= Time.deltaTime;
            float alpha = Mathf.Clamp01(_vignetteTimer / vignetteFadeTime) * vignetteMaxAlpha;
            _vignetteImage.color = new Color(0.8f, 0f, 0f, alpha);
        }
    }

    private void RefreshBar()
    {
        if (hpBarImage != null)
            hpBarImage.fillAmount = maxHp > 0 ? (float)currentHp / maxHp : 0f;
    }

    /// <summary>受到伤害</summary>
    public void TakeDamage(int damage)
    {
        if (IsDead || IsInvincible) return;

        damage = GetScaledDamage(damage);
        currentHp = Mathf.Max(0, currentHp - damage);
        _invincibleTimer = invincibleDuration;

        // 触发屏幕抖动
        if (_perlin != null)
        {
            _perlin.m_AmplitudeGain = shakeAmplitude;
            _perlin.m_FrequencyGain = shakeFrequency;
            _shakeTimer = shakeDuration;
        }

        // 触发红色暗角
        if (_vignetteImage != null)
        {
            _vignetteImage.color = new Color(0.8f, 0f, 0f, vignetteMaxAlpha);
            _vignetteTimer = vignetteFadeTime;
        }

        RefreshBar();
        onHpChanged?.Invoke(currentHp, maxHp);

        if (currentHp <= 0)
            Dead();
    }

    /// <summary>回复血量</summary>
    public void Heal(int amount)
    {
        if (IsDead) return;
        currentHp = Mathf.Min(maxHp, currentHp + amount);
        RefreshBar();
        onHpChanged?.Invoke(currentHp, maxHp);
    }

    /// <summary>增加最大血量</summary>
    public void AddMaxHp(int amount, bool healToFull = false)
    {
        maxHp += amount;
        if (healToFull) currentHp = maxHp;
        RefreshBar();
        onHpChanged?.Invoke(currentHp, maxHp);
    }

    /// <summary>重置血量到满（每局开始时调用）</summary>
    public void ResetHp()
    {
        currentHp = maxHp;
        _invincibleTimer = 0f;
        RefreshBar();
        onHpChanged?.Invoke(currentHp, maxHp);
    }

    private void Dead()
    {
        Debug.Log("[PlayerHp] 玩家死亡");
        UIManager.Instance.ShowPanel("GameOverPanel"); // 显示面板，面板会删除管理器
        Time.timeScale = 0f; // 暂停时间
        onDead?.Invoke();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Enemy"))
            TakeDamage(contactDamage);
    }
}
