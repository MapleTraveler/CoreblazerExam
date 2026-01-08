using System.Collections.Generic;
using Data;
using UnityEngine;

/// <summary>
/// 连连看路径检测器
/// 支持最多N次转弯的路径查找，包含边界外虚拟通道
/// </summary>
public static class PathFinder
{
    private static readonly Vector2Int[] Directions = 
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };

    /// <summary>
    /// 查找两点之间的有效连接路径
    /// </summary>
    /// <param name="board">棋盘数据，null或IsEmpty表示可通行</param>
    /// <param name="start">起点</param>
    /// <param name="end">终点</param>
    /// <param name="maxTurns">最大转弯次数（标准连连看为2）</param>
    /// <returns>路径点列表（包含起点和终点），无效则返回null</returns>
    public static List<Vector2Int> FindPath(Tile[,] board, Vector2Int start, Vector2Int end, int maxTurns = 2)
    {
        // 基础检查
        if (start == end) return null;
        
        int width = board.GetLength(0);
        int height = board.GetLength(1);
        
        // 起点终点必须有方块且类型相同
        var startTile = GetTile(board, start, width, height);
        var endTile = GetTile(board, end, width, height);
        
        if (startTile == null || endTile == null) return null;
        if (startTile.IsEmpty || endTile.IsEmpty) return null;
        if (startTile.TileType != endTile.TileType) return null;

        // BFS状态：(位置, 方向索引, 转弯次数, 路径)
        // 方向索引：-1表示起点（无方向）
        var queue = new Queue<PathState>();
        
        // visited: [x, y, dirIndex, turns] 防止重复访问
        // 使用HashSet避免多维数组的复杂边界处理
        var visited = new HashSet<(int x, int y, int dir, int turns)>();

        // 从起点向四个方向出发
        for (int d = 0; d < 4; d++)
        {
            var nextPos = start + Directions[d];
            
            // 检查第一步是否可行
            if (!CanPass(board, nextPos, width, height, end))
                continue;
                
            var initialPath = new List<Vector2Int> { start, nextPos };
            
            // 如果第一步就到终点
            if (nextPos == end)
                return initialPath;
                
            queue.Enqueue(new PathState(nextPos, d, 0, initialPath));
            visited.Add((nextPos.x, nextPos.y, d, 0));
        }

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();

            // 尝试四个方向
            for (int d = 0; d < 4; d++)
            {
                var nextPos = current.Position + Directions[d];
                
                // 计算转弯次数
                int newTurns = current.Turns;
                if (d != current.Direction)
                {
                    newTurns++;
                    if (newTurns > maxTurns)
                        continue; // 超过转弯限制
                }

                // 检查是否可通行
                if (!CanPass(board, nextPos, width, height, end))
                    continue;

                // 检查是否已访问过相同状态
                var stateKey = (nextPos.x, nextPos.y, d, newTurns);
                if (visited.Contains(stateKey))
                    continue;

                // 构建新路径
                var newPath = new List<Vector2Int>(current.Path) { nextPos };

                // 到达终点
                if (nextPos == end)
                    return newPath;

                // 继续搜索
                visited.Add(stateKey);
                queue.Enqueue(new PathState(nextPos, d, newTurns, newPath));
            }
        }

        return null; // 无有效路径
    }

    /// <summary>
    /// 检查位置是否可通行
    /// </summary>
    private static bool CanPass(Tile[,] board, Vector2Int pos, int width, int height, Vector2Int end)
    {
        // 终点特殊处理：终点本身是可达的
        if (pos == end)
            return true;

        // 边界外的虚拟通道（连连看经典规则）
        // 允许在棋盘外围一圈移动
        if (pos.x < -1 || pos.x > width || pos.y < -1 || pos.y > height)
            return false;

        // 边界外一圈是可通行的
        if (pos.x == -1 || pos.x == width || pos.y == -1 || pos.y == height)
            return true;

        // 棋盘内：检查是否为空
        var tile = board[pos.x, pos.y];
        return tile == null || tile.IsEmpty;
    }

    /// <summary>
    /// 安全获取Tile（处理边界）
    /// </summary>
    private static Tile GetTile(Tile[,] board, Vector2Int pos, int width, int height)
    {
        if (pos.x < 0 || pos.x >= width || pos.y < 0 || pos.y >= height)
            return null;
            
        return board[pos.x, pos.y];
    }

    /// <summary>
    /// BFS搜索状态
    /// </summary>
    private readonly struct PathState
    {
        public readonly Vector2Int Position;
        public readonly int Direction;  // 0-3 对应四个方向
        public readonly int Turns;
        public readonly List<Vector2Int> Path;

        public PathState(Vector2Int position, int direction, int turns, List<Vector2Int> path)
        {
            Position = position;
            Direction = direction;
            Turns = turns;
            Path = path;
        }
    }
    
    #region 辅助方法
    
    /// <summary>
    /// 检查是否存在有效路径（不返回具体路径，性能更好）
    /// </summary>
    public static bool HasValidPath(Tile[,] board, Vector2Int start, Vector2Int end, int maxTurns = 2)
    {
        return FindPath(board, start, end, maxTurns) != null;
    }
    
    /// <summary>
    /// 获取路径的转弯次数
    /// </summary>
    public static int GetPathTurns(List<Vector2Int> path)
    {
        if (path == null || path.Count < 3)
            return 0;

        int turns = 0;
        Vector2Int prevDir = path[1] - path[0];

        for (int i = 2; i < path.Count; i++)
        {
            Vector2Int currentDir = path[i] - path[i - 1];
            if (currentDir != prevDir)
            {
                turns++;
                prevDir = currentDir;
            }
        }

        return turns;
    }
    
    /// <summary>
    /// 检查棋盘是否还有可消除的配对
    /// </summary>
    public static bool HasAnyValidMatch(Tile[,] board, int maxTurns = 2)
    {
        int width = board.GetLength(0);
        int height = board.GetLength(1);
        
        // 按类型分组
        var tilesByType = new Dictionary<TileTypeSO, List<Vector2Int>>();
        
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                var tile = board[x, y];
                if (tile != null && !tile.IsEmpty)
                {
                    if (!tilesByType.ContainsKey(tile.TileType))
                        tilesByType[tile.TileType] = new List<Vector2Int>();
                    tilesByType[tile.TileType].Add(new Vector2Int(x, y));
                }
            }
        }
        
        // 检查每种类型的方块是否有可连接的配对
        foreach (var kvp in tilesByType)
        {
            var positions = kvp.Value;
            for (int i = 0; i < positions.Count - 1; i++)
            {
                for (int j = i + 1; j < positions.Count; j++)
                {
                    if (HasValidPath(board, positions[i], positions[j], maxTurns))
                        return true;
                }
            }
        }
        
        return false;
    }
    
    #endregion
}

