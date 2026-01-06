using UnityEngine;

/// <summary>
/// 游戏管理器（临时测试版本）
/// 后续会扩展为完整的游戏流程控制
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    
    [Header("引用")]
    [SerializeField] private BoardManager boardManager;
    
    [Header("调试")]
    [SerializeField] private bool autoInitialize = true;
    
    private void Awake()
    {
        // 简单单例
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    
    private void Start()
    {
        if (autoInitialize && boardManager != null)
        {
            InitializeGame();
        }
    }
    
    public void InitializeGame()
    {
        Debug.Log("=== 游戏初始化 ===");
        
        // 初始化棋盘
        boardManager.Initialize();
        
        // 监听事件
        boardManager.OnTilesMatched += HandleTilesMatched;
        boardManager.OnMatchFailed += HandleMatchFailed;
        boardManager.OnBoardCleared += HandleBoardCleared;
        boardManager.OnNoValidMatches += HandleNoValidMatches;
        
        Debug.Log($"棋盘初始化完成，共 {boardManager.RemainingTiles} 个方块");
    }
    
    private void HandleTilesMatched(Tile tileA, Tile tileB, System.Collections.Generic.List<Vector2Int> path)
    {
        Debug.Log($"<color=green>匹配成功!</color> {tileA.TileType.tileName} @ {tileA.Position} <-> {tileB.Position}");
        Debug.Log($"剩余方块: {boardManager.RemainingTiles}");
        
        // TODO: 这里后续接入MoveRecorder记录出招
    }
    
    private void HandleMatchFailed(Vector2Int posA, Vector2Int posB)
    {
        Debug.Log($"<color=red>匹配失败</color> {posA} <-> {posB}");
    }
    
    private void HandleBoardCleared()
    {
        Debug.Log("<color=cyan>=== 棋盘清空 ===</color>");
        // TODO: 后续接入胜负判定
    }
    
    private void HandleNoValidMatches()
    {
        Debug.Log("<color=yellow>=== 警告：无可用匹配（死局）===</color>");
        // TODO: 处理死局情况
    }
    
    private void OnDestroy()
    {
        if (boardManager != null)
        {
            boardManager.OnTilesMatched -= HandleTilesMatched;
            boardManager.OnMatchFailed -= HandleMatchFailed;
            boardManager.OnBoardCleared -= HandleBoardCleared;
            boardManager.OnNoValidMatches -= HandleNoValidMatches;
        }
    }
}

