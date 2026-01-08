using System;
using System.Collections.Generic;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// 方块/招式配置（ScriptableObject）
    /// 定义方块的属性、出招效果、以及对应的动画序列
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
    
        [Header("招式动画")]
        [Tooltip("动画序列，按顺序播放（填写 Spine 动画名称）")]
        public List<string> animationSequence = new List<string>();
        
        [Tooltip("动画事件配置（可选）：在指定动画的指定时间点触发效果")]
        public AnimationEventConfig damageEvent;
    
        [Header("表现配置")]
        public AudioClip matchSound;
        public GameObject matchVFX;
    }
    
    /// <summary>
    /// 动画事件配置
    /// 用于在动画播放过程中触发伤害/效果
    /// </summary>
    [Serializable]
    public class AnimationEventConfig
    {
        [Tooltip("在第几个动画触发（从0开始）")]
        public int animationIndex = 0;
        
        [Tooltip("归一化时间点（0-1，0.5表示动画播放到一半时触发）")]
        [Range(0f, 1f)]
        public float normalizedTime = 0.5f;
        
        [Tooltip("是否启用动画事件（false则等整个序列播放完再触发）")]
        public bool enabled = false;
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
}