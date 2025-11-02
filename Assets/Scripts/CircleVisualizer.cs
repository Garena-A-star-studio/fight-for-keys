using UnityEngine;

/// <summary>
/// 缩圈可视化组件
/// 使用 LineRenderer 显示缩圈效果
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class CircleVisualizer : MonoBehaviour
{
    [Header("Visual Settings")]
    [Tooltip("圆圈颜色")]
    [SerializeField] private Color circleColor = new Color(1f, 0.8f, 0f, 0.8f); // 高亮黄色，带透明度
    
    [Tooltip("线宽")]
    [SerializeField] private float lineWidth = 0.2f;
    
    [Tooltip("圆圈分辨率（分段数）")]
    [SerializeField] private int circleResolution = 64;
    
    private LineRenderer lineRenderer;
    private ArenaShrinkingCircle arenaCircle;
    
    private void Awake()
    {
        // 获取或创建 LineRenderer
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
        }
        
        // 设置 LineRenderer 属性
        SetupLineRenderer();
    }
    
    /// <summary>
    /// 初始化可视化
    /// </summary>
    public void Initialize(ArenaShrinkingCircle circle)
    {
        arenaCircle = circle;
        UpdateCircle(arenaCircle != null ? arenaCircle.GetCurrentRadius() : 7f);
    }
    
    /// <summary>
    /// 设置 LineRenderer 属性
    /// </summary>
    private void SetupLineRenderer()
    {
        lineRenderer.useWorldSpace = true;
        lineRenderer.material = CreateDefaultMaterial();
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.startColor = circleColor;
        lineRenderer.endColor = circleColor;
        lineRenderer.positionCount = circleResolution + 1; // +1 用于闭合圆圈
    }
    
    /// <summary>
    /// 创建默认材质（如果场景中没有材质）
    /// </summary>
    private Material CreateDefaultMaterial()
    {
        Material mat = new Material(Shader.Find("Sprites/Default"));
        mat.color = circleColor;
        return mat;
    }
    
    /// <summary>
    /// 更新圆圈大小
    /// </summary>
    public void UpdateCircle(float radius)
    {
        if (lineRenderer == null)
        {
            SetupLineRenderer();
        }
        
        Vector3 center = arenaCircle != null ? arenaCircle.GetCircleCenter() : Vector3.zero;
        
        // 设置圆圈位置（略高于地面）
        transform.position = new Vector3(center.x, 0.1f, center.z);
        
        // 计算圆圈点（世界坐标）
        float angleStep = 360f / circleResolution;
        
        for (int i = 0; i <= circleResolution; i++)
        {
            float angle = i * angleStep * Mathf.Deg2Rad;
            Vector3 point = new Vector3(
                center.x + Mathf.Cos(angle) * radius,
                center.y + 0.1f, // 略高于地面
                center.z + Mathf.Sin(angle) * radius
            );
            
            lineRenderer.SetPosition(i, point);
        }
    }
    
    /// <summary>
    /// 更新颜色（可选）
    /// </summary>
    public void SetColor(Color color)
    {
        circleColor = color;
        if (lineRenderer != null)
        {
            lineRenderer.startColor = circleColor;
            lineRenderer.endColor = circleColor;
        }
    }
    
    /// <summary>
    /// 更新线宽（可选）
    /// </summary>
    public void SetLineWidth(float width)
    {
        lineWidth = width;
        if (lineRenderer != null)
        {
            lineRenderer.startWidth = lineWidth;
            lineRenderer.endWidth = lineWidth;
        }
    }
}

