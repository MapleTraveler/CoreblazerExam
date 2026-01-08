using Data;
using UnityEngine;

/// <summary>
/// 方块逻辑数据（纯数据类，不继承MonoBehaviour）
/// 负责存储方块的位置、类型、状态
/// </summary>
public class Tile
{
    /// <summary>
    /// 方块在棋盘上的位置
    /// </summary>
    public Vector2Int Position { get; private set; }
    
    /// <summary>
    /// 方块类型配置
    /// </summary>
    public TileTypeSO TileType { get; private set; }
    
    /// <summary>
    /// 是否已被消除
    /// </summary>
    public bool IsEmpty { get; private set; }

    public Tile(Vector2Int position, TileTypeSO tileType)
    {
        Position = position;
        TileType = tileType;
        IsEmpty = false;
    }

    /// <summary>
    /// 消除方块
    /// </summary>
    public void Clear()
    {
        IsEmpty = true;
    }

    /// <summary>
    /// 重置方块（用于重新开始游戏）
    /// </summary>
    public void Reset(TileTypeSO newType)
    {
        TileType = newType;
        IsEmpty = false;
    }

    public override string ToString()
    {
        return $"Tile({Position}, {TileType?.tileName ?? "null"}, Empty:{IsEmpty})";
    }
}

