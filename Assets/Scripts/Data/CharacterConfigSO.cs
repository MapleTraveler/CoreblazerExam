using System;
using System.Collections.Generic;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// 角色配置（玩家/友方）
    /// 定义角色信息、Tile池、Spine表现等
    /// </summary>
    [CreateAssetMenu(fileName = "Character", menuName = "LinkGame/CharacterConfig")]
    public class CharacterConfigSO : ScriptableObject
    {
        [Header("角色信息")]
        [Tooltip("角色名称（用于UI显示）")]
        public string characterName;
        
        [Header("Tile 配置")]
        [Tooltip("角色的 Tile 池（消消乐中出现的方块类型）")]
        public List<TileWeightEntry> tilePool = new List<TileWeightEntry>();
        
        [Header("Spine 表现")]
        [Tooltip("角色的 Spine 预制体")]
        public GameObject spinePrefab;
        
        [Tooltip("待机动画名称")]
        public string idleAnimName = "Idle";
        
        [Tooltip("出场动画名称")]
        public string startAnimName = "Start";
        
        [Tooltip("死亡动画名称")]
        public string dieAnimName = "Die";
        
        [Header("数值")]
        [Tooltip("最大生命值")]
        public int maxHP = 100;
        
        /// <summary>
        /// 根据权重随机获取一个 TileType
        /// </summary>
        public TileTypeSO GetRandomTileType()
        {
            if (tilePool == null || tilePool.Count == 0)
            {
                Debug.LogError($"[CharacterConfig] {characterName} 的 Tile 池为空！");
                return null;
            }
            
            // 计算总权重
            float totalWeight = 0f;
            foreach (var entry in tilePool)
            {
                if (entry.tileType != null)
                    totalWeight += entry.weight;
            }
            
            if (totalWeight <= 0f)
            {
                // 如果没有有效权重，随机返回一个
                return tilePool[UnityEngine.Random.Range(0, tilePool.Count)].tileType;
            }
            
            // 权重随机
            float randomValue = UnityEngine.Random.Range(0f, totalWeight);
            float currentWeight = 0f;
            
            foreach (var entry in tilePool)
            {
                if (entry.tileType == null) continue;
                
                currentWeight += entry.weight;
                if (randomValue <= currentWeight)
                {
                    return entry.tileType;
                }
            }
            
            // 兜底返回最后一个
            return tilePool[tilePool.Count - 1].tileType;
        }
        
        /// <summary>
        /// 获取所有 TileType（不带权重，用于简单场景）
        /// </summary>
        public TileTypeSO[] GetAllTileTypes()
        {
            var result = new List<TileTypeSO>();
            foreach (var entry in tilePool)
            {
                if (entry.tileType != null)
                    result.Add(entry.tileType);
            }
            return result.ToArray();
        }
    }
    
    /// <summary>
    /// Tile 权重条目
    /// </summary>
    [Serializable]
    public class TileWeightEntry
    {
        [Tooltip("Tile 类型")]
        public TileTypeSO tileType;
        
        [Tooltip("出现权重（越高越容易出现）")]
        [Range(0.1f, 10f)]
        public float weight = 1f;
    }
}

