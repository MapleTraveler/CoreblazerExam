using System;
using Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// 战斗 UI 总控
    /// 连接战斗逻辑和 UI 显示
    /// </summary>
    public class BattleUIManager : MonoBehaviour
    {
        [Header("角色 UI 控制器")]
        [SerializeField] private CharacterUIController playerUI;
        [SerializeField] private CharacterUIController enemyUI;
        
        [Header("名字显示")]
        [SerializeField] private TextMeshProUGUI playerNameText;
        [SerializeField] private TextMeshProUGUI enemyNameText;
        
        [Header("回合信息")]
        [SerializeField] private TextMeshProUGUI turnText;
        [SerializeField] private TextMeshProUGUI stateText;
        
        [Header("功能按钮")]
        [SerializeField] private Button endTurnButton;

        
        // 引用
        private BattleManager _battleManager;
        private PlayerState _playerState;
        private Enemy _enemy;
        
        // 事件
        public event Action OnEndTurnClicked;
        
        #region 初始化
        
        /// <summary>
        /// 初始化 UI（由 BattleManager 调用）
        /// </summary>
        public void Initialize(BattleManager battleManager, CharacterConfigSO playerConfig, EnemyConfigSO enemyConfig)
        {
            _battleManager = battleManager;
            
            // 设置名字
            if (playerNameText != null && playerConfig != null)
            {
                playerNameText.text = playerConfig.characterName;
            }
            
            if (enemyNameText != null && enemyConfig != null)
            {
                enemyNameText.text = enemyConfig.enemyName;
            }
            
            // 绑定按钮
            if (endTurnButton != null)
            {
                endTurnButton.onClick.RemoveAllListeners();
                endTurnButton.onClick.AddListener(HandleEndTurnClick);
            }
            // 注意：教学按钮和暂停按钮由 GameUIManager 绑定
            
            // 订阅战斗事件（先取消旧订阅）
            if (_battleManager != null)
            {
                _battleManager.OnStateChanged -= HandleStateChanged;
                _battleManager.OnTurnStart -= HandleTurnStart;
                _battleManager.OnBattleEnd -= HandleBattleEnd;
                
                _battleManager.OnStateChanged += HandleStateChanged;
                _battleManager.OnTurnStart += HandleTurnStart;
                _battleManager.OnBattleEnd += HandleBattleEnd;
            }
        }
        
        /// <summary>
        /// 绑定玩家和敌人状态（战斗初始化后调用）
        /// </summary>
        public void BindCombatants(PlayerState playerState, Enemy enemy)
        {
            // 先取消旧的订阅
            if (_playerState != null)
            {
                _playerState.OnHPChanged -= HandlePlayerHPChanged;
            }
            if (_enemy != null)
            {
                _enemy.OnHPChanged -= HandleEnemyHPChanged;
                _enemy.OnIntentChanged -= HandleEnemyIntentChanged;
            }
            
            _playerState = playerState;
            _enemy = enemy;
            
            // 初始化 HP 显示
            if (playerUI != null && _playerState != null)
            {
                playerUI.InitHP(_playerState.MaxHP, _playerState.CurrentHP);
                _playerState.OnHPChanged += HandlePlayerHPChanged;
            }
            
            if (enemyUI != null && _enemy != null)
            {
                enemyUI.InitHP(_enemy.MaxHP, _enemy.CurrentHP);
                _enemy.OnHPChanged += HandleEnemyHPChanged;
                _enemy.OnIntentChanged += HandleEnemyIntentChanged;
                
                // 显示初始意图
                if (_enemy.CurrentIntent != null)
                {
                    enemyUI.UpdateIntent(_enemy.CurrentIntent);
                }
            }
        }
        
        #endregion
        
        #region 事件处理
        
        private void HandlePlayerHPChanged(int current, int max)
        {
            if (playerUI != null)
            {
                playerUI.SetHP(current);
            }
        }
        
        private void HandleEnemyHPChanged(int current, int max)
        {
            if (enemyUI != null)
            {
                enemyUI.SetHP(current);
            }
        }
        
        private void HandleEnemyIntentChanged(EnemyActionPattern intent)
        {
            if (enemyUI != null)
            {
                enemyUI.UpdateIntent(intent);
            }
        }
        
        private void HandleStateChanged(BattleManager.BattleState state)
        {
            // 更新状态文字
            if (stateText != null)
            {
                stateText.text = GetStateDisplayName(state);
            }
            
            // 控制结束回合按钮
            if (endTurnButton != null)
            {
                endTurnButton.interactable = (state == BattleManager.BattleState.PlayerTurn);
            }
            
            // 敌人行动时隐藏意图（因为正在执行）
            if (state == BattleManager.BattleState.EnemyTurn && enemyUI != null)
            {
                enemyUI.HideIntent();
            }
        }
        
        private void HandleTurnStart(int turn)
        {
            if (turnText != null)
            {
                turnText.text = $"回合 {turn}";
            }
        }
        
        private void HandleBattleEnd(bool isWin)
        {
            if (stateText != null)
            {
                stateText.text = isWin ? "胜利!" : "失败...";
            }
            
            if (endTurnButton != null)
            {
                endTurnButton.interactable = false;
            }
        }
        
        private string GetStateDisplayName(BattleManager.BattleState state)
        {
            return state switch
            {
                BattleManager.BattleState.Initialize => "准备中...",
                BattleManager.BattleState.PlayerTurn => "你的回合",
                BattleManager.BattleState.PlayerResolve => "出招中...",
                BattleManager.BattleState.EnemyTurn => "敌人回合",
                BattleManager.BattleState.End => "战斗结束",
                _ => ""
            };
        }
        
        #endregion
        
        #region 按钮处理
        
        private void HandleEndTurnClick()
        {
            _battleManager?.EndPlayerTurn();
            OnEndTurnClicked?.Invoke();
        }
        
        // 注意：暂停和教学相关的方法已移至 GameUIManager
        
        #endregion
        
        #region 公开 API
        
        /// <summary>
        /// 设置玩家 UI 控制器（用于动态绑定）
        /// </summary>
        public void SetPlayerUI(CharacterUIController ui)
        {
            playerUI = ui;
        }
        
        /// <summary>
        /// 设置敌人 UI 控制器（用于动态绑定）
        /// </summary>
        public void SetEnemyUI(CharacterUIController ui)
        {
            enemyUI = ui;
        }
        
        #endregion
        
        private void OnDestroy()
        {
            // 恢复时间缩放
            Time.timeScale = 1f;
            
            // 取消订阅
            if (_battleManager != null)
            {
                _battleManager.OnStateChanged -= HandleStateChanged;
                _battleManager.OnTurnStart -= HandleTurnStart;
                _battleManager.OnBattleEnd -= HandleBattleEnd;
            }
            
            if (_playerState != null)
            {
                _playerState.OnHPChanged -= HandlePlayerHPChanged;
            }
            
            if (_enemy != null)
            {
                _enemy.OnHPChanged -= HandleEnemyHPChanged;
                _enemy.OnIntentChanged -= HandleEnemyIntentChanged;
            }
        }
    }
}

