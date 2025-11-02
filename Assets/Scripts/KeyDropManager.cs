using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 字母掉落管理器
/// 在游戏过程中，每隔固定时间在圈外随机位置掉落字母mesh
/// 在结算阶段销毁所有字母
/// </summary>
public class KeyDropManager : MonoBehaviour
{
    private static KeyDropManager instance;
    public static KeyDropManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<KeyDropManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("KeyDropManager");
                    instance = go.AddComponent<KeyDropManager>();
                }
            }
            return instance;
        }
    }
    
    [Header("Drop Settings")]
    [Tooltip("掉落间隔（秒）")]
    [SerializeField] private float dropInterval = 5f;
    
    [Tooltip("掉落高度")]
    [SerializeField] private float dropHeight = 5f;
    
    [Tooltip("掉落最大半径（从中心算起）")]
    [SerializeField] private float maxDropRadius = 5f;
    
    [Tooltip("距离圈的最小距离（已废弃，使用当前缩圈半径作为最小半径）")]
    [SerializeField] private float minDistanceFromCircle = 1f;
    
    [Header("References")]
    [Tooltip("keys层级的引用（如果为空则自动查找）")]
    [SerializeField] private Transform keysParent;
    
    [Header("Debug")]
    [SerializeField] private bool debugMode = true;
    
    private List<GameObject> activeKeyMeshes = new List<GameObject>(); // 当前活动的字母mesh
    private List<GameObject> keyPrefabs = new List<GameObject>(); // 字母预制体列表
    private float nextDropTime = 0f;
    private ArenaShrinkingCircle arena;
    
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        // 查找keys层级
        FindKeysParent();
        
        // 查找ArenaShrinkingCircle
        arena = FindObjectOfType<ArenaShrinkingCircle>();
        
        if (debugMode)
        {
            Debug.Log($"[KeyDropManager] 初始化完成，找到 {keyPrefabs.Count} 个字母预制体");
        }
    }
    
    private void Start()
    {
        // 重置掉落时间
        nextDropTime = Time.time + dropInterval;
    }
    
    private void Update()
    {
        GameStateManager gameState = GameStateManager.Instance;
        if (gameState == null || gameState.GetCurrentState() != GameState.Playing)
        {
            return;
        }
        
        // 检查是否该掉落字母
        if (Time.time >= nextDropTime)
        {
            SpawnRandomKey();
            nextDropTime = Time.time + dropInterval;
        }
    }
    
    /// <summary>
    /// 查找keys层级
    /// </summary>
    private void FindKeysParent()
    {
        if (keysParent != null) return;
        
        // 查找名为"keys"的GameObject
        GameObject keysObj = GameObject.Find("keys");
        if (keysObj != null)
        {
            keysParent = keysObj.transform;
            LoadKeyPrefabs();
        }
        else
        {
            if (debugMode)
            {
                Debug.LogWarning("[KeyDropManager] 未找到keys层级，请确保场景中有名为'keys'的GameObject");
            }
        }
    }
    
    /// <summary>
    /// 加载所有字母预制体
    /// </summary>
    private void LoadKeyPrefabs()
    {
        if (keysParent == null) return;
        
        keyPrefabs.Clear();
        
        // 遍历keys层级下的所有子对象
        for (int i = 0; i < keysParent.childCount; i++)
        {
            Transform child = keysParent.GetChild(i);
            string name = child.name.ToLower();
            
            // 检查名称是否是单个字母（a-z）
            if (name.Length == 1 && name[0] >= 'a' && name[0] <= 'z')
            {
                keyPrefabs.Add(child.gameObject);
            }
        }
        
        if (debugMode)
        {
            Debug.Log($"[KeyDropManager] 加载了 {keyPrefabs.Count} 个字母预制体: {string.Join(", ", keyPrefabs.Select(k => k.name))}");
        }
    }
    
    /// <summary>
    /// 在圈外随机位置生成字母
    /// </summary>
    private void SpawnRandomKey()
    {
        if (keyPrefabs.Count == 0)
        {
            // 如果预制体列表为空，尝试重新加载
            FindKeysParent();
            if (keyPrefabs.Count == 0)
            {
                if (debugMode)
                {
                    Debug.LogWarning("[KeyDropManager] 没有可用的字母预制体");
                }
                return;
            }
        }
        
        // 获取圈外随机位置
        Vector3 spawnPos = GetRandomSpawnPosition();
        if (spawnPos == Vector3.zero)
        {
            if (debugMode)
            {
                Debug.LogWarning("[KeyDropManager] 无法获取有效生成位置");
            }
            return;
        }
        
        spawnPos.y = dropHeight;
        
        // 随机选择一个字母
        GameObject keyPrefab = keyPrefabs[Random.Range(0, keyPrefabs.Count)];
        
        // 实例化字母
        GameObject keyInstance = Instantiate(keyPrefab, spawnPos, Quaternion.identity);
        
        // 确保有KeyMeshController组件
        KeyMeshController controller = keyInstance.GetComponent<KeyMeshController>();
        if (controller == null)
        {
            controller = keyInstance.AddComponent<KeyMeshController>();
        }
        
        // 设置字母（从名称提取）
        char letter = ExtractLetterFromName(keyInstance.name);
        controller.Initialize(letter);
        controller.SetKeyDropManager(this);
        
        // 添加到活动列表
        activeKeyMeshes.Add(keyInstance);
        
        if (debugMode)
        {
            Debug.Log($"[KeyDropManager] 生成了字母 {letter} 在位置 {spawnPos}");
        }
    }
    
    /// <summary>
    /// 获取圈外随机位置
    /// 简化逻辑：最小半径 = 当前缩圈半径，最大半径 = maxDropRadius参数
    /// </summary>
    private Vector3 GetRandomSpawnPosition()
    {
        if (arena == null)
        {
            arena = FindObjectOfType<ArenaShrinkingCircle>();
            if (arena == null)
            {
                if (debugMode)
                {
                    Debug.LogWarning("[KeyDropManager] 未找到ArenaShrinkingCircle");
                }
                return Vector3.zero;
            }
        }
        
        Vector3 center = arena.GetCircleCenter();
        float currentRadius = arena.GetCurrentRadius();
        
        // 简化逻辑：最小半径 = 当前缩圈半径，最大半径 = maxDropRadius
        float minRadius = currentRadius;
        float maxRadius = maxDropRadius;
        
        // 确保最小半径不超过最大半径
        if (minRadius >= maxRadius)
        {
            if (debugMode)
            {
                Debug.LogWarning($"[KeyDropManager] 当前缩圈半径({currentRadius:F2}) >= 最大掉落半径({maxDropRadius:F2})，无法生成字母");
            }
            return Vector3.zero;
        }
        
        // 随机角度和距离
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float distance = Random.Range(minRadius, maxRadius);
        
        Vector3 spawnPos = center + new Vector3(
            Mathf.Cos(angle) * distance,
            0f,
            Mathf.Sin(angle) * distance
        );
        
        if (debugMode)
        {
            Debug.Log($"[KeyDropManager] 生成位置: 中心={center}, 当前圈半径={currentRadius:F2}, 掉落半径范围=[{minRadius:F2}, {maxRadius:F2}], 最终距离={distance:F2}");
        }
        
        return spawnPos;
    }
    
    /// <summary>
    /// 从名称提取字母
    /// </summary>
    private char ExtractLetterFromName(string name)
    {
        string lowerName = name.ToLower();
        if (lowerName.Length >= 1 && lowerName[0] >= 'a' && lowerName[0] <= 'z')
        {
            return char.ToUpper(lowerName[0]);
        }
        
        return 'A'; // 默认返回A
    }
    
    /// <summary>
    /// 从活动列表中移除字母mesh
    /// </summary>
    public void RemoveKeyMesh(GameObject keyMesh)
    {
        if (activeKeyMeshes.Contains(keyMesh))
        {
            activeKeyMeshes.Remove(keyMesh);
        }
    }
    
    /// <summary>
    /// 清理所有字母（结算阶段调用）
    /// </summary>
    public void CleanupAllKeys()
    {
        if (debugMode)
        {
            Debug.Log($"[KeyDropManager] 清理所有字母，共 {activeKeyMeshes.Count} 个");
        }
        
        // 销毁所有活动的字母mesh
        foreach (GameObject keyMesh in activeKeyMeshes)
        {
            if (keyMesh != null)
            {
                Destroy(keyMesh);
            }
        }
        
        activeKeyMeshes.Clear();
    }
    
    /// <summary>
    /// 响应游戏状态变化
    /// </summary>
    public void OnGameStateChanged(GameState newState)
    {
        if (newState == GameState.Settlement)
        {
            // 进入结算状态时清理所有字母
            CleanupAllKeys();
        }
    }
    
    /// <summary>
    /// 获取当前活动的字母数量
    /// </summary>
    public int GetActiveKeyCount()
    {
        return activeKeyMeshes.Count;
    }
}

