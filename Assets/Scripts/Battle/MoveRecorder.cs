using System;
using System.Collections.Generic;
using Data;
using UnityEngine;

/// <summary>
/// 出招记录器
/// 负责记录玩家每回合的出招（最多3次）
/// </summary>
public class MoveRecorder
{
    public const int MAX_MOVES_PER_TURN = 3;
    
    private List<TileTypeSO> _currentMoves = new List<TileTypeSO>();
    private int _maxMoves;
    
    // 事件
    public event Action<TileTypeSO, int> OnMoveRecorded; // tileType, slotIndex
    public event Action OnMovesCleared;
    public event Action OnMoveLimitReached; // 达到3次后继续消除时触发
    
    public MoveRecorder(int maxMoves = MAX_MOVES_PER_TURN)
    {
        _maxMoves = maxMoves;
    }
    
    /// <summary>
    /// 当前已记录出招数量
    /// </summary>
    public int CurrentMoveCount => _currentMoves.Count;
    
    /// <summary>
    /// 是否还能记录出招
    /// </summary>
    public bool CanRecordMove => _currentMoves.Count < _maxMoves;
    
    /// <summary>
    /// 当前出招列表（只读）
    /// </summary>
    public IReadOnlyList<TileTypeSO> CurrentMoves => _currentMoves;
    
    /// <summary>
    /// 尝试记录一次出招
    /// </summary>
    /// <param name="tileType">方块类型</param>
    /// <returns>是否成功记录（false表示已满3次）</returns>
    public bool TryRecord(TileTypeSO tileType)
    {
        if (tileType == null) return false;
        
        if (_currentMoves.Count >= _maxMoves)
        {
            // 超过限制，触发事件但不记录
            OnMoveLimitReached?.Invoke();
            return false;
        }
        
        _currentMoves.Add(tileType);
        int slotIndex = _currentMoves.Count - 1;
        
        OnMoveRecorded?.Invoke(tileType, slotIndex);
        return true;
    }
    
    /// <summary>
    /// 清空当前回合的出招记录
    /// </summary>
    public void Clear()
    {
        _currentMoves.Clear();
        OnMovesCleared?.Invoke();
    }
    
    /// <summary>
    /// 获取当前出招列表（副本）
    /// </summary>
    public List<TileTypeSO> GetMoves()
    {
        return new List<TileTypeSO>(_currentMoves);
    }
}

