using UnityEngine;

/// <summary>
/// 字母Mesh控制器
/// 管理字母的质量、物理属性，检测被攻击并降低质量
/// 当质量降至3以下时，给予最后一击的玩家获得该字母
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class KeyMeshController : MonoBehaviour
{
    [Header("Key Settings")]
    [SerializeField] private char letterKey = 'A'; // 对应的字母
    [SerializeField] private float initialMass = 3f; // 初始质量
    
    [Header("Debug")]
    [SerializeField] private bool debugMode = true;
    
    private float currentMass = 3f;
    private const float MIN_MASS = 1f; // 最小质量（低于此值被获得）
    
    private Rigidbody rb;
    private SphereCollider sphereCollider;
    private PlayerType lastAttacker = PlayerType.Player1; // 最后一个攻击者
    private bool isCollected = false; // 是否已被收集
    
    private KeyDropManager keyDropManager; // 引用KeyDropManager（用于从列表中移除）
    
    private void Awake()
    {
        // 获取或添加Rigidbody
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        
        // 设置Rigidbody属性
        rb.mass = initialMass;
        rb.useGravity = true;
        rb.drag = 0f;
        rb.angularDrag = 0f;
        
        // 获取或添加SphereCollider
        sphereCollider = GetComponent<SphereCollider>();
        if (sphereCollider == null)
        {
            sphereCollider = gameObject.AddComponent<SphereCollider>();
            
            // 尝试根据MeshRenderer自动计算半径
            MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                Bounds bounds = meshRenderer.bounds;
                float radius = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) * 0.5f;
                sphereCollider.radius = radius / transform.lossyScale.x; // 考虑缩放
            }
            else
            {
                sphereCollider.radius = 0.5f; // 默认半径
            }
        }
        
        sphereCollider.isTrigger = false;
        
        currentMass = initialMass;
    }
    
    private void Start()
    {
        // 查找KeyDropManager
        keyDropManager = FindObjectOfType<KeyDropManager>();
        
        // 如果letterKey未设置，尝试从名称提取
        if (letterKey == 'A' && gameObject.name.Length > 0)
        {
            string name = gameObject.name.ToLower();
            if (name.Length >= 1 && name[0] >= 'a' && name[0] <= 'z')
            {
                letterKey = char.ToUpper(name[0]);
            }
        }
        
        if (debugMode)
        {
            Debug.Log($"[KeyMesh] {gameObject.name} 初始化，字母: {letterKey}, 初始质量: {currentMass}");
        }
    }
    
    /// <summary>
    /// 初始化字母（用于动态创建时设置）
    /// </summary>
    public void Initialize(char letter)
    {
        letterKey = char.ToUpper(letter);
        
        if (debugMode)
        {
            Debug.Log($"[KeyMesh] {gameObject.name} 初始化字母: {letterKey}");
        }
    }
    
    /// <summary>
    /// 受到攻击
    /// </summary>
    /// <param name="damage">伤害值</param>
    /// <param name="attacker">攻击者</param>
    public void TakeDamage(float damage, PlayerType attacker)
    {
        if (isCollected) return;
        
        lastAttacker = attacker;
        currentMass -= damage;
        currentMass = Mathf.Max(currentMass, MIN_MASS);
        
        // 更新Rigidbody质量
        if (rb != null)
        {
            rb.mass = currentMass;
        }
        
        if (debugMode)
        {
            Debug.Log($"[KeyMesh] {gameObject.name} ({letterKey}) 受到攻击: {damage:F2}, 攻击者: {attacker}, 当前质量: {currentMass:F2}");
        }
        
        // 检查是否应该被收集
        if (currentMass <= MIN_MASS)
        {
            CheckCollection();
        }
    }
    
    /// <summary>
    /// 检查是否应该被收集
    /// </summary>
    private void CheckCollection()
    {
        if (isCollected) return;
        
        isCollected = true;
        
        if (debugMode)
        {
            Debug.Log($"[KeyMesh] {gameObject.name} ({letterKey}) 被收集，获得者: {lastAttacker}");
        }
        
        // 通知PlayerKeyManager添加字母
        PlayerKeyManager keyManager = PlayerKeyManager.Instance;
        if (keyManager != null)
        {
            keyManager.AddKeyDirectly(lastAttacker, letterKey);
        }
        
        // 通知GeneratorUI更新显示
        GeneratorUIControllerInstance_Legacy[] generators = FindObjectsOfType<GeneratorUIControllerInstance_Legacy>();
        foreach (var generator in generators)
        {
            if (generator != null && generator.PlayerTypeValue == lastAttacker)
            {
                generator.UpdateAvailableKeysDisplay();
            }
        }
        
        // 从KeyDropManager的活动列表中移除
        if (keyDropManager != null)
        {
            keyDropManager.RemoveKeyMesh(gameObject);
        }
        
        // 销毁字母mesh
        Destroy(gameObject);
    }
    
    /// <summary>
    /// 获取当前质量
    /// </summary>
    public float GetCurrentMass()
    {
        return currentMass;
    }
    
    /// <summary>
    /// 获取字母
    /// </summary>
    public char GetLetter()
    {
        return letterKey;
    }
    
    /// <summary>
    /// 设置KeyDropManager引用（用于从列表中移除）
    /// </summary>
    public void SetKeyDropManager(KeyDropManager manager)
    {
        keyDropManager = manager;
    }
}

