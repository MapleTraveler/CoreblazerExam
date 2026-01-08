using System;
using System.Collections.Generic;
using Data;
using UnityEngine;

/// <summary>
/// 棋盘管理器
/// 负责棋盘生成、方块匹配消除、状态管理
/// </summary>
public class BoardManager : MonoBehaviour
{
    [Header("棋盘配置")]
    [SerializeField] private Vector2Int boardSize = new Vector2Int(8, 6);
    [SerializeField] private TileTypeSO[] tileTypes;
    
    // 运行时使用的 Tile 池（支持权重）
    private CharacterConfigSO _characterConfig;
    
    [Header("显示配置")]
    [SerializeField] private TileView tilePrefab;
    [SerializeField] private Transform tilesContainer;
    [SerializeField] private float tileSpacing = 1.1f;
    [SerializeField] private Vector2 boardOffset = Vector2.zero;
    
    // 数据层
    private Tile[,] _board;
    private TileView[,] _tileViews;
    
    // 选中状态
    private Vector2Int? _selectedTile = null;
    
    // 统计
    public int RemainingTiles { get; private set; }
    
    // 公开配置（供 LineEffectManager 等读取）
    public Vector2Int BoardSize => boardSize;
    public float TileSpacing => tileSpacing;
    public Vector2 BoardOffset => boardOffset;
    
    #region 事件
    
    /// <summary>
    /// 方块匹配成功事件
    /// 参数：方块A, 方块B, 连接路径
    /// </summary>
    public event Action<Tile, Tile, List<Vector2Int>> OnTilesMatched;
    
    /// <summary>
    /// 匹配失败事件（类型不同或路径不通）
    /// </summary>
    public event Action<Vector2Int, Vector2Int> OnMatchFailed;
    
    /// <summary>
    /// 棋盘清空事件
    /// </summary>
    public event Action OnBoardCleared;
    
    /// <summary>
    /// 方块被选中事件
    /// </summary>
    public event Action<Vector2Int> OnTileSelected;
    
    /// <summary>
    /// 取消选中事件
    /// </summary>
    public event Action OnSelectionCleared;
    
    /// <summary>
    /// 无可用匹配事件（死局）
    /// </summary>
    public event Action OnNoValidMatches;
    
    #endregion
    
    #region 公开方法
    
    /// <summary>
    /// 设置角色配置（使用角色的 Tile 池生成棋盘）
    /// </summary>
    /// <param name="config">角色配置，null 则使用 Inspector 中的 tileTypes</param>
    public void SetCharacterConfig(CharacterConfigSO config)
    {
        _characterConfig = config;
    }
    
    /// <summary>
    /// 初始化棋盘
    /// </summary>
    public void Initialize()
    {
        ClearBoard();
        GenerateBoard();
        CreateTileViews();
        
        // 检查是否有死局
        if (!PathFinder.HasAnyValidMatch(_board))
        {
            Debug.LogWarning("生成的棋盘无可用匹配，重新生成...");
            Initialize(); // 递归重试（实际项目中应加次数限制）
        }
    }
    
    /// <summary>
    /// 处理方块点击
    /// </summary>
    public void OnTileClicked(Vector2Int position)
    {
        var tile = GetTile(position);
        if (tile == null || tile.IsEmpty) return;
        
        // 第一次选择
        if (_selectedTile == null)
        {
            _selectedTile = position;
            OnTileSelected?.Invoke(position);
            UpdateTileViewSelection(position, true);
            return;
        }
        
        // 点击同一个方块，取消选择
        if (_selectedTile.Value == position)
        {
            ClearSelection();
            return;
        }
        
        // 尝试匹配
        TryMatch(_selectedTile.Value, position);
    }
    
    /// <summary>
    /// 尝试匹配两个位置的方块
    /// </summary>
    public bool TryMatch(Vector2Int posA, Vector2Int posB)
    {
        var path = PathFinder.FindPath(_board, posA, posB);
        
        if (path == null)
        {
            // 匹配失败
            OnMatchFailed?.Invoke(posA, posB);
            ClearSelection();
            return false;
        }
        
        // 匹配成功
        var tileA = _board[posA.x, posA.y];
        var tileB = _board[posB.x, posB.y];
        
        // 消除方块
        tileA.Clear();
        tileB.Clear();
        RemainingTiles -= 2;
        
        // 更新视图
        if (_tileViews != null)
        {
            _tileViews[posA.x, posA.y]?.SetEmpty();
            _tileViews[posB.x, posB.y]?.SetEmpty();
        }
        
        ClearSelection();
        
        // 触发事件
        OnTilesMatched?.Invoke(tileA, tileB, path);
        
        // 检查棋盘状态
        if (RemainingTiles <= 0)
        {
            OnBoardCleared?.Invoke();
        }
        else if (!PathFinder.HasAnyValidMatch(_board))
        {
            OnNoValidMatches?.Invoke();
        }
        
        return true;
    }
    
    /// <summary>
    /// 获取指定位置的方块
    /// </summary>
    public Tile GetTile(Vector2Int position)
    {
        if (!IsValidPosition(position)) return null;
        return _board[position.x, position.y];
    }
    
    /// <summary>
    /// 检查位置是否有效
    /// </summary>
    public bool IsValidPosition(Vector2Int position)
    {
        return position.x >= 0 && position.x < boardSize.x &&
               position.y >= 0 && position.y < boardSize.y;
    }
    
    /// <summary>
    /// 清除选中状态
    /// </summary>
    public void ClearSelection()
    {
        if (_selectedTile.HasValue)
        {
            UpdateTileViewSelection(_selectedTile.Value, false);
            _selectedTile = null;
            OnSelectionCleared?.Invoke();
        }
    }
    
    /// <summary>
    /// 获取棋盘数据（只读访问）
    /// </summary>
    public Tile[,] GetBoardData() => _board;
    
    #endregion
    
    #region 私有方法 - 棋盘生成
    
    /// <summary>
    /// 生成棋盘数据
    /// </summary>
    private void GenerateBoard()
    {
        _board = new Tile[boardSize.x, boardSize.y];
        int totalTiles = boardSize.x * boardSize.y;
        
        // 确保总数为偶数
        if (totalTiles % 2 != 0)
        {
            Debug.LogError("棋盘大小必须为偶数！");
            return;
        }
        
        // 生成配对的方块列表
        var tileList = new List<TileTypeSO>();
        int pairsCount = totalTiles / 2;
        
        for (int i = 0; i < pairsCount; i++)
        {
            // 使用权重随机选择方块类型
            var tileType = GetRandomTileType();
            if (tileType == null)
            {
                Debug.LogError("无法获取 TileType，请检查配置！");
                return;
            }
            
            // 添加一对
            tileList.Add(tileType);
            tileList.Add(tileType);
        }
        
        // 打乱顺序
        ShuffleList(tileList);
        
        // 填充棋盘
        int index = 0;
        for (int x = 0; x < boardSize.x; x++)
        {
            for (int y = 0; y < boardSize.y; y++)
            {
                _board[x, y] = new Tile(new Vector2Int(x, y), tileList[index]);
                index++;
            }
        }
        
        RemainingTiles = totalTiles;
    }
    
    /// <summary>
    /// 获取随机 TileType（优先使用角色配置的权重池）
    /// </summary>
    private TileTypeSO GetRandomTileType()
    {
        // 优先使用角色配置的权重池
        if (_characterConfig != null && _characterConfig.tilePool != null && _characterConfig.tilePool.Count > 0)
        {
            return _characterConfig.GetRandomTileType();
        }
        
        // 回退到 Inspector 配置的等概率池
        if (tileTypes != null && tileTypes.Length > 0)
        {
            return tileTypes[UnityEngine.Random.Range(0, tileTypes.Length)];
        }
        
        return null;
    }
    
    /// <summary>
    /// 打乱列表（Fisher-Yates算法）
    /// </summary>
    private void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
    
    /// <summary>
    /// 清空棋盘
    /// </summary>
    private void ClearBoard()
    {
        _selectedTile = null;
        
        // 清除视图
        if (_tileViews != null)
        {
            for (int x = 0; x < _tileViews.GetLength(0); x++)
            {
                for (int y = 0; y < _tileViews.GetLength(1); y++)
                {
                    if (_tileViews[x, y] != null)
                    {
                        Destroy(_tileViews[x, y].gameObject);
                    }
                }
            }
        }
        
        _board = null;
        _tileViews = null;
        RemainingTiles = 0;
    }
    
    #endregion
    
    #region 私有方法 - 视图管理
    
    /// <summary>
    /// 创建方块视图
    /// </summary>
    private void CreateTileViews()
    {
        if (tilePrefab == null)
        {
            Debug.LogWarning("未设置TilePrefab，跳过视图创建");
            return;
        }
        
        _tileViews = new TileView[boardSize.x, boardSize.y];
        
        // 计算棋盘起始位置（居中）
        Vector2 startPos = new Vector2(
            -(boardSize.x - 1) * tileSpacing / 2f,
            -(boardSize.y - 1) * tileSpacing / 2f
        ) + boardOffset;
        
        for (int x = 0; x < boardSize.x; x++)
        {
            for (int y = 0; y < boardSize.y; y++)
            {
                var tile = _board[x, y];
                var worldPos = new Vector3(
                    startPos.x + x * tileSpacing,
                    startPos.y + y * tileSpacing,
                    0
                );
                
                var tileView = Instantiate(tilePrefab, worldPos, Quaternion.identity, tilesContainer);
                tileView.Initialize(tile, this);
                _tileViews[x, y] = tileView;
            }
        }
    }
    
    /// <summary>
    /// 更新方块选中状态显示
    /// </summary>
    private void UpdateTileViewSelection(Vector2Int position, bool selected)
    {
        if (_tileViews == null) return;
        
        var view = _tileViews[position.x, position.y];
        if (view != null)
        {
            view.SetSelected(selected);
        }
    }
    
    #endregion
    
    #region 编辑器辅助
    
    private void OnDrawGizmosSelected()
    {
        // 在编辑器中绘制棋盘范围
        Gizmos.color = Color.cyan;
        Vector3 center = new Vector3(boardOffset.x, boardOffset.y, 0);
        Vector3 size = new Vector3(boardSize.x * tileSpacing, boardSize.y * tileSpacing, 0.1f);
        Gizmos.DrawWireCube(center, size);
    }
    
    #endregion
}

