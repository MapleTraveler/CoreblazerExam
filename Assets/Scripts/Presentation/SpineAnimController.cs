using System;
using System.Collections;
using System.Collections.Generic;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace Presentation
{
    /// <summary>
    /// Spine 动画控制器
    /// 封装 SkeletonAnimation 的常用操作，提供协程等待接口
    /// </summary>
    public class SpineAnimController : MonoBehaviour
    {
        [Header("组件引用")]
        [SerializeField] private SkeletonAnimation skeletonAnimation;
        
        [Header("默认动画")]
        [SerializeField] private string defaultIdleAnim = "Idle";
        [SerializeField] private bool loopIdle = true;
        
        // 内部状态
        private Spine.AnimationState _animState;
        private bool _isInitialized = false;
        
        // 事件：动画播放完成
        public event Action<string> OnAnimationComplete;
        // 事件：动画事件触发（Spine 自带事件）
        public event Action<string, Spine.Event> OnSpineEvent;
        
        #region 初始化
        
        private void Awake()
        {
            TryInitialize();
        }
        
        /// <summary>
        /// 尝试初始化（自动获取组件）
        /// </summary>
        public void TryInitialize()
        {
            if (_isInitialized) return;
            
            if (skeletonAnimation == null)
            {
                skeletonAnimation = GetComponent<SkeletonAnimation>();
            }
            
            if (skeletonAnimation == null)
            {
                Debug.LogWarning($"[SpineAnimController] {gameObject.name} 未找到 SkeletonAnimation 组件！");
                return;
            }
            
            _animState = skeletonAnimation.AnimationState;
            
            // 订阅动画完成事件
            _animState.Complete += HandleAnimationComplete;
            _animState.Event += HandleSpineEvent;
            
            _isInitialized = true;
        }
        
        /// <summary>
        /// 外部设置 SkeletonAnimation 引用（用于动态实例化的情况）
        /// </summary>
        public void SetSkeletonAnimation(SkeletonAnimation skeleton)
        {
            // 先取消旧的订阅
            if (_animState != null)
            {
                _animState.Complete -= HandleAnimationComplete;
                _animState.Event -= HandleSpineEvent;
            }
            
            skeletonAnimation = skeleton;
            _isInitialized = false;
            TryInitialize();
        }
        
        #endregion
        
        #region 基础播放
        
        /// <summary>
        /// 播放动画（立即切换）
        /// </summary>
        /// <param name="animName">动画名称</param>
        /// <param name="loop">是否循环</param>
        /// <param name="trackIndex">轨道索引（默认0）</param>
        /// <returns>TrackEntry，可用于进一步控制</returns>
        public TrackEntry Play(string animName, bool loop = false, int trackIndex = 0)
        {
            if (!_isInitialized || _animState == null)
            {
                Debug.LogWarning($"[SpineAnimController] 未初始化，无法播放 {animName}");
                return null;
            }
            
            if (string.IsNullOrEmpty(animName))
            {
                Debug.LogWarning("[SpineAnimController] 动画名为空！");
                return null;
            }
            
            var track = _animState.SetAnimation(trackIndex, animName, loop);
            return track;
        }
        
        /// <summary>
        /// 队列播放（等当前动画结束后播放）
        /// </summary>
        public TrackEntry AddToQueue(string animName, bool loop = false, float delay = 0f, int trackIndex = 0)
        {
            if (!_isInitialized || _animState == null) return null;
            
            return _animState.AddAnimation(trackIndex, animName, loop, delay);
        }
        
        /// <summary>
        /// 播放 Idle 动画
        /// </summary>
        public void PlayIdle()
        {
            Play(defaultIdleAnim, loopIdle);
        }
        
        /// <summary>
        /// 设置 Idle 动画名称
        /// </summary>
        public void SetIdleAnimation(string idleAnim, bool loop = true)
        {
            defaultIdleAnim = idleAnim;
            loopIdle = loop;
        }
        
        #endregion
        
        #region 协程等待
        
        /// <summary>
        /// 播放动画并等待完成（协程）
        /// </summary>
        public IEnumerator PlayAndWait(string animName, bool returnToIdle = true)
        {
            if (!_isInitialized)
            {
                Debug.LogWarning($"[SpineAnimController] 未初始化，跳过 {animName}");
                yield break;
            }
            
            var track = Play(animName, false);
            if (track == null) yield break;
            
            // 等待动画完成
            yield return new WaitForSpineAnimation(track);
            
            // 返回 Idle
            if (returnToIdle)
            {
                PlayIdle();
            }
        }
        
        /// <summary>
        /// 播放动画序列并等待全部完成（协程）
        /// </summary>
        /// <param name="animNames">动画名称列表</param>
        /// <param name="returnToIdle">序列结束后是否返回 Idle</param>
        public IEnumerator PlaySequenceAndWait(List<string> animNames, bool returnToIdle = true)
        {
            if (!_isInitialized || animNames == null || animNames.Count == 0)
            {
                yield break;
            }
            
            foreach (var animName in animNames)
            {
                if (string.IsNullOrEmpty(animName)) continue;
                
                yield return PlayAndWait(animName, false);
            }
            
            if (returnToIdle)
            {
                PlayIdle();
            }
        }
        
        /// <summary>
        /// 播放动画，在指定归一化时间点触发回调（协程）
        /// </summary>
        /// <param name="animName">动画名称</param>
        /// <param name="normalizedTime">归一化时间（0-1）</param>
        /// <param name="onTrigger">触发回调</param>
        /// <param name="returnToIdle">动画结束后是否返回 Idle</param>
        public IEnumerator PlayWithCallback(string animName, float normalizedTime, Action onTrigger, bool returnToIdle = true)
        {
            if (!_isInitialized)
            {
                yield break;
            }
            
            var track = Play(animName, false);
            if (track == null) yield break;
            
            float duration = track.Animation.Duration;
            float triggerTime = duration * Mathf.Clamp01(normalizedTime);
            float elapsed = 0f;
            bool triggered = false;
            
            while (!track.IsComplete)
            {
                elapsed += Time.deltaTime;
                
                if (!triggered && elapsed >= triggerTime)
                {
                    triggered = true;
                    onTrigger?.Invoke();
                }
                
                yield return null;
            }
            
            // 如果动画太短，确保回调被触发
            if (!triggered)
            {
                onTrigger?.Invoke();
            }
            
            if (returnToIdle)
            {
                PlayIdle();
            }
        }
        
        #endregion
        
        #region 事件处理
        
        private void HandleAnimationComplete(TrackEntry trackEntry)
        {
            OnAnimationComplete?.Invoke(trackEntry.Animation.Name);
        }
        
        private void HandleSpineEvent(TrackEntry trackEntry, Spine.Event e)
        {
            OnSpineEvent?.Invoke(trackEntry.Animation.Name, e);
        }
        
        #endregion
        
        #region 工具方法
        
        /// <summary>
        /// 检查动画是否存在
        /// </summary>
        public bool HasAnimation(string animName)
        {
            if (skeletonAnimation == null || skeletonAnimation.Skeleton == null) return false;
            return skeletonAnimation.Skeleton.Data.FindAnimation(animName) != null;
        }
        
        /// <summary>
        /// 获取动画时长
        /// </summary>
        public float GetAnimationDuration(string animName)
        {
            if (skeletonAnimation == null || skeletonAnimation.Skeleton == null) return 0f;
            
            var anim = skeletonAnimation.Skeleton.Data.FindAnimation(animName);
            return anim?.Duration ?? 0f;
        }
        
        /// <summary>
        /// 获取当前播放的动画名
        /// </summary>
        public string GetCurrentAnimationName(int trackIndex = 0)
        {
            if (_animState == null) return null;
            var current = _animState.GetCurrent(trackIndex);
            return current?.Animation?.Name;
        }
        
        /// <summary>
        /// 设置时间缩放（播放速度）
        /// </summary>
        public void SetTimeScale(float scale)
        {
            if (_animState != null)
            {
                _animState.TimeScale = scale;
            }
        }
        
        #endregion
        
        private void OnDestroy()
        {
            if (_animState != null)
            {
                _animState.Complete -= HandleAnimationComplete;
                _animState.Event -= HandleSpineEvent;
            }
        }
    }
    
    /// <summary>
    /// 自定义 YieldInstruction：等待 Spine 动画完成
    /// </summary>
    public class WaitForSpineAnimation : CustomYieldInstruction
    {
        private TrackEntry _trackEntry;
        
        public WaitForSpineAnimation(TrackEntry trackEntry)
        {
            _trackEntry = trackEntry;
        }
        
        public override bool keepWaiting
        {
            get
            {
                if (_trackEntry == null) return false;
                return !_trackEntry.IsComplete;
            }
        }
    }
}

