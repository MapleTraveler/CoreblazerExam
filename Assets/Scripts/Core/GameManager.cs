using System;
using UnityEngine;
using UnityEngine.UI;

namespace Core
{
    /// <summary>
    /// 游戏流程管理器
    /// 负责游戏大状态切换（Title/Battle/Result）
    /// 使用CanvasGroup控制UI显示，而不是SetActive
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public enum GameState { None, Title, Battle, Win, Lose }
    
        [Header("UI Layers (CanvasGroup)")]
        [Tooltip("标题界面层（InGamePanel）")]
        [SerializeField] private CanvasGroup titleLayer;
        [Tooltip("战斗界面层（BattlePanel）")]
        [SerializeField] private CanvasGroup battleLayer;
        [Tooltip("结果界面层（ResultPanel，可选）")]
        [SerializeField] private CanvasGroup resultLayer;
    
        [Header("Battle")]
        [SerializeField] private BattleManager battleManager;
    
        // 状态
        public GameState CurrentState { get; private set; } = GameState.None;
    
        // 事件
        public event Action<GameState, GameState> OnStateChanged; // old, new
    
        public void Initialize()
        {
            // 监听战斗结果
            if (battleManager == null)
            {
#if UNITY_EDITOR
                Debug.LogWarning("[GameManager] BattleManager 未在 Inspector 中赋值！");
#endif
            }
            else
            {
                battleManager.OnBattleEnd += HandleBattleEnd;
            }
        
            // 默认进入 Title
            ChangeState(GameState.Title);
        }
    
        public void ChangeState(GameState newState)
        {
            if (CurrentState == newState) return;
        
            var oldState = CurrentState;
            CurrentState = newState;
        
            // 退出旧状态
            ExitState(oldState);
            // 进入新状态
            EnterState(newState);
        
            OnStateChanged?.Invoke(oldState, newState);
        }
    
        private void ExitState(GameState state)
        {
            switch (state)
            {
                case GameState.Title:
                    SetLayerActive(titleLayer, false);
                    break;
                case GameState.Battle:
                    SetLayerActive(battleLayer, false);
                    break;
                case GameState.Win:
                case GameState.Lose:
                    SetLayerActive(resultLayer, false);
                    break;
            }
        }
    
        private void EnterState(GameState state)
        {
            switch (state)
            {
                case GameState.Title:
                    SetLayerActive(titleLayer, true);
                    // 非战斗状态，激活遮罩阻止交互
                    battleManager?.SetMasksActive(true);
                    break;
                case GameState.Battle:
                    SetLayerActive(battleLayer, true);
                    Debug.Log("[GameManager] 进入 Battle 状态，准备调用 StartBattle...");
                    // 战斗状态，遮罩由 BattleManager 内部控制
                    if (battleManager != null)
                    {
                        Debug.Log("[GameManager] battleManager 不为空，调用 StartBattle");
                        battleManager.StartBattle();
                    }
                    else
                    {
                        Debug.LogError("[GameManager] battleManager 为空！");
                    }
                    break;
                case GameState.Win:
                    SetLayerActive(resultLayer, true);
                    // 非战斗状态，激活遮罩阻止交互
                    battleManager?.SetMasksActive(true);
                    Debug.Log("=== 胜利 ===");
                    break;
                case GameState.Lose:
                    SetLayerActive(resultLayer, true);
                    // 非战斗状态，激活遮罩阻止交互
                    battleManager?.SetMasksActive(true);
                    Debug.Log("=== 失败 ===");
                    break;
            }
        }
    
        /// <summary>
        /// 设置UI层的显示状态（使用CanvasGroup）
        /// </summary>
        private void SetLayerActive(CanvasGroup layer, bool active)
        {
            if (layer == null) return;
            
            //layer.alpha = active ? 1f : 0f;
            layer.interactable = active;
            layer.blocksRaycasts = active;
        }
    
        private void HandleBattleEnd(bool isWin)
        {
            ChangeState(isWin ? GameState.Win : GameState.Lose);
        }
    
        #region Public API
    
        /// <summary>
        /// 开始游戏（从Title进入Battle）
        /// </summary>
        public void StartGame() => ChangeState(GameState.Battle);
    
        /// <summary>
        /// 返回标题画面
        /// </summary>
        public void ReturnToTitle() => ChangeState(GameState.Title);
    
        /// <summary>
        /// 重新开始战斗
        /// </summary>
        public void RestartBattle()
        {
            // 强制退出当前状态并重新进入 Battle
            var oldState = CurrentState;
            CurrentState = GameState.None; // 先置为 None，避免 ChangeState 拦截
            ExitState(oldState);
            
            CurrentState = GameState.Battle;
            EnterState(GameState.Battle);
            OnStateChanged?.Invoke(oldState, GameState.Battle);
        }
    
        #endregion
    
        private void OnDestroy()
        {
            // 清理事件订阅
            if (battleManager != null)
            {
                battleManager.OnBattleEnd -= HandleBattleEnd;
            }
        }
    }
}
