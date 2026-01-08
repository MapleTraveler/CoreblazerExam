using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Presentation
{
    /// <summary>
    /// 连线绘制器
    /// 负责绘制单条连线并播放淡出动画
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class LineDrawer : MonoBehaviour
    {
        [Header("动画配置")]
        [SerializeField] private float displayDuration = 0.3f;  // 显示时长
        [SerializeField] private float fadeDuration = 0.2f;     // 淡出时长
        
        [Header("线条配置")]
        [SerializeField] private float lineWidth = 0.15f;
        [SerializeField] private Color lineColor = Color.white;
        [SerializeField] private Color glowColor = new Color(1f, 1f, 0.5f, 1f); // 发光色
        
        private LineRenderer _lineRenderer;
        private Material _material;
        
        private void Awake()
        {
            _lineRenderer = GetComponent<LineRenderer>();
            SetupLineRenderer();
        }
        
        private void SetupLineRenderer()
        {
            _lineRenderer.useWorldSpace = true;
            _lineRenderer.startWidth = lineWidth;
            _lineRenderer.endWidth = lineWidth;
            _lineRenderer.numCapVertices = 4;
            _lineRenderer.numCornerVertices = 4;
            
            // 获取材质实例（用于动画修改）
            _material = _lineRenderer.material;
        }
        
        /// <summary>
        /// 绘制连线
        /// </summary>
        /// <param name="worldPoints">世界坐标点列表</param>
        /// <param name="autoDestroy">是否自动销毁</param>
        public void DrawLine(List<Vector3> worldPoints, bool autoDestroy = true)
        {
            if (worldPoints == null || worldPoints.Count < 2)
            {
                if (autoDestroy) Destroy(gameObject);
                return;
            }
            
            _lineRenderer.positionCount = worldPoints.Count;
            _lineRenderer.SetPositions(worldPoints.ToArray());
            
            // 设置颜色
            SetColor(lineColor, glowColor);
            
            if (autoDestroy)
            {
                StartCoroutine(PlayAndDestroy());
            }
        }
        
        /// <summary>
        /// 设置线条颜色
        /// </summary>
        public void SetColor(Color mainColor, Color glow)
        {
            lineColor = mainColor;
            glowColor = glow;
            
            // LineRenderer 渐变色（中间亮，两边稍暗）
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[] 
                { 
                    new GradientColorKey(mainColor, 0f),
                    new GradientColorKey(glow, 0.5f),
                    new GradientColorKey(mainColor, 1f)
                },
                new GradientAlphaKey[] 
                { 
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                }
            );
            _lineRenderer.colorGradient = gradient;
            
            // 如果材质支持 emission
            if (_material != null && _material.HasProperty("_EmissionColor"))
            {
                _material.SetColor("_EmissionColor", glow * 2f);
            }
        }
        
        /// <summary>
        /// 设置线条宽度
        /// </summary>
        public void SetWidth(float width)
        {
            lineWidth = width;
            _lineRenderer.startWidth = width;
            _lineRenderer.endWidth = width;
        }
        
        private IEnumerator PlayAndDestroy()
        {
            // 显示阶段
            yield return new WaitForSeconds(displayDuration);
            
            // 淡出阶段
            float elapsed = 0f;
            float startWidth = lineWidth;
            Color startColor = lineColor;
            
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / fadeDuration;
                
                // 宽度收缩
                float currentWidth = Mathf.Lerp(startWidth, 0f, t);
                _lineRenderer.startWidth = currentWidth;
                _lineRenderer.endWidth = currentWidth;
                
                // 透明度降低
                Color fadeColor = startColor;
                fadeColor.a = Mathf.Lerp(1f, 0f, t);
                
                Gradient gradient = new Gradient();
                gradient.SetKeys(
                    new GradientColorKey[] 
                    { 
                        new GradientColorKey(fadeColor, 0f),
                        new GradientColorKey(glowColor * (1f - t), 0.5f),
                        new GradientColorKey(fadeColor, 1f)
                    },
                    new GradientAlphaKey[] 
                    { 
                        new GradientAlphaKey(1f - t, 0f),
                        new GradientAlphaKey(1f - t, 1f)
                    }
                );
                _lineRenderer.colorGradient = gradient;
                
                yield return null;
            }
            
            Destroy(gameObject);
        }
    }
}

