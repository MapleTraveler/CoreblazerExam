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
    
    // 状态效果（后续可扩展）
    private int _defenseValue = 0; // 本回合防御值（减伤）
    private int _chargeBonus = 0;  // 下回合攻击加成
    
    // 事件
    public event Action<int, int> OnHPChanged; // current, max
    public event Action OnDeath;
    
    public PlayerState(int maxHP)
    {
        MaxHP = maxHP;
        CurrentHP = maxHP;
    }
    
    /// <summary>
    /// 受到伤害
    /// </summary>
    public void TakeDamage(int damage)
    {
        if (IsDead) return;
        
        // 应用防御减伤
        int actualDamage = Mathf.Max(0, damage - _defenseValue);
        CurrentHP = Mathf.Max(0, CurrentHP - actualDamage);
        
        OnHPChanged?.Invoke(CurrentHP, MaxHP);
        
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
    /// 设置本回合防御值（来自防御方块）
    /// </summary>
    public void SetDefense(int value)
    {
        _defenseValue = value;
    }
    
    /// <summary>
    /// 设置下回合攻击加成（来自蓄力方块）
    /// </summary>
    public void SetChargeBonus(int bonus)
    {
        _chargeBonus = bonus;
    }
    
    /// <summary>
    /// 获取下回合攻击加成（用于结算时）
    /// </summary>
    public int GetChargeBonus()
    {
        return _chargeBonus;
    }
    
    /// <summary>
    /// 回合结束清理（防御值清零，蓄力加成保留到下回合使用）
    /// </summary>
    public void OnTurnEnd()
    {
        _defenseValue = 0;
        // 注意：_chargeBonus 在出招结算时使用，使用后清零
    }
    
    /// <summary>
    /// 使用蓄力加成后清零
    /// </summary>
    public void ConsumeChargeBonus()
    {
        _chargeBonus = 0;
    }
    
    /// <summary>
    /// 重置状态（重新开始战斗）
    /// </summary>
    public void Reset(int maxHP)
    {
        MaxHP = maxHP;
        CurrentHP = maxHP;
        _defenseValue = 0;
        _chargeBonus = 0;
    }
}

