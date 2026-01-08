using UnityEngine;

namespace Data
{
    /// <summary>
    /// 战斗配置数据
    /// 定义玩家初始数值、战斗规则等
    /// </summary>
    [CreateAssetMenu(fileName = "BattleConfig", menuName = "LinkGame/BattleConfig")]
    public class BattleConfigSO : ScriptableObject
    {
        [Header("玩家配置")]
        [Tooltip("玩家最大生命值")]
        public int playerMaxHP = 100;
    
        [Header("出招规则")]
        [Tooltip("每回合最大出招次数")]
        public int maxMovesPerTurn = 3;
    
        [Header("棋盘配置")]
        [Tooltip("棋盘大小")]
        public Vector2Int boardSize = new Vector2Int(8, 6);
    
        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        public bool enableDebugLog = true;
    }
}

