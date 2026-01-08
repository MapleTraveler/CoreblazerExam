using System.Collections.Generic;
using UnityEngine;

namespace Presentation
{
    /// <summary>
    /// 连线特效管理器
    /// 监听消除事件，生成连线特效
    /// </summary>
    public class LineEffectManager : MonoBehaviour
    {
        [Header("预制体")]
        [SerializeField] private LineDrawer linePrefab;
        
        [Header("配置")]
        [SerializeField] private float lineZOffset = -0.5f;     // 线条 Z 偏移（确保显示在方块上方）
        
        // 从 BoardManager 自动获取的参数
        private float _tileSpacing;
        private Vector2 _boardOffset;
        private Vector2Int _boardSize;
        
        [Header("视觉配置")]
        [SerializeField] private Color lineColor = Color.white;
        [SerializeField] private Color glowColor = new Color(1f, 0.9f, 0.3f, 1f);
        [SerializeField] private float lineWidth = 0.12f;
        
        [Header("引用")]
        [SerializeField] private BoardManager boardManager;
        
        private void Start()
        {
            if (boardManager != null)
            {
                // 自动获取棋盘参数
                _boardSize = boardManager.BoardSize;
                _tileSpacing = boardManager.TileSpacing;
                _boardOffset = boardManager.BoardOffset;
                
                // 订阅消除事件
                boardManager.OnTilesMatched += HandleTilesMatched;
            }
        }
        
        /// <summary>
        /// 处理方块消除事件
        /// </summary>
        private void HandleTilesMatched(Tile tileA, Tile tileB, List<Vector2Int> path)
        {
            if (path == null || path.Count < 2) return;
            
            // 转换为世界坐标
            var worldPoints = ConvertPathToWorldPoints(path);
            
            // 生成连线特效
            SpawnLineEffect(worldPoints);
        }
        
        /// <summary>
        /// 将格子坐标转换为世界坐标
        /// </summary>
        private List<Vector3> ConvertPathToWorldPoints(List<Vector2Int> path)
        {
            var worldPoints = new List<Vector3>();
            
            // 计算棋盘起始位置（与 BoardManager.CreateTileViews 一致）
            Vector2 startPos = new Vector2(
                -(_boardSize.x - 1) * _tileSpacing / 2f,
                -(_boardSize.y - 1) * _tileSpacing / 2f
            ) + _boardOffset;
            
            foreach (var gridPos in path)
            {
                Vector3 worldPos = new Vector3(
                    startPos.x + gridPos.x * _tileSpacing,
                    startPos.y + gridPos.y * _tileSpacing,
                    lineZOffset
                );
                worldPoints.Add(worldPos);
            }
            
            return worldPoints;
        }
        
        /// <summary>
        /// 生成连线特效
        /// </summary>
        private void SpawnLineEffect(List<Vector3> worldPoints)
        {
            if (linePrefab == null)
            {
                Debug.LogWarning("[LineEffectManager] linePrefab 未配置！");
                return;
            }
            
            var lineObj = Instantiate(linePrefab, Vector3.zero, Quaternion.identity);
            lineObj.SetColor(lineColor, glowColor);
            lineObj.SetWidth(lineWidth);
            lineObj.DrawLine(worldPoints, true);
        }
        
        private void OnDestroy()
        {
            if (boardManager != null)
            {
                boardManager.OnTilesMatched -= HandleTilesMatched;
            }
        }
    }
}

