using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 敌人逻辑
/// 管理敌人状态、行动模式（杀戮尖塔式）
/// </summary>
public class Enemy
{
    private EnemyConfigSO _config;
    private int _currentHP;
    private int _currentActionIndex = 0; // 当前行动在序列中的索引
    
    // 状态效果（可扩展）
    private Dictionary<string, int> _buffs = new Dictionary<string, int>(); // buff名称 -> 剩余回合数
    
    // 当前意图（下回合要执行的行动）
    public EnemyActionPattern CurrentIntent { get; private set; }
    
    // 事件
    public event Action<int, int> OnHPChanged; // current, max
    public event Action OnDeath;
    public event Action<EnemyActionPattern> OnIntentChanged; // 意图变化
    
    public string Name => _config.enemyName;
    public int MaxHP => _config.maxHP;
    public int CurrentHP => _currentHP;
    public bool IsDead => _currentHP <= 0;
    public float HealthPercent => MaxHP > 0 ? (float)_currentHP / MaxHP : 0f;
    
    public Enemy(EnemyConfigSO config)
    {
        _config = config;
        _currentHP = config.maxHP;
        
        // 初始化第一个意图
        PrepareNextIntent();
    }
    
    /// <summary>
    /// 准备下一回合的意图（在敌人行动后调用）
    /// </summary>
    public void PrepareNextIntent()
    {
        if (_config.actionPattern == null || _config.actionPattern.Count == 0)
        {
            Debug.LogError($"敌人 {_config.enemyName} 没有配置行动模式！");
            CurrentIntent = null;
            return;
        }
        
        // 循环执行行动序列
        CurrentIntent = _config.actionPattern[_currentActionIndex];
        _currentActionIndex = (_currentActionIndex + 1) % _config.actionPattern.Count;
        
        OnIntentChanged?.Invoke(CurrentIntent);
        
        if (_config.debugActions)
        {
            Debug.Log($"[敌人] {_config.enemyName} 下回合意图: {CurrentIntent.actionType} (数值: {CurrentIntent.value})");
        }
    }
    
    /// <summary>
    /// 执行当前意图（在敌人回合调用）
    /// </summary>
    /// <param name="player">玩家状态（用于造成伤害等）</param>
    /// <returns>行动结果</returns>
    public EnemyActionResult ExecuteIntent(PlayerState player)
    {
        if (CurrentIntent == null || IsDead)
        {
            return new EnemyActionResult { success = false };
        }
        
        var result = new EnemyActionResult
        {
            success = true,
            actionType = CurrentIntent.actionType,
            value = CurrentIntent.value,
            description = CurrentIntent.intentDescription
        };
        
        // 根据行动类型执行
        switch (CurrentIntent.actionType)
        {
            case EnemyActionType.Attack:
            case EnemyActionType.HeavyAttack:
                player.TakeDamage(CurrentIntent.value);
                result.damageDealt = CurrentIntent.value;
                break;
                
            case EnemyActionType.MultiAttack:
                // 多段攻击：由 BattleManager 在动画回调中逐次调用 ExecuteSingleHit
                // 这里只记录总伤害，不实际造成
                result.damageDealt = CurrentIntent.value * CurrentIntent.hitCount;
                result.hitCount = CurrentIntent.hitCount;
                result.damagePerHit = CurrentIntent.value;
                // 注意：实际伤害在 BattleManager 的 onHit 回调中造成
                break;
                
            case EnemyActionType.Buff:
                // 给自己加Buff（可扩展）
                if (CurrentIntent.applyBuffToSelf)
                {
                    ApplyBuff("attack_bonus", CurrentIntent.buffDuration);
                }
                break;
                
            case EnemyActionType.Debuff:
                // 给玩家加Debuff（可扩展）
                // TODO: 实现Debuff系统
                break;
                
            case EnemyActionType.Block:
                // 格挡（可扩展为护盾系统）
                break;
        }
        
        if (_config.debugActions)
        {
            Debug.Log($"[敌人] {_config.enemyName} 执行: {CurrentIntent.actionType} -> 造成伤害: {result.damageDealt}");
        }
        
        return result;
    }
    
    /// <summary>
    /// 执行单次攻击伤害（多段攻击时由 BattleManager 在动画回调中调用）
    /// </summary>
    /// <param name="player">玩家状态</param>
    /// <returns>本次造成的伤害</returns>
    public int ExecuteSingleHit(PlayerState player)
    {
        if (CurrentIntent == null || IsDead) return 0;
        
        int damage = CurrentIntent.value;
        player.TakeDamage(damage);
        
        if (_config.debugActions)
        {
            Debug.Log($"[敌人] {_config.enemyName} 多段攻击命中! 伤害: {damage}");
        }
        
        return damage;
    }
    
    /// <summary>
    /// 受到伤害
    /// </summary>
    public void TakeDamage(int damage)
    {
        if (IsDead) return;
        
        _currentHP = Mathf.Max(0, _currentHP - damage);
        OnHPChanged?.Invoke(_currentHP, MaxHP);
        
        if (IsDead)
        {
            OnDeath?.Invoke();
        }
    }
    
    /// <summary>
    /// 应用Buff（可扩展）
    /// </summary>
    private void ApplyBuff(string buffName, int duration)
    {
        if (_buffs.ContainsKey(buffName))
        {
            _buffs[buffName] = duration;
        }
        else
        {
            _buffs.Add(buffName, duration);
        }
    }
    
    /// <summary>
    /// 回合结束处理（Buff倒计时等）
    /// </summary>
    public void OnTurnEnd()
    {
        // Buff倒计时
        var keysToRemove = new List<string>();
        foreach (var kvp in _buffs)
        {
            _buffs[kvp.Key] = kvp.Value - 1;
            if (_buffs[kvp.Key] <= 0)
            {
                keysToRemove.Add(kvp.Key);
            }
        }
        foreach (var key in keysToRemove)
        {
            _buffs.Remove(key);
        }
    }
    
    /// <summary>
    /// 重置状态（重新开始战斗）
    /// </summary>
    public void Reset()
    {
        _currentHP = _config.maxHP;
        _currentActionIndex = 0;
        _buffs.Clear();
        PrepareNextIntent();
    }
}

/// <summary>
/// 敌人行动结果
/// </summary>
public struct EnemyActionResult
{
    public bool success;
    public EnemyActionType actionType;
    public int value;
    public int damageDealt;      // 总伤害
    public int hitCount;         // 攻击次数（多段攻击用）
    public int damagePerHit;     // 每次伤害（多段攻击用）
    public string description;
}

