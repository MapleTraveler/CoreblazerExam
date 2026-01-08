using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 方块视图组件
/// 负责方块的显示、动画、点击交互
/// 使用 EventSystem 接口，可被 Canvas 遮罩阻挡
/// </summary>
public class TileView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("组件引用")]
    [SerializeField] private SpriteRenderer backgroundRenderer;
    [SerializeField] private SpriteRenderer iconRenderer;
    [SerializeField] private GameObject selectionHighlight;
    
    [Header("动画配置")]
    [SerializeField] private float selectScale = 1.1f;
    [SerializeField] private float hoverScale = 1.05f;
    
    // 数据
    private Tile _tile;
    private BoardManager _boardManager;
    private Vector3 _originalScale;
    private bool _isSelected;
    private bool _isEmpty;
    
    /// <summary>
    /// 初始化方块视图
    /// </summary>
    public void Initialize(Tile tile, BoardManager boardManager)
    {
        _tile = tile;
        _boardManager = boardManager;
        _originalScale = transform.localScale;
        _isEmpty = false;
        _isSelected = false;
        
        // 设置显示
        UpdateVisual();
        
        if (selectionHighlight != null)
            selectionHighlight.SetActive(false);
    }
    
    /// <summary>
    /// 更新视觉显示
    /// </summary>
    private void UpdateVisual()
    {
        if (_tile == null || _tile.TileType == null) return;
        
        var tileType = _tile.TileType;
        
        // backgroundRenderer 显示背景填充（底图）
        if (backgroundRenderer != null)
        {
            if (tileType.useSolidColor || tileType.backgroundSprite == null)
            {
                // 纯色模式：需要确保有sprite才能显示颜色
                backgroundRenderer.color = tileType.backgroundColor;
            }
            else
            {
                // 背景Sprite模式：使用配置的sprite
                backgroundRenderer.sprite = tileType.backgroundSprite;
                backgroundRenderer.color = Color.white; // 使用原始颜色
            }
            
            backgroundRenderer.enabled = true;
        }
        
        // iconRenderer 显示图标（顶图）
        if (iconRenderer == null) return;
        if (tileType.icon != null)
        {
            iconRenderer.sprite = tileType.icon;
            iconRenderer.enabled = true;
        }
        else
        {
            iconRenderer.enabled = false;
        }
    }
    
    /// <summary>
    /// 设置选中状态
    /// </summary>
    public void SetSelected(bool selected)
    {
        _isSelected = selected;
        
        if (selectionHighlight != null)
            selectionHighlight.SetActive(selected);
        
        // 缩放动画
        transform.localScale = selected ? _originalScale * selectScale : _originalScale;
    }
    
    /// <summary>
    /// 设置为空（已消除）
    /// </summary>
    public void SetEmpty()
    {
        _isEmpty = true;
        
        // 简单的消失效果，实际项目中可以用动画或Tween
        gameObject.SetActive(false);
        
        // TODO: 可以在这里播放消除动画
        // 动画结束后再SetActive(false)
    }
    
    /// <summary>
    /// 播放消除动画
    /// </summary>
    public void PlayMatchAnimation(System.Action onComplete = null)
    {
        // TODO: 实现消除动画
        // 可以用DOTween: transform.DOScale(0, 0.3f).OnComplete(() => { ... });
        
        // 临时实现：直接隐藏
        SetEmpty();
        onComplete?.Invoke();
    }
    
    #region EventSystem 交互（可被 Canvas 遮罩阻挡）
    
    /// <summary>
    /// 点击事件（IPointerClickHandler）
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (_isEmpty) return;
        _boardManager?.OnTileClicked(_tile.Position);
    }
    
    /// <summary>
    /// 鼠标进入事件（IPointerEnterHandler）
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_isEmpty || _isSelected) return;
        transform.localScale = _originalScale * hoverScale;
    }
    
    /// <summary>
    /// 鼠标离开事件（IPointerExitHandler）
    /// </summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        if (_isEmpty) return;
        transform.localScale = _isSelected ? _originalScale * selectScale : _originalScale;
    }
    
    #endregion
    
    #region 公开属性
    
    public Tile Tile => _tile;
    public bool IsEmpty => _isEmpty;
    
    #endregion
}
