using System;
using System.Collections;
using System.Collections.Generic;
using Data;
using UnityEngine;

namespace Presentation
{
    /// <summary>
    /// 战斗动画管理器
    /// 协调玩家和敌人的 Spine 动画播放
    /// </summary>
    public class BattleAnimManager : MonoBehaviour
    {
        [Header("动画控制器")]
        [SerializeField] private SpineAnimController playerAnimController;
        [SerializeField] private SpineAnimController enemyAnimController;
        
        [Header("Spine 挂载点")]
        [Tooltip("玩家 Spine 实例化的父节点")]
        [SerializeField] private Transform playerSpineRoot;
        [Tooltip("敌人 Spine 实例化的父节点")]
        [SerializeField] private Transform enemySpineRoot;
        
        [Header("配置")]
        [SerializeField] private float defaultAnimDelay = 0.1f; // 动画之间的默认间隔
        
        // 当前配置缓存
        private CharacterConfigSO _playerConfig;
        private EnemyConfigSO _enemyConfig;
        
        // 实例化的 Spine 对象
        private GameObject _playerSpineInstance;
        private GameObject _enemySpineInstance;
        
        // 事件
        public event Action OnPlayerAnimComplete;
        public event Action OnEnemyAnimComplete;
        
        #region 初始化
        
        /// <summary>
        /// 初始化战斗动画（实例化 Spine 并配置）
        /// </summary>
        public void Initialize(CharacterConfigSO playerConfig, EnemyConfigSO enemyConfig)
        {
            _playerConfig = playerConfig;
            _enemyConfig = enemyConfig;
            
            // 清理旧实例
            CleanupInstances();
            
            // 实例化玩家 Spine
            if (playerConfig != null && playerConfig.spinePrefab != null && playerSpineRoot != null)
            {
                _playerSpineInstance = Instantiate(playerConfig.spinePrefab, playerSpineRoot);
                _playerSpineInstance.transform.localPosition = Vector3.zero;
                _playerSpineInstance.transform.localRotation = Quaternion.identity;
                
                // 获取或添加动画控制器
                playerAnimController = _playerSpineInstance.GetComponent<SpineAnimController>();
                if (playerAnimController == null)
                {
                    playerAnimController = _playerSpineInstance.AddComponent<SpineAnimController>();
                }
                
                playerAnimController.SetIdleAnimation(playerConfig.idleAnimName);
            }
            
            // 实例化敌人 Spine
            if (enemyConfig != null && enemyConfig.spinePrefab != null && enemySpineRoot != null)
            {
                _enemySpineInstance = Instantiate(enemyConfig.spinePrefab, enemySpineRoot);
                _enemySpineInstance.transform.localPosition = Vector3.zero;
                _enemySpineInstance.transform.localRotation = Quaternion.identity;
                
                enemyAnimController = _enemySpineInstance.GetComponent<SpineAnimController>();
                if (enemyAnimController == null)
                {
                    enemyAnimController = _enemySpineInstance.AddComponent<SpineAnimController>();
                }
                
                enemyAnimController.SetIdleAnimation(enemyConfig.idleAnimName);
            }
        }
        
        private void CleanupInstances()
        {
            if (_playerSpineInstance != null)
            {
                Destroy(_playerSpineInstance);
                _playerSpineInstance = null;
            }
            
            if (_enemySpineInstance != null)
            {
                Destroy(_enemySpineInstance);
                _enemySpineInstance = null;
            }
            
            playerAnimController = null;
            enemyAnimController = null;
        }
        
        #endregion
        
        #region 出场动画
        
        /// <summary>
        /// 播放出场动画（战斗开始时调用）
        /// </summary>
        public IEnumerator PlayStartAnimations()
        {
            // 同时播放敌我出场动画
            Coroutine playerStart = null;
            Coroutine enemyStart = null;
            
            if (playerAnimController != null && _playerConfig != null && 
                !string.IsNullOrEmpty(_playerConfig.startAnimName))
            {
                playerStart = StartCoroutine(playerAnimController.PlayAndWait(_playerConfig.startAnimName));
            }
            
            if (enemyAnimController != null && _enemyConfig != null && 
                !string.IsNullOrEmpty(_enemyConfig.startAnimName))
            {
                enemyStart = StartCoroutine(enemyAnimController.PlayAndWait(_enemyConfig.startAnimName));
            }
            
            // 等待两个都完成
            if (playerStart != null) yield return playerStart;
            if (enemyStart != null) yield return enemyStart;
            
            // 进入 Idle
            PlayBothIdle();
        }
        
        #endregion
        
        #region 玩家出招动画
        
        /// <summary>
        /// 播放玩家出招动画（根据 TileType 配置）
        /// </summary>
        /// <param name="tileType">招式类型</param>
        /// <param name="onDamagePoint">伤害点回调（可选）</param>
        public IEnumerator PlayPlayerMove(TileTypeSO tileType, Action onDamagePoint = null)
        {
            if (playerAnimController == null || tileType == null)
            {
                yield break;
            }
            
            var animSequence = tileType.animationSequence;
            
            // 没有配置动画序列，使用默认攻击
            if (animSequence == null || animSequence.Count == 0)
            {
                yield return playerAnimController.PlayAndWait("Attack");
                onDamagePoint?.Invoke();
                yield break;
            }
            
            // 检查是否有动画事件配置
            if (tileType.damageEvent != null && tileType.damageEvent.enabled)
            {
                // 带回调的动画播放
                int targetIndex = tileType.damageEvent.animationIndex;
                float normalizedTime = tileType.damageEvent.normalizedTime;
                
                for (int i = 0; i < animSequence.Count; i++)
                {
                    string animName = animSequence[i];
                    if (string.IsNullOrEmpty(animName)) continue;
                    
                    if (i == targetIndex)
                    {
                        // 在指定动画的指定时间点触发回调
                        yield return playerAnimController.PlayWithCallback(
                            animName, 
                            normalizedTime, 
                            onDamagePoint, 
                            false
                        );
                    }
                    else
                    {
                        yield return playerAnimController.PlayAndWait(animName, false);
                    }
                }
            }
            else
            {
                // 不带回调，播完序列再触发
                yield return playerAnimController.PlaySequenceAndWait(animSequence, false);
                onDamagePoint?.Invoke();
            }
            
            // 返回 Idle
            playerAnimController.PlayIdle();
        }
        
        /// <summary>
        /// 播放玩家受击动画
        /// </summary>
        public IEnumerator PlayPlayerHit()
        {
            if (playerAnimController == null || _playerConfig == null) yield break;
            
            // 注意：CharacterConfigSO 里没有 hitAnimName，用默认 "Hit"
            string hitAnim = "Hit";
            if (playerAnimController.HasAnimation(hitAnim))
            {
                yield return playerAnimController.PlayAndWait(hitAnim);
            }
        }
        
        /// <summary>
        /// 播放玩家死亡动画
        /// </summary>
        public IEnumerator PlayPlayerDie()
        {
            if (playerAnimController == null || _playerConfig == null) yield break;
            
            if (!string.IsNullOrEmpty(_playerConfig.dieAnimName))
            {
                yield return playerAnimController.PlayAndWait(_playerConfig.dieAnimName, false);
            }
        }
        
        #endregion
        
        #region 敌人动画
        
        /// <summary>
        /// 播放敌人行动动画
        /// </summary>
        /// <param name="action">敌人行动配置</param>
        /// <param name="onHit">每次命中回调（多段攻击会多次调用），参数为当前第几次（从0开始）</param>
        public IEnumerator PlayEnemyAction(EnemyActionPattern action, Action<int> onHit = null)
        {
            if (enemyAnimController == null || action == null)
            {
                yield break;
            }
            
            // 多段攻击：播放一次动画，期间按间隔触发多次伤害
            if (action.actionType == EnemyActionType.MultiAttack && action.hitCount > 1)
            {
                // 播放动画（不等待完成）
                if (!string.IsNullOrEmpty(action.animationName))
                {
                    enemyAnimController.Play(action.animationName, false);
                }
                
                // 按间隔触发伤害
                for (int i = 0; i < action.hitCount; i++)
                {
                    onHit?.Invoke(i);
                    
                    // 攻击间隔（最后一次不等待）
                    if (i < action.hitCount - 1)
                    {
                        yield return new WaitForSeconds(action.hitInterval);
                    }
                }
                
                // 等待动画剩余部分完成（如果动画比伤害序列长）
                float totalHitTime = (action.hitCount - 1) * action.hitInterval;
                float animDuration = enemyAnimController.GetAnimationDuration(action.animationName);
                if (animDuration > totalHitTime)
                {
                    yield return new WaitForSeconds(animDuration - totalHitTime);
                }
            }
            else
            {
                // 单次行动：播放完动画再触发
                if (!string.IsNullOrEmpty(action.animationName))
                {
                    yield return enemyAnimController.PlayAndWait(action.animationName, false);
                }
                
                onHit?.Invoke(0);
            }
            
            // 返回 Idle
            enemyAnimController.PlayIdle();
        }
        
        /// <summary>
        /// 播放敌人受击动画
        /// </summary>
        public IEnumerator PlayEnemyHit()
        {
            if (enemyAnimController == null) yield break;
            
            string hitAnim = "Hit"; // 默认受击动画名
            if (enemyAnimController.HasAnimation(hitAnim))
            {
                yield return enemyAnimController.PlayAndWait(hitAnim);
            }
        }
        
        /// <summary>
        /// 播放敌人死亡动画
        /// </summary>
        public IEnumerator PlayEnemyDie()
        {
            if (enemyAnimController == null || _enemyConfig == null) yield break;
            
            if (!string.IsNullOrEmpty(_enemyConfig.dieAnimName))
            {
                yield return enemyAnimController.PlayAndWait(_enemyConfig.dieAnimName, false);
            }
        }
        
        #endregion
        
        #region 通用
        
        /// <summary>
        /// 双方都进入 Idle
        /// </summary>
        public void PlayBothIdle()
        {
            playerAnimController?.PlayIdle();
            enemyAnimController?.PlayIdle();
        }
        
        /// <summary>
        /// 获取玩家动画控制器
        /// </summary>
        public SpineAnimController GetPlayerAnimController() => playerAnimController;
        
        /// <summary>
        /// 获取敌人动画控制器
        /// </summary>
        public SpineAnimController GetEnemyAnimController() => enemyAnimController;
        
        #endregion
        
        private void OnDestroy()
        {
            CleanupInstances();
        }
    }
}

