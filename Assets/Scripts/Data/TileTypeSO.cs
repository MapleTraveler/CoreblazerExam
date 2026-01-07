using UnityEngine;

/// <summary>
/// 方块类型配置（ScriptableObject）
/// 用于定义不同类型方块的属性和出招效果
/// </summary>
[CreateAssetMenu(fileName = "TileType", menuName = "LinkGame/TileType")]
public class TileTypeSO : ScriptableObject
{
    [Header("基础信息")]
    public string tileName;
    public Sprite icon;
    
    [Header("背景配置")]
    [Tooltip("是否使用纯色填充背景")]
    public bool useSolidColor = true;
    [Tooltip("纯色模式下的背景颜色")]
    public Color backgroundColor = Color.white;
    [Tooltip("使用背景Sprite模式下的背景图片")]
    public Sprite backgroundSprite;
    
    [Header("出招效果")]
    public TileEffectType effectType;
    [Tooltip("基础数值：攻击=伤害值，防御=减伤百分比，蓄力=下回合加成百分比")]
    public int baseValue;
    
    [Header("表现配置")]
    public AudioClip matchSound;
    public GameObject matchVFX;
}

/// <summary>
/// 方块效果类型
/// </summary>
public enum TileEffectType
{
    Attack,     // 攻击：造成伤害
    Defense,    // 防御：减免本回合受到的伤害
    Charge      // 蓄力：下回合攻击伤害提升
}

