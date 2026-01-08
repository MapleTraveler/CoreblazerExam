using System;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

/// <summary>
/// 敌人配置数据（杀戮尖塔式）
/// 定义敌人的行动模式、数值等
/// </summary>
[CreateAssetMenu(fileName = "Enemy", menuName = "LinkGame/Enemy")]
public class EnemyConfigSO : ScriptableObject
{
    [Header("基础信息")]
    public string enemyName;
    public int maxHP;
    
    [Header("行动模式（杀戮尖塔式）")]
    [Tooltip("敌人的行动序列，按回合循环执行")]
    public List<EnemyActionPattern> actionPattern = new List<EnemyActionPattern>();
    
    [Header("Spine 表现")]
    [Tooltip("角色的 Spine 预制体")]
    public GameObject spinePrefab;
        
    [Tooltip("待机动画名称")]
    public string idleAnimName = "B_Idle";
        
    [Tooltip("出场动画名称")]
    public string startAnimName = "B_Start";
        
    [Tooltip("死亡动画名称")]
    public string dieAnimName = "B_Die";
    
    [Header("调试")]
    [Tooltip("是否在控制台打印行动信息")]
    public bool debugActions = false;
}

/// <summary>
/// 敌人行动模式（单次行动定义）
/// </summary>
[Serializable]
public class EnemyActionPattern
{
    [Header("行动类型")]
    public EnemyActionType actionType;
    
    [Header("数值")]
    [Tooltip("攻击=伤害值，Buff=数值，Debuff=数值")]
    public int value;
    
    [Header("多段攻击（仅 MultiAttack 类型使用）")]
    [Tooltip("攻击次数")]
    public int hitCount = 1;
    
    [Tooltip("每次攻击间隔（秒）")]
    public float hitInterval = 0.2f;
    
    [Header("显示")]
    [Tooltip("意图图标（显示在UI上）")]
    public Sprite intentIcon;
    
    [Tooltip("意图描述文字")]
    public string intentDescription;
    
    [Header("动画")]
    [Tooltip("敌人执行此行动时播放的动画名称")]
    public string animationName;
    
    [Header("特殊效果（可选）")]
    [Tooltip("是否给自己加Buff")]
    public bool applyBuffToSelf = false;
    
    [Tooltip("Buff持续时间（回合数）")]
    public int buffDuration = 0;
}

/// <summary>
/// 敌人行动类型
/// </summary>
public enum EnemyActionType
{
    Attack,         // 攻击：对玩家造成伤害
    HeavyAttack,    // 重击：高伤害攻击（通常需要准备）
    Buff,           // 增益：给自己加Buff（如攻击力提升）
    Debuff,         // 减益：给玩家加Debuff（如虚弱）
    Block,          // 格挡：给自己加护盾
    MultiAttack     // 多次攻击：连续攻击N次
}

