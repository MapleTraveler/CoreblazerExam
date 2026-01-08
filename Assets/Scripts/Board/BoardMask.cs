using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 全屏遮罩层
/// 用于阻挡所有 EventSystem 交互（包括 2D Sprite 和 UI）
/// 需要配合 Physics2DRaycaster 使用
/// </summary>
[RequireComponent(typeof(Image))]
public class BoardMask : MonoBehaviour
{
    private Image _maskImage;
    private bool _isActive = false;
    
    public bool IsActive => _isActive;
    
    private void Awake()
    {
        _maskImage = GetComponent<Image>();
        
        // 确保 Image 配置正确
        if (_maskImage != null)
        {
            // 完全透明，但仍然拦截射线
            _maskImage.color = new Color(0, 0, 0, 0);
            _maskImage.raycastTarget = true;
        }
    }
    
    /// <summary>
    /// 激活遮罩（阻止交互）
    /// </summary>
    public void EnableMask()
    {
        _isActive = true;
        gameObject.SetActive(true);
    }
    
    /// <summary>
    /// 禁用遮罩（允许交互）
    /// </summary>
    public void DisableMask()
    {
        _isActive = false;
        gameObject.SetActive(false);
    }
    
    /// <summary>
    /// 设置遮罩状态
    /// </summary>
    public void SetActive(bool active)
    {
        if (active)
            EnableMask();
        else
            DisableMask();
    }
}
