using Data;
using UnityEngine;

/// <summary>
/// 出招结算器
/// 负责将方块类型转换为战斗效果
/// </summary>
public class MoveResolver
{
    /// <summary>
    /// 结算一次出招
    /// </summary>
    /// <param name="tileType">方块类型</param>
    /// <param name="player">玩家状态</param>
    /// <param name="enemy">敌人</param>
    /// <returns>出招结果</returns>
    public MoveResult Resolve(TileTypeSO tileType, PlayerState player, Enemy enemy)
    {
        if (tileType == null)
        {
            Debug.LogError("MoveResolver: tileType is null!");
            return new MoveResult { success = false };
        }
        
        var result = new MoveResult
        {
            success = true,
            tileType = tileType,
            effectType = tileType.effectType
        };
        
        switch (tileType.effectType)
        {
            case TileEffectType.Attack:
                // 攻击：造成伤害
                int baseDamage = tileType.baseValue;
                
                // 应用蓄力加成（本回合所有攻击都享受加成）
                int chargeBonus = player.GetChargeBonus();
                if (chargeBonus > 0)
                {
                    baseDamage = Mathf.RoundToInt(baseDamage * (1f + chargeBonus / 100f));
                    // 不再消耗，回合结束时统一清零
                }
                
                enemy.TakeDamage(baseDamage);
                result.damageDealt = baseDamage;
                result.description = chargeBonus > 0 
                    ? $"造成 {baseDamage} 点伤害 (蓄力+{chargeBonus}%)"
                    : $"造成 {baseDamage} 点伤害";
                break;
                
            case TileEffectType.Defense:
                // 防御：获得护盾（可叠加）
                player.AddShield(tileType.baseValue);
                result.defenseValue = tileType.baseValue;
                result.description = $"获得 {tileType.baseValue} 点护盾";
                break;
                
            case TileEffectType.Charge:
                // 蓄力：下回合攻击加成（可叠加）
                player.AddChargeBonus(tileType.baseValue);
                result.chargeBonus = tileType.baseValue;
                result.description = $"下回合攻击 +{tileType.baseValue}%";
                break;
        }
        
        return result;
    }
}

/// <summary>
/// 出招结果
/// </summary>
public struct MoveResult
{
    public bool success;
    public TileTypeSO tileType;
    public TileEffectType effectType;
    
    // 效果数值
    public int damageDealt;
    public int defenseValue;
    public int chargeBonus;
    
    // 描述
    public string description;
}

