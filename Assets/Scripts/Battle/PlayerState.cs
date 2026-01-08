using System;
using UnityEngine;

/// <summary>
/// 玩家状态
/// 管理玩家血量、Buff等状态
/// </summary>
public class PlayerState
{
    // 生命值
    public int CurrentHP { get; private set; }
    public int MaxHP { get; private set; }
    public bool IsDead => CurrentHP <= 0;
    public float HealthPercent => MaxHP > 0 ? (float)CurrentHP / MaxHP : 0f;
    
    // 状态效果
    private int _shield = 0;              // 当前护盾值（消耗性）
    private int _chargeBonus = 0;         // 当前生效的攻击加成
    private int _pendingChargeBonus = 0;  // 待激活的攻击加成（下回合生效）
    
    // 事件
    public event Action<int, int> OnHPChanged; // current, max
    public event Action<int> OnShieldChanged;  // current shield
    public event Action OnDeath;
    
    public PlayerState(int maxHP)
    {
        MaxHP = maxHP;
        CurrentHP = maxHP;
    }
    
    /// <summary>
    /// 受到伤害（护盾优先吸收）
    /// </summary>
    public void TakeDamage(int damage)
    {
        if (IsDead) return;
        
        int remainingDamage = damage;
        
        // 护盾吸收伤害
        if (_shield > 0)
        {
            if (_shield >= remainingDamage)
            {
                _shield -= remainingDamage;
                remainingDamage = 0;
            }
            else
            {
                remainingDamage -= _shield;
                _shield = 0;
            }
            OnShieldChanged?.Invoke(_shield);
        }
        
        // 剩余伤害扣血
        if (remainingDamage > 0)
        {
            CurrentHP = Mathf.Max(0, CurrentHP - remainingDamage);
            OnHPChanged?.Invoke(CurrentHP, MaxHP);
        }
        
        if (IsDead)
        {
            OnDeath?.Invoke();
        }
    }
    
    /// <summary>
    /// 治疗
    /// </summary>
    public void Heal(int amount)
    {
        if (IsDead) return;
        
        CurrentHP = Mathf.Min(MaxHP, CurrentHP + amount);
        OnHPChanged?.Invoke(CurrentHP, MaxHP);
    }
    
    /// <summary>
    /// 添加护盾（可叠加）
    /// </summary>
    public void AddShield(int value)
    {
        _shield += value;
        OnShieldChanged?.Invoke(_shield);
    }
    
    /// <summary>
    /// 获取当前护盾值
    /// </summary>
    public int GetShield() => _shield;
    
    /// <summary>
    /// 设置蓄力加成（下回合生效，可叠加）
    /// </summary>
    public void AddChargeBonus(int bonus)
    {
        _pendingChargeBonus += bonus;  // 叠加到待激活
    }
    
    /// <summary>
    /// 获取当前攻击加成
    /// </summary>
    public int GetChargeBonus()
    {
        return _chargeBonus;
    }
    
    /// <summary>
    /// 回合结束清理
    /// </summary>
    public void OnTurnEnd()
    {
        // 护盾保留到下回合（不清零）
        
        // 清零当前攻击加成
        _chargeBonus = 0;
        
        // 激活待激活的蓄力
        _chargeBonus = _pendingChargeBonus;
        _pendingChargeBonus = 0;
    }
    
    /// <summary>
    /// 重置状态（重新开始战斗）
    /// </summary>
    public void Reset(int maxHP)
    {
        MaxHP = maxHP;
        CurrentHP = maxHP;
        _shield = 0;
        _chargeBonus = 0;
        _pendingChargeBonus = 0;
    }
}

