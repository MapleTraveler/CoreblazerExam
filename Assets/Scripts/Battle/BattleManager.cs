using System;
using System.Collections;
using System.Collections.Generic;
using Data;
using Presentation;
using UI;
using UnityEngine;

/// <summary>
/// 战斗管理器
/// 负责战斗内回合流程控制
/// </summary>
public class BattleManager : MonoBehaviour
{
    public enum BattleState
    {
        None,
        Initialize,         // 初始化战斗
        PlayerTurn,         // 玩家操作中
        PlayerResolve,      // 结算玩家出招
        EnemyTurn,          // 敌人行动
        CheckResult,        // 检查胜负
        End                 // 战斗结束
    }
    
    [Header("子系统引用")]
    [SerializeField] private BoardManager boardManager;
    
    [Header("战斗配置")]
    [SerializeField] private BattleConfigSO battleConfig;
    [SerializeField] private CharacterConfigSO playerConfig;
    [SerializeField] private EnemyConfigSO defaultEnemy;
    
    [Header("动画管理")]
    [SerializeField] private BattleAnimManager battleAnimManager;
    
    [Header("交互控制")]
    [Tooltip("信息面板的 CanvasGroup（控制出招按钮等交互）")]
    [SerializeField] private CanvasGroup infoPanelCanvasGroup;
    [Tooltip("连连看区域的遮罩")]
    [SerializeField] private BoardMask tileMask;
    
    [Header("UI 组件")]
    [Tooltip("出招栏 UI")]
    [SerializeField] private MoveSlotUI moveSlotUI;
    [Tooltip("战斗 UI 总控")]
    [SerializeField] private BattleUIManager battleUIManager;
    
    // 子系统（运行时创建或引用）
    private MoveRecorder _moveRecorder;
    private MoveResolver _moveResolver;
    private PlayerState _playerState;
    private Enemy _enemy;
    
    // 状态
    public BattleState CurrentState { get; private set; } = BattleState.None;
    public int CurrentTurn { get; private set; }
    
    // 事件
    public event Action<BattleState> OnStateChanged;
    public event Action<bool> OnBattleEnd; // true=win, false=lose
    public event Action<int> OnTurnStart;
    
    // 内部状态
    private bool _isPlayerTurnEnded = false;
    private Coroutine _battleFlowCoroutine;
    
    #region 初始化
    
    private void Awake()
    {
        _moveRecorder = new MoveRecorder();
        _moveResolver = new MoveResolver();
    }
    
    /// <summary>
    /// 开始战斗（由GameManager调用）
    /// </summary>
    public void StartBattle()
    {
        Debug.Log("[BattleManager] StartBattle 被调用");
        
        if (_battleFlowCoroutine != null)
        {
            StopCoroutine(_battleFlowCoroutine);
        }
        
        _battleFlowCoroutine = StartCoroutine(BattleFlow());
        Debug.Log("[BattleManager] BattleFlow 协程已启动");
    }
    
    #endregion
    
    #region 战斗流程（协程状态机）
    
    private IEnumerator BattleFlow()
    {
        Debug.Log("[BattleFlow] 协程开始执行");
        
        // === 初始化 ===
        yield return EnterState(BattleState.Initialize);
        Debug.Log("[BattleFlow] 开始 InitializeBattle...");
        InitializeBattle();
        Debug.Log("[BattleFlow] InitializeBattle 完成");
        
        // === 出场动画 ===
        if (battleAnimManager != null)
        {
            Debug.Log("[BattleFlow] 播放出场动画...");
            yield return battleAnimManager.PlayStartAnimations();
            Debug.Log("[BattleFlow] 出场动画完成");
        }
        else
        {
            Debug.Log("[BattleFlow] battleAnimManager 为空，跳过出场动画");
        }
        
        Debug.Log("[BattleFlow] 进入战斗循环");
        
        // === 战斗循环 ===
        while (CurrentState != BattleState.End)
        {
            CurrentTurn++;
            Debug.Log($"[BattleFlow] === 回合 {CurrentTurn} 开始 ===");
            OnTurnStart?.Invoke(CurrentTurn);
            
            // 玩家回合
            yield return EnterState(BattleState.PlayerTurn);
            Debug.Log("[BattleFlow] 等待玩家结束回合...");
            yield return WaitForPlayerTurnEnd();
            
            // 结算玩家出招
            yield return EnterState(BattleState.PlayerResolve);
            yield return ResolvePlayerMoves();
            
            // 检查敌人是否死亡
            if (_enemy.IsDead)
            {
                yield return EnterState(BattleState.End);
                OnBattleEnd?.Invoke(true); // 胜利
                yield break;
            }
            
            // 敌人回合
            yield return EnterState(BattleState.EnemyTurn);
            yield return ExecuteEnemyTurn();
            
            // 检查玩家是否死亡
            if (_playerState.IsDead)
            {
                yield return EnterState(BattleState.End);
                OnBattleEnd?.Invoke(false); // 失败
                yield break;
            }
            
            // 检查棋盘是否清空
            if (boardManager.RemainingTiles <= 0)
            {
                yield return EnterState(BattleState.End);
                OnBattleEnd?.Invoke(false); // 棋盘耗尽=失败
                yield break;
            }
            
            // 回合结束清理
            _playerState.OnTurnEnd();
            _enemy.OnTurnEnd();
        }
    }
    
    private IEnumerator EnterState(BattleState newState)
    {
        CurrentState = newState;
        
        // 控制交互：只有 PlayerTurn 时允许交互
        bool allowInteraction = (newState == BattleState.PlayerTurn);
        SetInteractionEnabled(allowInteraction);
        
        OnStateChanged?.Invoke(newState);
        yield return null; // 给一帧让UI响应
    }
    
    /// <summary>
    /// 设置交互状态
    /// </summary>
    /// <param name="enabled">true=允许交互（PlayerTurn），false=禁止交互（其他状态）</param>
    private void SetInteractionEnabled(bool enabled)
    {
        // 控制信息面板（出招按钮等）
        if (infoPanelCanvasGroup != null)
        {
            infoPanelCanvasGroup.interactable = enabled;
            infoPanelCanvasGroup.blocksRaycasts = enabled;
            // alpha 保持不变，只控制交互
        }
        
        // 控制连连看遮罩
        if (tileMask != null)
        {
            tileMask.SetActive(!enabled); // enabled=true 时禁用遮罩，enabled=false 时激活遮罩
        }
    }
    
    /// <summary>
    /// 公开方法：设置遮罩状态（供 GameManager 调用）
    /// </summary>
    public void SetMasksActive(bool active)
    {
        if (infoPanelCanvasGroup != null)
        {
            infoPanelCanvasGroup.interactable = !active;
            infoPanelCanvasGroup.blocksRaycasts = !active;
        }
        
        if (tileMask != null)
        {
            tileMask.SetActive(active);
        }
    }
    
    #endregion
    
    #region 战斗逻辑
    
    private void InitializeBattle()
    {
        // 初始化玩家
        int playerMaxHP = battleConfig != null ? battleConfig.playerMaxHP : 100;
        _playerState = new PlayerState(playerMaxHP);
        
        // 初始化敌人
        if (defaultEnemy == null)
        {
            Debug.LogError("BattleManager: defaultEnemy 未配置！");
            return;
        }
        _enemy = new Enemy(defaultEnemy);
        
        // 初始化棋盘
        if (boardManager != null)
        {
            // 先取消旧的订阅（防止重复订阅）
            boardManager.OnTilesMatched -= HandleTileMatched;
            boardManager.OnBoardCleared -= HandleBoardCleared;
            
            // 设置角色配置（使用角色的 Tile 权重池）
            boardManager.SetCharacterConfig(playerConfig);
            boardManager.Initialize();
            
            // 监听棋盘消除事件
            boardManager.OnTilesMatched += HandleTileMatched;
            boardManager.OnBoardCleared += HandleBoardCleared;
        }
        
        // 清空出招记录
        _moveRecorder.Clear();
        
        // 初始化出招栏 UI
        if (moveSlotUI != null)
        {
            moveSlotUI.Initialize(_moveRecorder);
        }
        
        // 初始化动画管理器
        if (battleAnimManager != null)
        {
            battleAnimManager.Initialize(playerConfig, defaultEnemy);
        }
        
        // 初始化战斗 UI
        if (battleUIManager != null)
        {
            battleUIManager.Initialize(this, playerConfig, defaultEnemy);
            battleUIManager.BindCombatants(_playerState, _enemy);
        }
        
        CurrentTurn = 0;
        
        if (battleConfig != null && battleConfig.enableDebugLog)
        {
            Debug.Log($"[战斗] 初始化完成 - 玩家HP: {_playerState.MaxHP}, 敌人: {_enemy.Name} (HP: {_enemy.MaxHP})");
        }
    }
    
    private void HandleTileMatched(Tile tileA, Tile tileB, List<Vector2Int> path)
    {
        // 只在玩家回合记录出招
        if (CurrentState != BattleState.PlayerTurn) return;
        
        // 尝试记录（可能超过3次）
        bool recorded = _moveRecorder.TryRecord(tileA.TileType);
        
        if (battleConfig != null && battleConfig.enableDebugLog)
        {
            if (recorded)
            {
                Debug.Log($"[战斗] 记录出招: {tileA.TileType.tileName} (第 {_moveRecorder.CurrentMoveCount} 次)");
            }
            else
            {
                Debug.Log($"[战斗] 出招已满3次，本次消除不计入出招");
            }
        }
    }
    
    private void HandleBoardCleared()
    {
        // 棋盘清空的处理在主循环中检查
        if (battleConfig != null && battleConfig.enableDebugLog)
        {
            Debug.Log("[战斗] 棋盘已清空");
        }
    }
    
    private IEnumerator WaitForPlayerTurnEnd()
    {
        // 等待玩家点击"结束回合"按钮
        _isPlayerTurnEnded = false;
        while (!_isPlayerTurnEnded)
        {
            yield return null;
        }
    }
    
    /// <summary>
    /// 玩家点击结束回合按钮时调用
    /// </summary>
    public void EndPlayerTurn()
    {
        if (CurrentState != BattleState.PlayerTurn) return;
        _isPlayerTurnEnded = true;
    }
    
    private IEnumerator ResolvePlayerMoves()
    {
        var moves = _moveRecorder.GetMoves();
        
        if (moves.Count == 0)
        {
            if (battleConfig != null && battleConfig.enableDebugLog)
            {
                Debug.Log("[战斗] 本回合无出招");
            }
            yield break;
        }
        
        if (battleConfig != null && battleConfig.enableDebugLog)
        {
            Debug.Log($"[战斗] 开始结算 {moves.Count} 个出招");
        }
        
        foreach (var move in moves)
        {
            if (battleConfig != null && battleConfig.enableDebugLog)
            {
                Debug.Log($"[战斗] 开始出招: {move.tileName}");
            }
            
            // 播放玩家出招动画，在伤害点时结算
            if (battleAnimManager != null)
            {
                bool damageApplied = false;
                yield return battleAnimManager.PlayPlayerMove(move, () =>
                {
                    // 伤害点回调：结算出招
                    var result = _moveResolver.Resolve(move, _playerState, _enemy);
                    damageApplied = true;
                    
                    if (battleConfig != null && battleConfig.enableDebugLog)
                    {
                        Debug.Log($"[战斗] 出招结算: {result.description}");
                    }
                });
                
                // 如果动画没有配置伤害点，确保结算
                if (!damageApplied)
                {
                    var result = _moveResolver.Resolve(move, _playerState, _enemy);
                    if (battleConfig != null && battleConfig.enableDebugLog)
                    {
                        Debug.Log($"[战斗] 出招结算(兜底): {result.description}");
                    }
                }
                
                // 播放敌人受击动画（如果造成伤害）
                if (move.effectType == TileEffectType.Attack && !_enemy.IsDead)
                {
                    yield return battleAnimManager.PlayEnemyHit();
                }
            }
            else
            {
                // 无动画管理器时的后备逻辑
                var result = _moveResolver.Resolve(move, _playerState, _enemy);
                if (battleConfig != null && battleConfig.enableDebugLog)
                {
                    Debug.Log($"[战斗] 出招结算: {result.description}");
                }
                yield return new WaitForSeconds(0.3f);
            }
            
            // 检查敌人是否死亡
            if (_enemy.IsDead)
            {
                if (battleAnimManager != null)
                {
                    yield return battleAnimManager.PlayEnemyDie();
                }
                break;
            }
        }
        
        _moveRecorder.Clear();
    }
    
    private IEnumerator ExecuteEnemyTurn()
    {
        // 获取当前意图（用于动画）
        var currentIntent = _enemy.CurrentIntent;
        
        if (battleConfig != null && battleConfig.enableDebugLog)
        {
            Debug.Log($"[战斗] 敌人准备行动: {currentIntent?.intentDescription ?? "未知"}");
        }
        
        int totalDamageDealt = 0;
        bool isMultiAttack = currentIntent?.actionType == EnemyActionType.MultiAttack && currentIntent.hitCount > 1;
        
        // 播放敌人行动动画
        if (battleAnimManager != null && currentIntent != null)
        {
            yield return battleAnimManager.PlayEnemyAction(currentIntent, (hitIndex) =>
            {
                if (isMultiAttack)
                {
                    // 多段攻击：每次回调造成一次伤害
                    int damage = _enemy.ExecuteSingleHit(_playerState);
                    totalDamageDealt += damage;
                    
                    if (battleConfig != null && battleConfig.enableDebugLog)
                    {
                        Debug.Log($"[战斗] 多段攻击第 {hitIndex + 1}/{currentIntent.hitCount} 次，伤害: {damage}");
                    }
                }
            });
            
            // 非多段攻击：执行常规结算
            if (!isMultiAttack)
            {
                var action = _enemy.ExecuteIntent(_playerState);
                totalDamageDealt = action.damageDealt;
                
                if (battleConfig != null && battleConfig.enableDebugLog)
                {
                    Debug.Log($"[战斗] 敌人行动完成: {action.description} (伤害: {action.damageDealt})");
                }
            }
            else
            {
                // 多段攻击：输出总伤害日志
                if (battleConfig != null && battleConfig.enableDebugLog)
                {
                    Debug.Log($"[战斗] 敌人多段攻击完成，总伤害: {totalDamageDealt}");
                }
            }
        }
        else
        {
            // 无动画管理器时的后备逻辑
            var action = _enemy.ExecuteIntent(_playerState);
            totalDamageDealt = action.damageDealt;
            
            // 多段攻击需要手动造成伤害（因为 ExecuteIntent 不再处理）
            if (isMultiAttack)
            {
                for (int i = 0; i < currentIntent.hitCount; i++)
                {
                    _playerState.TakeDamage(currentIntent.value);
                }
                totalDamageDealt = currentIntent.value * currentIntent.hitCount;
            }
            
            if (battleConfig != null && battleConfig.enableDebugLog)
            {
                Debug.Log($"[战斗] 敌人行动完成: {action.description} (伤害: {totalDamageDealt})");
            }
            
            yield return new WaitForSeconds(0.5f);
        }
        
        // 播放玩家受击动画（如果受到伤害且玩家未死亡）
        // 注意：多段攻击时受击动画在回调中已按需播放，这里跳过
        if (!isMultiAttack && battleAnimManager != null && totalDamageDealt > 0 && !_playerState.IsDead)
        {
            yield return battleAnimManager.PlayPlayerHit();
        }
        
        // 检查玩家死亡
        if (_playerState.IsDead && battleAnimManager != null)
        {
            yield return battleAnimManager.PlayPlayerDie();
        }
        
        // 准备下一回合意图
        _enemy.PrepareNextIntent();
    }
    
    #endregion
    
    #region 公开API
    
    /// <summary>
    /// 获取玩家状态（供UI访问）
    /// </summary>
    public PlayerState GetPlayerState() => _playerState;
    
    /// <summary>
    /// 获取敌人（供UI访问）
    /// </summary>
    public Enemy GetEnemy() => _enemy;
    
    /// <summary>
    /// 获取出招记录器（供UI访问）
    /// </summary>
    public MoveRecorder GetMoveRecorder() => _moveRecorder;
    
    #endregion
    
    private void OnDestroy()
    {
        if (boardManager != null)
        {
            boardManager.OnTilesMatched -= HandleTileMatched;
            boardManager.OnBoardCleared -= HandleBoardCleared;
        }
        
        if (_battleFlowCoroutine != null)
        {
            StopCoroutine(_battleFlowCoroutine);
        }
    }
}
