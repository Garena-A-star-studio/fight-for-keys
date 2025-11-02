using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 擂台缩圈系统管理器
/// 管理圈的大小、位置、收缩速度，检测玩家位置并更新质量
/// </summary>
public class ArenaShrinkingCircle : MonoBehaviour
{
    [Header("Arena Settings")]
    [Tooltip("擂台大小（正方形边长）")]
    [SerializeField] private float arenaSize = 10f;
    
    [Tooltip("擂台中心位置")]
    [SerializeField] private Vector3 arenaCenter = new Vector3(0f, -2.5f, 0f);
    
    [Header("Circle Settings")]
    [Tooltip("初始半径")]
    [SerializeField] private float initialRadius = 7f;
    
    [Tooltip("最小半径")]
    [SerializeField] private float minRadius = 1f;
    
    [Tooltip("收缩速度（米/秒）")]
    [SerializeField] private float shrinkSpeed = 0.5f;
    
    [Header("Mass Change Settings")]
    [Tooltip("圈内质量增加速度（每秒）")]
    [SerializeField] private float massIncreasePerSecond = 0.05f;
    
    [Tooltip("圈外质量减少速度（每秒）")]
    [SerializeField] private float massDecreasePerSecond = 0.1f;
    
    [Header("Debug")]
    [SerializeField] private bool debugMode = true;
    
    // 当前圈半径
    private float currentRadius;
    
    // 游戏状态
    private bool isGameRunning = false; // 初始不运行，等待IntroMenu完成
    private bool isPaused = true; // 初始暂停
    private GameState currentGameState = GameState.ReadyToStart; // 初始状态为ReadyToStart
    
    // 玩家控制器列表
    private List<AllInOneAnimalController> players = new List<AllInOneAnimalController>();
    
    // 可视化组件引用
    private CircleVisualizer visualizer;
    
    private void Start()
    {
        // 初始化圈半径
        currentRadius = initialRadius;
        
        // 查找或创建可视化组件
        visualizer = GetComponent<CircleVisualizer>();
        if (visualizer == null)
        {
            visualizer = gameObject.AddComponent<CircleVisualizer>();
        }
        visualizer.Initialize(this);
        
        // 更新可视化
        visualizer.UpdateCircle(currentRadius);
        
        Debug.Log($"[Arena] ✅ Arena Shrinking Circle initialized. Radius: {currentRadius:F2}m");
    }
    
    private void Update()
    {
        // 只在Playing状态时更新
        if (currentGameState != GameState.Playing)
        {
            return;
        }
        
        // 如果游戏暂停，不更新
        if (isPaused || !isGameRunning)
        {
            return;
        }
        
        // 更新圈半径
        UpdateCircleRadius();
        
        // 更新玩家质量
        CheckPlayersInCircle();
        
        // 更新可视化
        if (visualizer != null)
        {
            visualizer.UpdateCircle(currentRadius);
        }
    }
    
    /// <summary>
    /// 更新圈半径（收缩）
    /// </summary>
    private void UpdateCircleRadius()
    {
        if (currentRadius > minRadius)
        {
            currentRadius -= shrinkSpeed * Time.deltaTime;
            currentRadius = Mathf.Max(currentRadius, minRadius);
            
            if (debugMode && Time.frameCount % 60 == 0) // 每60帧打印一次
            {
                Debug.Log($"[Arena] Circle radius: {currentRadius:F2}m");
            }
        }
    }
    
    /// <summary>
    /// 检测玩家位置并更新质量
    /// </summary>
    private void CheckPlayersInCircle()
    {
        // 查找场景中的所有玩家
        AllInOneAnimalController[] allPlayers = FindObjectsOfType<AllInOneAnimalController>();
        
        // 更新玩家列表
        players.Clear();
        foreach (var player in allPlayers)
        {
            if (player != null && !player.IsDefeated)
            {
                players.Add(player);
            }
        }
        
        // 计算质量变化（基于时间）
        float massDelta = Time.deltaTime;
        
        // 检测每个玩家是否在圈内
        foreach (var player in players)
        {
            if (player == null) continue;
            
            Vector3 playerPosition = player.transform.position;
            bool isInCircle = IsPlayerInCircle(playerPosition);
            
            if (isInCircle)
            {
                // 圈内：质量增加
                player.ModifyMass(massIncreasePerSecond * massDelta);
                
                if (debugMode && Time.frameCount % 60 == 0)
                {
                    Debug.Log($"[Arena] {player.name} is INSIDE circle, mass increasing");
                }
            }
            else
            {
                // 圈外：质量减少
                player.ModifyMass(-massDecreasePerSecond * massDelta);
                
                if (debugMode && Time.frameCount % 60 == 0)
                {
                    Debug.Log($"[Arena] {player.name} is OUTSIDE circle, mass decreasing");
                }
            }
        }
    }
    
    /// <summary>
    /// 检测玩家是否在圈内
    /// </summary>
    public bool IsPlayerInCircle(Vector3 playerPosition)
    {
        // 计算玩家到圈中心的距离（忽略Y轴）
        Vector3 centerXZ = new Vector3(arenaCenter.x, 0, arenaCenter.z);
        Vector3 playerXZ = new Vector3(playerPosition.x, 0, playerPosition.z);
        
        float distanceToCenter = Vector3.Distance(centerXZ, playerXZ);
        
        return distanceToCenter <= currentRadius;
    }
    
    /// <summary>
    /// 设置游戏状态
    /// </summary>
    public void SetGameState(GameState state)
    {
        currentGameState = state;
        
        if (debugMode)
        {
            Debug.Log($"[Arena] 游戏状态设置为: {state}");
        }
        
        // 根据状态更新内部状态
        if (state == GameState.Playing)
        {
            isPaused = false;
            isGameRunning = true;
        }
        else
        {
            isPaused = true;
        }
    }
    
    /// <summary>
    /// 重置圈到初始大小
    /// </summary>
    public void ResetCircle()
    {
        currentRadius = initialRadius;
        
        // 更新可视化
        if (visualizer != null)
        {
            visualizer.UpdateCircle(currentRadius);
        }
        
        if (debugMode)
        {
            Debug.Log($"[Arena] 圈已重置到初始大小: {currentRadius:F2}m");
        }
    }
    
    /// <summary>
    /// 暂停游戏（有玩家被击败时）
    /// </summary>
    public void PauseGame()
    {
        if (isPaused) return;
        
        isPaused = true;
        Debug.Log("[Arena] ⏸️ Game paused (player defeated)");
    }
    
    /// <summary>
    /// 恢复游戏（模型重新生成后，已废弃，改用SetGameState）
    /// </summary>
    public void ResumeGame()
    {
        if (!isPaused) return;
        
        isPaused = false;
        
        // 重置圈半径到初始值
        ResetCircle();
        
        Debug.Log("[Arena] ▶️ Game resumed (model regenerated), circle reset to initial radius");
    }
    
    /// <summary>
    /// 获取当前圈半径
    /// </summary>
    public float GetCurrentRadius()
    {
        return currentRadius;
    }
    
    /// <summary>
    /// 获取圈中心位置
    /// </summary>
    public Vector3 GetCircleCenter()
    {
        return arenaCenter;
    }
    
    /// <summary>
    /// 检查游戏是否运行中
    /// </summary>
    public bool IsRunning()
    {
        return isGameRunning && !isPaused;
    }
    
    // Gizmos绘制（用于场景视图调试）
    private void OnDrawGizmos()
    {
        // 绘制擂台边界
        Gizmos.color = Color.white;
        Vector3 size = new Vector3(arenaSize, 0.1f, arenaSize);
        Gizmos.DrawWireCube(arenaCenter, size);
        
        // 绘制当前圈
        if (Application.isPlaying)
        {
            Gizmos.color = Color.yellow;
            // 绘制圆形（使用多个线段近似）
            int segments = 32;
            float angleStep = 360f / segments;
            for (int i = 0; i < segments; i++)
            {
                float angle1 = i * angleStep * Mathf.Deg2Rad;
                float angle2 = (i + 1) * angleStep * Mathf.Deg2Rad;
                
                Vector3 point1 = arenaCenter + new Vector3(
                    Mathf.Cos(angle1) * currentRadius,
                    0.1f,
                    Mathf.Sin(angle1) * currentRadius
                );
                Vector3 point2 = arenaCenter + new Vector3(
                    Mathf.Cos(angle2) * currentRadius,
                    0.1f,
                    Mathf.Sin(angle2) * currentRadius
                );
                
                Gizmos.DrawLine(point1, point2);
            }
        }
    }
}

