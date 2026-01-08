using System.Collections.Generic;
using Data;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// 出招栏 UI
    /// 显示当前回合已记录的招式图标（最多3个）
    /// </summary>
    public class MoveSlotUI : MonoBehaviour
    {
        [Header("容器")]
        [Tooltip("招式图标的父容器（Horizontal Layout Group）")]
        [SerializeField] private Transform slotContainer;
        
        [Header("预制体")]
        [Tooltip("招式图标预制体（需要有 Image 组件）")]
        [SerializeField] private GameObject slotPrefab;
        
        [Header("配置")]
        [Tooltip("最大槽位数")]
        [SerializeField] private int maxSlots = 3;
        
        // 当前显示的图标列表
        private List<GameObject> _activeSlots = new List<GameObject>();
        
        // 引用的 MoveRecorder（由 BattleManager 传入）
        private MoveRecorder _moveRecorder;
        
        /// <summary>
        /// 初始化，绑定 MoveRecorder 事件
        /// </summary>
        public void Initialize(MoveRecorder moveRecorder)
        {
            // 先取消旧的订阅（防止重复订阅）
            if (_moveRecorder != null)
            {
                _moveRecorder.OnMoveRecorded -= HandleMoveRecorded;
                _moveRecorder.OnMovesCleared -= HandleMovesCleared;
            }
            
            _moveRecorder = moveRecorder;
            
            if (_moveRecorder != null)
            {
                _moveRecorder.OnMoveRecorded += HandleMoveRecorded;
                _moveRecorder.OnMovesCleared += HandleMovesCleared;
            }
            
            // 清空现有显示
            ClearAllSlots();
        }
        
        /// <summary>
        /// 处理出招记录事件
        /// </summary>
        private void HandleMoveRecorded(TileTypeSO tileType, int slotIndex)
        {
            if (tileType == null) return;
            if (slotIndex >= maxSlots) return;
            
            AddSlot(tileType);
        }
        
        /// <summary>
        /// 处理出招清空事件
        /// </summary>
        private void HandleMovesCleared()
        {
            ClearAllSlots();
        }
        
        /// <summary>
        /// 添加一个招式图标
        /// </summary>
        private void AddSlot(TileTypeSO tileType)
        {
            if (slotContainer == null || slotPrefab == null)
            {
                Debug.LogWarning("[MoveSlotUI] slotContainer 或 slotPrefab 未配置！");
                return;
            }
            
            // 实例化图标
            var slotObj = Instantiate(slotPrefab, slotContainer);
            slotObj.SetActive(true);
            slotObj.transform.SetAsLastSibling();
            
            // 设置图标
            var image = slotObj.GetComponent<Image>();
            if (image != null && tileType.icon != null)
            {
                image.sprite = tileType.icon;
                image.color = Color.white; // 确保可见
            }
            
            _activeSlots.Add(slotObj);
        }
        
        /// <summary>
        /// 清空所有招式图标
        /// </summary>
        public void ClearAllSlots()
        {
            foreach (var slot in _activeSlots)
            {
                if (slot != null)
                {
                    Destroy(slot);
                }
            }
            _activeSlots.Clear();
        }
        
        /// <summary>
        /// 手动刷新显示（根据 MoveRecorder 当前状态）
        /// </summary>
        public void RefreshDisplay()
        {
            ClearAllSlots();
            
            if (_moveRecorder == null) return;
            
            foreach (var tileType in _moveRecorder.CurrentMoves)
            {
                AddSlot(tileType);
            }
        }
        
        private void OnDestroy()
        {
            // 取消事件订阅
            if (_moveRecorder != null)
            {
                _moveRecorder.OnMoveRecorded -= HandleMoveRecorded;
                _moveRecorder.OnMovesCleared -= HandleMovesCleared;
            }
        }
    }
}

