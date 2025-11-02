using UnityEngine;
using System.Collections.Generic;
using System.Linq;
#if UNITY_EDITOR
using UnityEditor.Animations;
#endif

/// <summary>
/// 玩家类型枚举
/// </summary>
public enum PlayerType
{
    Player1,
    Player2
}

/// <summary>
/// 一体化动物角色控制器 - 只需添加这一个组件就能完全控制动物角色
/// 包含移动、跳跃、动画、物理等所有功能，适用于任何动物模型
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(Animator))]
public class AllInOneAnimalController : MonoBehaviour
{
    [Header("物理设置")]
    [SerializeField] private float totalMass = 10f; // 角色总质量（用于骨骼系统）
    private float currentMass = 10f; // 当前质量（动态变化）
    private const float STANDARD_MASS = 10f; // 标准质量
    private const float MIN_MASS = 3f; // 最小质量（低于此值则失败）
    // private const float MAX_MASS = 30f; // 最大质量（已移除限制）
    private const float BASE_MASS_DAMAGE = 1.0f; // 基础质量伤害（标准质量时）
    private float massRatio = 1f; // 质量比例（用于调整速度和力量）
    private bool isDefeated = false; // 是否已被击败
    private MassDisplayUI massDisplayUI; // 质量显示UI引用
    
    [Header("移动设置")]
    [SerializeField] private float moveSpeed = 0.5f;
    [SerializeField] private float jumpForce = 20f;
    [SerializeField] private float rotationSpeed = 100f;

    [Header("战斗设置")]
    [SerializeField] private float attackRange = 0.8f;
    [SerializeField] private float attackAngle = 90f; // 攻击扇形角度
    [SerializeField] private float attackDamage = 10f;
    [SerializeField] private LayerMask attackTargets = -1;

    [Header("抓取设置")]
    [SerializeField] private float grabRange = 0.8f;
    [SerializeField] private float grabAngle = 90f; // 抓取扇形角度
    [SerializeField] private float throwForce = 10f;
    [SerializeField] private LayerMask grabbableObjects = -1;

    [Header("Ragdoll设置")]
    [Tooltip("受击多少次后进入晕眩状态")]
    [SerializeField] private int hitsToStun = 3;
    
    [Tooltip("晕眩持续时间（秒）")]
    [SerializeField] private float stunDuration = 2f;

    [Header("玩家设置")]
    [SerializeField] private PlayerType playerType = PlayerType.Player2; // 玩家类型（Player1或Player2）
    
    [Header("自动设置")]
    [SerializeField] private bool autoSetupOnStart = true;
    [SerializeField] private bool debugMode = true;

    [Header("等级系统")]
    [SerializeField] private int currentLevel = 1;
    private const float LEVEL_MULTIPLIER = 0.05f; // 每级提升5%

    // 基础值（保存原始值，用于等级和质量计算）
    private float baseMoveSpeed = 0.3f;
    private float baseRotationSpeed = 100f;
    private float baseAttackDamage = 10f;
    private float baseJumpForce = 20f;
    private float baseThrowForce = 10f;

    // 组件引用
    private Rigidbody rb; // Root骨骼的Rigidbody
    private Animator animator;
    private Transform rootBone; // DummyRoot骨骼
    private AudioSource audioSource; // 音频源组件
    
    // 音频剪辑（运行时自动查找）
    private AudioClip attackSound; // 攻击/抓取音效
    private AudioClip throwSound; // 投掷音效
    private AudioClip stunnedSound; // 被击晕音效

    // Ragdoll骨骼
    private Dictionary<Transform, Rigidbody> boneRigidbodies = new Dictionary<Transform, Rigidbody>();
    private Dictionary<Transform, ConfigurableJoint> boneJoints = new Dictionary<Transform, ConfigurableJoint>();
    private List<Transform> allBones = new List<Transform>();
    private float boneAverageMass = 1f; // 每个骨骼的平均质量
    
    // 晕眩系统
    private int hitCount = 0; // 当前受击计数
    private bool isStunned = false; // 是否处于晕眩状态
    private Dictionary<ConfigurableJoint, JointDrive> originalJointDrives = new Dictionary<ConfigurableJoint, JointDrive>(); // 保存原始joint设置
    private Dictionary<Rigidbody, float> originalRigidbodyDrags = new Dictionary<Rigidbody, float>(); // 保存原始rigidbody drag
    private Dictionary<Rigidbody, float> originalRigidbodyAngularDrags = new Dictionary<Rigidbody, float>(); // 保存原始rigidbody angular drag
    private Coroutine stunRecoveryCoroutine; // 晕眩恢复协程

    // 行走动画
    [Header("行走动画设置")]
    [SerializeField] private bool enableWalkAnimation = true;
    [SerializeField] private float legSwingAngle = 30f; // 腿部摆动角度
    [SerializeField] private float legSwingSpeed = 20f; // 腿部摆动速度
    [SerializeField] private Vector3 legSwingAxis = new Vector3(1, 0, 0);
    private List<Transform> legRootBones = new List<Transform>(); // 腿部根骨骼（index最大的）
    private Dictionary<Transform, Quaternion> legInitialRotations = new Dictionary<Transform, Quaternion>(); // 腿部初始旋转
    private float walkAnimationTime = 0f;

    // 移动状态
    private Vector2 inputVector;
    private bool isGrounded;
    private bool canJump = true;
    private float lastJumpTime;

    // 战斗状态
    private bool isAttacking;
    private float lastAttackTime;
    private float attackCooldown = 0.5f;
    
    // 攻击动画
    [Header("攻击动画设置")]
    [SerializeField] private float armPunchDistance = 0.3f; // 末端骨骼移动距离
    [SerializeField] private float armPunchDuration = 0.05f; // 攻击冲击持续时间
    [SerializeField] private float armReturnDuration = 0f; // 恢复时间（0表示依靠弹簧自动恢复）
    private bool isPlayingAttackAnimation = false;

    // 抓取状态
    private bool isGrabbing;
    private GameObject grabbedObject;
    private Joint grabbedJoint;
    private Transform grabbingBone; // 执行抓取的骨骼（arm末端或rootBone）
    
    // 抓取视觉反馈
    [Header("抓取视觉反馈")]
    [SerializeField] private bool showGrabConnection = true; // 是否显示抓取连接线
    [SerializeField] private Color grabLineColor = new Color(1f, 0.5f, 0f, 0.8f); // 抓取线颜色（橙色）
    [SerializeField] private float grabLineWidth = 0.05f; // 抓取线宽度
    [SerializeField] private Material grabLineMaterial = null; // 抓取线材质（可选）
    private LineRenderer grabLineRenderer;

    // 动画参数哈希
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int JumpTriggerHash = Animator.StringToHash("Jump");
    private static readonly int AttackTriggerHash = Animator.StringToHash("Attack");
    private static readonly int IsAttackingHash = Animator.StringToHash("IsAttacking");
    private static readonly int GrabTriggerHash = Animator.StringToHash("Grab");
    private static readonly int IsGrabbingHash = Animator.StringToHash("IsGrabbing");

    // 地面检测
    [Header("地面检测")]
    [SerializeField] private LayerMask groundLayer = -1; // Everything - 检测所有Layer
    [SerializeField] private float groundCheckDistance = 0.15f; // 从模型最低点向下的检测距离

    private void Awake()
    {
        animator = GetComponent<Animator>();
        
        // 查找Root骨骼（DummyRoot）
        FindRootBone();
    }

    private void Start()
    {
        if (autoSetupOnStart)
        {
            SetupAnimal();
            
            // Initialize current mass (应用等级倍率)
            currentMass = GetStandardMass();
            
            // 保存基础值（在应用任何效果之前）
            SaveBaseValues();
            
            // 应用等级和质量效果
            ApplyMassRatioEffects();
        }
    }
    
    /// <summary>
    /// 保存基础值（在Start时调用，保存序列化字段的初始值）
    /// </summary>
    private void SaveBaseValues()
    {
        baseMoveSpeed = 4f;
        baseRotationSpeed = 750f;
        baseAttackDamage = 10f;
        baseJumpForce = 20f;
        baseThrowForce = 10f;
        
        if (debugMode)
        {
            Debug.Log($"[LevelSystem] {gameObject.name} 基础值已保存 - 等级: {currentLevel}");
        }
    }
    
    /// <summary>
    /// 应用等级加成
    /// </summary>
    private float ApplyLevelBonus()
    {
        float levelMultiplier = 1f + (currentLevel - 1) * LEVEL_MULTIPLIER; // 1级=1.0, 2级=1.1, 3级=1.2...
        
        if (debugMode && currentLevel > 1)
        {
            Debug.Log($"[LevelSystem] {gameObject.name} 等级 {currentLevel} 加成: {levelMultiplier:F2}x");
        }
        
        return levelMultiplier;
    }
    
    /// <summary>
    /// 设置等级
    /// </summary>
    public void SetLevel(int level)
    {
        if (level < 1) level = 1;
        
        currentLevel = level;
        
        // 更新初始质量（应用等级倍率）
        if (currentMass == STANDARD_MASS || currentMass == GetStandardMass())
        {
            // 如果质量是标准值，更新为应用等级倍率后的值
            currentMass = GetStandardMass();
        }
        
        if (debugMode)
        {
            Debug.Log($"[LevelSystem] {gameObject.name} 等级设置为: {currentLevel}, 初始质量更新为: {GetStandardMass():F2}");
        }
        
        // 重新应用效果
        ApplyMassRatioEffects();
    }
    
    /// <summary>
    /// 获取当前等级
    /// </summary>
    public int GetCurrentLevel()
    {
        return currentLevel;
    }
    
    /// <summary>
    /// 根据质量比例调整移动和攻击参数（同时应用等级加成）
    /// </summary>
    private void ApplyMassRatioEffects()
    {
        massRatio = currentMass / STANDARD_MASS;
        
        // 应用等级加成
        float levelMultiplier = ApplyLevelBonus();
        
        // 质量越大，移动速度和旋转速度越慢
        // 但攻击力、投掷力和跳跃力越强
        float speedMultiplier = 1f / Mathf.Sqrt(massRatio); // 平方根衰减
        float forceMultiplier = massRatio; // 线性增长
        
        // 先应用等级加成到基础值，再应用质量效果
        moveSpeed = baseMoveSpeed * levelMultiplier * speedMultiplier;
        rotationSpeed = baseRotationSpeed * levelMultiplier * speedMultiplier;
        attackDamage = baseAttackDamage * levelMultiplier * forceMultiplier;
        jumpForce = baseJumpForce * levelMultiplier * forceMultiplier;
        throwForce = baseThrowForce * levelMultiplier * forceMultiplier;
        
        // Update all bone rigidbody masses
        UpdateBoneRigidbodyMasses();
        
        if (debugMode)
        {
            Debug.Log($"📊 效果应用：等级={currentLevel} ({levelMultiplier:F2}x), 质量={currentMass:F1} ({massRatio:F2}x)");
            Debug.Log($"   速度倍率={speedMultiplier:F2}, 力量倍率={forceMultiplier:F2}");
            Debug.Log($"   最终速度={moveSpeed:F2}, 旋转={rotationSpeed:F1}");
            Debug.Log($"   跳跃={jumpForce:F1}, 攻击={attackDamage:F1}, 投掷={throwForce:F1}");
        }
    }
    
    /// <summary>
    /// 更新所有骨骼的Rigidbody质量
    /// </summary>
    private void UpdateBoneRigidbodyMasses()
    {
        if (allBones.Count == 0) return;
        
        // 重新计算每个骨骼的平均质量
        float newBoneAverageMass = currentMass / allBones.Count;
        
        // 更新所有骨骼的Rigidbody质量
        foreach (Transform bone in allBones)
        {
            if (boneRigidbodies.ContainsKey(bone))
            {
                Rigidbody boneRb = boneRigidbodies[bone];
                if (boneRb != null)
                {
                    boneRb.mass = newBoneAverageMass;
                }
            }
        }
        
        if (debugMode)
        {
            Debug.Log($"   🦴 更新了 {allBones.Count} 个骨骼的质量，每个={newBoneAverageMass:F3}");
        }
    }

    private void Update()
    {
        HandleInput();
        CheckGround();
        UpdateAnimations();
        UpdateWalkAnimation();
        UpdateGrabVisuals();
    }

    private void FixedUpdate()
    {
        HandleMovement();
    }


    private void HandleInput()
    {
        // Disable all input if defeated or stunned
        if (isDefeated || isStunned)
        {
            inputVector = Vector2.zero;
            return;
        }
        
        if (playerType == PlayerType.Player1)
        {
            // Player1 控制: WASD移动, F攻击, G跳跃, H抓取
            inputVector.x = 0f;
            inputVector.y = 0f;
            
            if (Input.GetKey(KeyCode.W)) inputVector.y += 1f;
            if (Input.GetKey(KeyCode.S)) inputVector.y -= 1f;
            if (Input.GetKey(KeyCode.A)) inputVector.x -= 1f;
            if (Input.GetKey(KeyCode.D)) inputVector.x += 1f;
            
            // 跳跃 - G键
            if (Input.GetKeyDown(KeyCode.G) && canJump && isGrounded)
            {
                Jump();
            }
            
            // 攻击 - F键
            if (Input.GetKeyDown(KeyCode.F) && CanAttack())
            {
                Attack();
            }
            
            // 抓取/投掷 - H键
            if (Input.GetKeyDown(KeyCode.H))
            {
                if (!isGrabbing)
                {
                    TryGrab();
                }
                else
                {
                    ReleaseGrab();
                }
            }
        }
        else if (playerType == PlayerType.Player2)
        {
            // Player2 控制: 方向键移动, J攻击, L抓取, K跳跃
            inputVector.x = 0f;
            inputVector.y = 0f;
            
            if (Input.GetKey(KeyCode.UpArrow)) inputVector.y += 1f;
            if (Input.GetKey(KeyCode.DownArrow)) inputVector.y -= 1f;
            if (Input.GetKey(KeyCode.LeftArrow)) inputVector.x -= 1f;
            if (Input.GetKey(KeyCode.RightArrow)) inputVector.x += 1f;
            
            // 跳跃 - K键
            if (Input.GetKeyDown(KeyCode.K) && canJump && isGrounded)
            {
                Jump();
            }
            
            // 攻击 - J键
            if (Input.GetKeyDown(KeyCode.J) && CanAttack())
            {
                Attack();
            }
            
            // 抓取/投掷 - L键
            if (Input.GetKeyDown(KeyCode.L))
            {
                if (!isGrabbing)
                {
                    TryGrab();
                }
                else
                {
                    ReleaseGrab();
                }
            }
        }
        else
        {
            inputVector = Vector2.zero;
        }
    }

    private void Jump()
    {
        if (rb != null)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            animator.SetTrigger(JumpTriggerHash);
            
            canJump = false;
            lastJumpTime = Time.time;
            
            if (debugMode)
                Debug.Log("🦘 跳跃！");

            // 0.5秒后允许再次跳跃
            StartCoroutine(ResetJump());
        }
        else
        {
            Debug.LogWarning("⚠️ Root骨骼的Rigidbody不存在，无法跳跃");
        }
    }

    private System.Collections.IEnumerator ResetJump()
    {
        yield return new WaitForSeconds(0.5f);
        canJump = true;
    }

    private void UpdateAnimations()
    {
        if (animator == null) return;

        // 设置移动速度
        float speed = inputVector.magnitude;
        animator.SetFloat(SpeedHash, speed);

        // 设置地面状态
        animator.SetBool(IsGroundedHash, isGrounded);
    }

    /// <summary>
    /// 一键设置动物角色
    /// </summary>
    [ContextMenu("Setup Animal")]
    public void SetupAnimal()
    {
        if (debugMode)
            Debug.Log("🦁 开始设置动物角色...");

        // 1. 查找Root骨骼
        if (rootBone == null)
        {
            FindRootBone();
        }

        // 2. 设置动画控制器
        SetupAnimator();

        // 3. 设置音效组件
        SetupAudio();

        // 4. 设置骨骼Ragdoll系统
        SetupBoneRagdoll();

        // Camera follow logic should be implemented separately

        if (debugMode)
            Debug.Log("✅ 动物角色设置完成！");
    }

    private void SetupAnimator()
    {
        if (animator.runtimeAnimatorController == null)
        {
            CreateSimpleAnimatorController();
        }
        else
        {
            // 检查现有控制器是否完整
            if (!IsControllerComplete())
            {
                if (debugMode)
                    Debug.Log("⚠️ 现有Animator Controller不完整，重新创建");
                CreateSimpleAnimatorController();
            }
        }

        if (debugMode)
            Debug.Log("✓ 动画控制器设置完成");
    }

    /// <summary>
    /// 检查Animator Controller是否包含所有必需的参数
    /// </summary>
    private bool IsControllerComplete()
    {
        if (animator.runtimeAnimatorController == null) return false;

        // 检查必需的参数
        string[] requiredParams = { "Speed", "IsGrounded", "Jump", "Attack", "IsAttacking", "Grab", "IsGrabbing" };

        foreach (string paramName in requiredParams)
        {
            bool found = false;
            foreach (var param in animator.parameters)
            {
                if (param.name == paramName)
                {
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                if (debugMode)
                    Debug.Log($"⚠️ 缺少参数: {paramName}");
                return false;
            }
        }

        return true;
    }

    #if UNITY_EDITOR
    private void CreateSimpleAnimatorController()
    {
        // 创建动画控制器的路径
        string animationPath = "Assets/Animations";
        if (!System.IO.Directory.Exists(animationPath))
        {
            System.IO.Directory.CreateDirectory(animationPath);
        }

        string controllerPath = $"{animationPath}/AnimalController.controller";

        // 删除旧的控制器文件（如果存在）
        if (System.IO.File.Exists(controllerPath))
        {
            UnityEditor.AssetDatabase.DeleteAsset(controllerPath);
        }

        // 创建新的动画控制器
        var controller = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        // 添加参数
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("IsAttacking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Grab", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("IsGrabbing", AnimatorControllerParameterType.Bool);

        // 创建基本状态
        var rootStateMachine = controller.layers[0].stateMachine;

        // Idle状态
        var idleState = rootStateMachine.AddState("Idle");
        rootStateMachine.defaultState = idleState;

        // Move状态
        var moveState = rootStateMachine.AddState("Move");

        // Jump状态
        var jumpState = rootStateMachine.AddState("Jump");

        // Attack状态
        var attackState = rootStateMachine.AddState("Attack");

        // Grab状态
        var grabState = rootStateMachine.AddState("Grab");

        // 创建状态转换
        // Idle <-> Move
        var idleToMove = idleState.AddTransition(moveState);
        idleToMove.AddCondition(UnityEditor.Animations.AnimatorConditionMode.Greater, 0.1f, "Speed");

        var moveToIdle = moveState.AddTransition(idleState);
        moveToIdle.AddCondition(UnityEditor.Animations.AnimatorConditionMode.Less, 0.1f, "Speed");

        // Any -> Jump
        var anyToJump = rootStateMachine.AddAnyStateTransition(jumpState);
        anyToJump.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Jump");

        // Jump -> Idle
        var jumpToIdle = jumpState.AddTransition(idleState);
        jumpToIdle.hasExitTime = true;
        jumpToIdle.exitTime = 0.9f;

        // Any -> Attack
        var anyToAttack = rootStateMachine.AddAnyStateTransition(attackState);
        anyToAttack.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Attack");

        // Attack -> Idle
        var attackToIdle = attackState.AddTransition(idleState);
        attackToIdle.hasExitTime = true;
        attackToIdle.exitTime = 0.9f;

        // Any -> Grab
        var anyToGrab = rootStateMachine.AddAnyStateTransition(grabState);
        anyToGrab.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Grab");

        // Grab -> Idle
        var grabToIdle = grabState.AddTransition(idleState);
        grabToIdle.hasExitTime = true;
        grabToIdle.exitTime = 0.9f;

        // 保存资源
        UnityEditor.AssetDatabase.SaveAssets();

        // 分配给Animator
        animator.runtimeAnimatorController = controller;

        if (debugMode)
            Debug.Log($"✓ 创建了基础动画控制器: {controllerPath}");
    }
    #else
    private void CreateSimpleAnimatorController()
    {
        Debug.LogWarning("无法在运行时创建Animator Controller，请在Editor中设置");
    }
    #endif

    private void SetupAudio()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f; // 3D音效

        // 自动查找场景中的音效文件
        LoadAudioClipsFromScene();

        if (debugMode)
        {
            Debug.Log("✓ 音效组件设置完成");
            if (attackSound != null) Debug.Log($"   ✓ 找到攻击音效: attack");
            if (throwSound != null) Debug.Log($"   ✓ 找到投掷音效: throw");
            if (stunnedSound != null) Debug.Log($"   ✓ 找到击晕音效: stunned");
        }
    }
    
    /// <summary>
    /// 从场景中查找并加载音频剪辑
    /// </summary>
    private void LoadAudioClipsFromScene()
    {
        // 查找场景中名为"attack", "throw", "stunned"的GameObject
        GameObject attackObj = GameObject.Find("attack");
        GameObject throwObj = GameObject.Find("throw");
        GameObject stunnedObj = GameObject.Find("stunned");

        // 从GameObject上获取AudioSource组件，提取AudioClip
        if (attackObj != null)
        {
            AudioSource attackAudioSource = attackObj.GetComponent<AudioSource>();
            if (attackAudioSource != null && attackAudioSource.clip != null)
            {
                attackSound = attackAudioSource.clip;
            }
            else if (debugMode)
            {
                Debug.LogWarning("⚠️ 找到'attack'对象，但未找到AudioSource或AudioClip");
            }
        }
        else if (debugMode)
        {
            Debug.LogWarning("⚠️ 未找到场景中的'attack'对象");
        }

        if (throwObj != null)
        {
            AudioSource throwAudioSource = throwObj.GetComponent<AudioSource>();
            if (throwAudioSource != null && throwAudioSource.clip != null)
            {
                throwSound = throwAudioSource.clip;
            }
            else if (debugMode)
            {
                Debug.LogWarning("⚠️ 找到'throw'对象，但未找到AudioSource或AudioClip");
            }
        }
        else if (debugMode)
        {
            Debug.LogWarning("⚠️ 未找到场景中的'throw'对象");
        }

        if (stunnedObj != null)
        {
            AudioSource stunnedAudioSource = stunnedObj.GetComponent<AudioSource>();
            if (stunnedAudioSource != null && stunnedAudioSource.clip != null)
            {
                stunnedSound = stunnedAudioSource.clip;
            }
            else if (debugMode)
            {
                Debug.LogWarning("⚠️ 找到'stunned'对象，但未找到AudioSource或AudioClip");
            }
        }
        else if (debugMode)
        {
            Debug.LogWarning("⚠️ 未找到场景中的'stunned'对象");
        }
    }
    
    /// <summary>
    /// 播放音效
    /// </summary>
    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    /// <summary>
    /// 处理移动
    /// </summary>
    private void HandleMovement()
    {
        if (rb == null || rootBone == null) return;

        if (inputVector.magnitude > 0.1f)
        {
            // 计算移动方向（相对于世界坐标）
            Vector3 moveDirection;
            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                Vector3 forward = mainCamera.transform.forward;
                Vector3 right = mainCamera.transform.right;
                forward.y = 0;
                right.y = 0;
                forward.Normalize();
                right.Normalize();

                moveDirection = forward  * inputVector.y + right  * inputVector.x;
            }
            else
            {
                moveDirection = new Vector3(inputVector.x, 0, inputVector.y);
            }
            
            // 应用移动到root骨骼
            rootBone.position += moveDirection * moveSpeed * Time.fixedDeltaTime;

            // 旋转朝向移动方向（旋转root骨骼）
            if (moveDirection != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
                rootBone.rotation = Quaternion.RotateTowards(rootBone.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime);
            }
        }
    }

    private void CheckGround()
    {
        if (allBones.Count == 0) return;

        // 找到所有骨骼Collider的最低点
        Vector3 rayOrigin = Vector3.zero;
        float lowestY = float.MaxValue;
        bool foundCollider = false;

        foreach (Transform bone in allBones)
        {
            Collider col = bone.GetComponent<Collider>();
            if (col != null)
            {
                Vector3 colliderMin = col.bounds.min;
                if (colliderMin.y < lowestY)
                {
                    lowestY = colliderMin.y;
                    rayOrigin = colliderMin;
                    foundCollider = true;
                }
            }
        }

        // 如果没有找到任何Collider，使用rootBone位置
        if (!foundCollider && rootBone != null)
        {
            rayOrigin = rootBone.position;
        }
        else if (!foundCollider)
        {
            return; // 没有任何可用的参考点
        }
        
        RaycastHit hit;
        rayOrigin += Vector3.up * 0.1f;
        isGrounded = Physics.Raycast(rayOrigin, Vector3.down, out hit, groundCheckDistance, groundLayer);
    }

    #region 战斗系统

    private bool CanAttack()
    {
        return Time.time - lastAttackTime >= attackCooldown && !isAttacking;
    }

    private void Attack()
    {
        isAttacking = true;
        lastAttackTime = Time.time;

        // 触发攻击动画
        animator.SetTrigger(AttackTriggerHash);
        animator.SetBool(IsAttackingHash, true);

        // 使用扇形检测攻击范围内的目标
        Vector3 attackOrigin = rootBone != null ? rootBone.position : transform.position;
        Vector3 attackForward = rootBone != null ? rootBone.forward : transform.forward;
        
        // 先用球形检测获取所有可能的目标
        Collider[] potentialTargets = Physics.OverlapSphere(attackOrigin, attackRange, attackTargets);

        // 找到距离最近的符合条件的目标
        Collider closestTarget = null;
        float closestDistance = float.MaxValue;

        foreach (Collider target in potentialTargets)
        {
            // 排除 MeshCollider（通常是地面、墙壁等静态物体）
            if (target is MeshCollider)
            {
                continue;
            }
            
            // 检查是否是自己的骨骼
            if (IsSelfBone(target.transform))
            {
                continue; // 跳过自己的骨骼
            }
            
            if (target.gameObject != gameObject) // 不攻击自己
            {
                // 计算到碰撞体表面的最近点和距离
                Vector3 closestPoint = target.ClosestPoint(attackOrigin);
                float distanceToTarget = Vector3.Distance(attackOrigin, closestPoint);
                
                // 扇形检测：检查目标是否在前方扇形区域内
                Vector3 directionToTarget = (closestPoint - attackOrigin).normalized;
                float angleToTarget = Vector3.Angle(attackForward, directionToTarget);
                
                // 只有在扇形角度内且距离范围内的目标才会被考虑
                if (angleToTarget <= attackAngle / 2f && distanceToTarget <= attackRange)
                {
                    // 找到最近的目标
                    if (distanceToTarget < closestDistance)
                    {
                        closestDistance = distanceToTarget;
                        closestTarget = target;
                    }
                }
            }
        }

        // 确定攻击目标位置
        Vector3 attackTargetPos = closestTarget != null ? closestTarget.transform.position : attackOrigin + attackForward * attackRange;
        
        // 只攻击最近的一个目标
        if (closestTarget != null)
        {
            // 检查是否是字母mesh
            KeyMeshController keyMesh = closestTarget.GetComponent<KeyMeshController>();
            if (keyMesh != null)
            {
                // 攻击字母mesh
                GameStateManager gameStateManager = GameStateManager.Instance;
                if (gameStateManager != null && gameStateManager.GetCurrentState() == GameState.Playing)
                {
                    float massDamage = CalculateMassDamage();
                    keyMesh.TakeDamage(massDamage, playerType);
                    
                    if (debugMode)
                        Debug.Log($"   ⚔️ 攻击字母mesh {keyMesh.GetLetter()}, 造成质量伤害: {massDamage:F2}");
                }
                
                // 施加击退效果（类似角色攻击）
                Rigidbody targetRb = closestTarget.GetComponent<Rigidbody>();
                if (targetRb != null)
                {
                    Vector3 knockbackDirection = (closestTarget.transform.position - attackOrigin).normalized;
                    // 使用与攻击角色相同的攻击力
                    targetRb.AddForce(knockbackDirection * attackDamage, ForceMode.Impulse);
                    
                    if (debugMode)
                        Debug.Log($"   ⚔️ 对字母mesh施加击退力: {attackDamage}");
                }
                
                if (debugMode)
                    Debug.Log($"⚔️ 攻击了字母mesh {closestTarget.name}");
            }
            else
            {
                // 攻击普通目标（玩家）
                Rigidbody targetRb = closestTarget.GetComponent<Rigidbody>();
                if (targetRb != null)
                {
                    // 击退效果
                    Vector3 knockbackDirection = (closestTarget.transform.position - attackOrigin).normalized;
                    
                    // 对骨骼rigidbody施加的力为对DummyRoot施加的力的1/10，以保证角色不被拉扯
                    float boneForce = attackDamage / 10f;
                    targetRb.AddForce(knockbackDirection * boneForce, ForceMode.Impulse);
                    
                    // 同时对目标的DummyRoot施加完整力
                    Transform targetDummyRoot = FindDummyRootOfTransform(closestTarget.transform);
                    if (targetDummyRoot != null && targetDummyRoot != closestTarget.transform)
                    {
                        Rigidbody rootRb = targetDummyRoot.GetComponent<Rigidbody>();
                        if (rootRb != null)
                        {
                            rootRb.AddForce(knockbackDirection * attackDamage, ForceMode.Impulse);
                            if (debugMode)
                                Debug.Log($"   🎯 对骨骼施加力: {boneForce:F2}, 对DummyRoot施加力: {attackDamage:F2}");
                        }
                    }
                }
                
                // NEW: Apply mass damage to target (scales with attacker's mass)
                // 只有在游戏处于Playing状态时才能造成伤害
                GameStateManager gameStateManager = GameStateManager.Instance;
                if (gameStateManager != null && gameStateManager.GetCurrentState() == GameState.Playing)
                {
                    AllInOneAnimalController targetController = closestTarget.GetComponentInParent<AllInOneAnimalController>();
                    if (targetController == null)
                        targetController = closestTarget.GetComponent<AllInOneAnimalController>();
                    
                    if (targetController != null && targetController != this)
                    {
                        float massDamage = CalculateMassDamage();
                        targetController.TakeDamage(massDamage);
                        
                        if (debugMode)
                            Debug.Log($"   ⚔️ 造成质量伤害: {massDamage:F2} (攻击者质量={currentMass:F1}, 比例={massRatio:F2})");
                    }
                }
                else if (debugMode)
                {
                    Debug.Log($"   ⚔️ 攻击命中，但游戏未处于Playing状态，不造成伤害");
                }
            }

            if (debugMode)
                Debug.Log($"⚔️ 攻击了 {closestTarget.name} (到碰撞体距离: {closestDistance:F2}m)");
        }

        // 播放攻击音效
        PlaySound(attackSound);

        // 播放攻击动画
        if (!isPlayingAttackAnimation)
        {
            StartCoroutine(PlayAttackAnimation(attackTargetPos));
        }

        // 延迟结束攻击状态
        StartCoroutine(EndAttack());
    }

    private System.Collections.IEnumerator EndAttack()
    {
        yield return new WaitForSeconds(0.5f);
        isAttacking = false;
        if (animator != null)
        {
            animator.SetBool(IsAttackingHash, false);
        }
    }

    /// <summary>
    /// 播放攻击动画
    /// </summary>
    private System.Collections.IEnumerator PlayAttackAnimation(Vector3 targetPosition)
    {
        isPlayingAttackAnimation = true;
        
        // 查找可用于攻击的末端骨骼（按优先级：arm -> Leg -> tail -> ear）
        Transform attackEndBone = FindAttackEndBone();
        
        if (attackEndBone != null)
        {
            // 找到了可用的末端骨骼：直接移动末端位置实现攻击
            Vector3 initialPosition = attackEndBone.position;
            Vector3 attackDirection = (targetPosition - attackEndBone.position).normalized;
            Vector3 punchTargetPosition = initialPosition + attackDirection * armPunchDistance;
            
            if (debugMode)
                Debug.Log($"👊 使用 {attackEndBone.name} 攻击，从 {initialPosition} 到 {punchTargetPosition}");
            
            // 前进阶段：逐帧移动末端到目标位置
            float elapsedTime = 0f;
            while (elapsedTime < armPunchDuration)
            {
                elapsedTime += Time.deltaTime;
                float t = Mathf.Clamp01(elapsedTime / armPunchDuration);
                
                // 使用ease-out曲线让冲击更有力
                float smoothT = 1f - Mathf.Pow(1f - t, 2f);
                attackEndBone.position = Vector3.Lerp(initialPosition, punchTargetPosition, smoothT);
                
                yield return null;
            }
            
            // 恢复阶段
            if (armReturnDuration > 0.001f)
            {
                // 手动恢复到初始位置
                Vector3 extendedPosition = attackEndBone.position;
                elapsedTime = 0f;
                
                while (elapsedTime < armReturnDuration)
                {
                    elapsedTime += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsedTime / armReturnDuration);
                    
                    // 使用ease-in曲线让恢复更平滑
                    float smoothT = Mathf.Pow(t, 2f);
                    attackEndBone.position = Vector3.Lerp(extendedPosition, initialPosition, smoothT);
                    
                    yield return null;
                }
                
                // 确保完全恢复
                attackEndBone.position = initialPosition;
                
                if (debugMode)
                    Debug.Log($"✅ {attackEndBone.name} 攻击完成并手动恢复");
            }
            else
            {
                // 依靠Joint弹簧自动恢复
                if (debugMode)
                    Debug.Log($"✅ {attackEndBone.name} 攻击完成，等待弹簧自动恢复");
            }
        }
        else
        {
            // 没有找到任何可用的末端骨骼，不播放攻击动画
            if (debugMode)
                Debug.LogWarning("⚠️ 角色没有可用的攻击肢体（arm/Leg/tail/ear），跳过攻击动画");
        }
        
        isPlayingAttackAnimation = false;
    }

    /// <summary>
    /// 找到可用于攻击的末端骨骼（按优先级：arm -> Leg -> tail -> ear）
    /// 如果有arm，在所有arm末端中随机选择一个
    /// 如果没有arm，在所有leg末端中随机选择一个
    /// </summary>
    private Transform FindAttackEndBone()
    {
        // 优先级1: arm末端 - 查找所有arm末端，随机选择一个
        List<Transform> armEnds = FindAllEndBonesByPrefix("arm");
        if (armEnds != null && armEnds.Count > 0)
        {
            Transform selectedArm = armEnds[Random.Range(0, armEnds.Count)];
            if (debugMode)
                Debug.Log($"💪 找到 {armEnds.Count} 个arm末端，随机选择: {selectedArm.name}");
            return selectedArm;
        }
        
        // 优先级2: Leg末端 - 查找所有leg末端，随机选择一个
        List<Transform> legEnds = FindAllEndBonesByPrefix("Leg");
        if (legEnds != null && legEnds.Count > 0)
        {
            Transform selectedLeg = legEnds[Random.Range(0, legEnds.Count)];
            if (debugMode)
                Debug.Log($"🦵 找到 {legEnds.Count} 个Leg末端，随机选择: {selectedLeg.name}");
            return selectedLeg;
        }
        
        // 优先级3: tail末端
        Transform tailEnd = FindEndBoneByPrefix("tail");
        if (tailEnd != null)
        {
            if (debugMode)
                Debug.Log($"🐾 找到tail末端用于攻击: {tailEnd.name}");
            return tailEnd;
        }
        
        // 优先级4: ear末端
        Transform earEnd = FindEndBoneByPrefix("ear");
        if (earEnd != null)
        {
            if (debugMode)
                Debug.Log($"👂 找到ear末端用于攻击: {earEnd.name}");
            return earEnd;
        }
        
        if (debugMode)
            Debug.LogWarning("⚠️ 未找到任何可用于攻击的末端骨骼（arm/Leg/tail/ear）");
        
        return null;
    }
    
    /// <summary>
    /// 查找所有匹配指定前缀的末端骨骼（index最小的骨骼）
    /// 返回所有左右两侧的末端骨骼列表
    /// </summary>
    private List<Transform> FindAllEndBonesByPrefix(string prefix)
    {
        List<Transform> endBones = new List<Transform>();
        Dictionary<string, Transform> rightEndMap = new Dictionary<string, Transform>();
        Dictionary<string, Transform> leftEndMap = new Dictionary<string, Transform>();
        Dictionary<string, int> rightMinIndexMap = new Dictionary<string, int>();
        Dictionary<string, int> leftMinIndexMap = new Dictionary<string, int>();
        
        foreach (Transform bone in allBones)
        {
            string boneName = bone.name;
            
            // 检查是否以指定前缀开头
            if (boneName.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
            {
                string[] parts = boneName.Split('_');
                
                if (parts.Length >= 3)
                {
                    // 提取index（最后一个数字）
                    if (int.TryParse(parts[parts.Length - 1], out int index))
                    {
                        // 判断左右（第二部分）
                        bool isLeft = false;
                        if (parts.Length >= 2)
                        {
                            string side = parts[1].ToUpper();
                            isLeft = side.StartsWith("L");
                        }
                        
                        // 构建标识符（例如：arm_R0, arm_L1）
                        string identifier = parts[0] + "_" + parts[1];
                        
                        if (isLeft)
                        {
                            // 左侧，找最小index
                            if (!leftMinIndexMap.ContainsKey(identifier) || index < leftMinIndexMap[identifier])
                            {
                                leftMinIndexMap[identifier] = index;
                                leftEndMap[identifier] = bone;
                            }
                        }
                        else
                        {
                            // 右侧，找最小index
                            if (!rightMinIndexMap.ContainsKey(identifier) || index < rightMinIndexMap[identifier])
                            {
                                rightMinIndexMap[identifier] = index;
                                rightEndMap[identifier] = bone;
                            }
                        }
                    }
                }
            }
        }
        
        // 添加所有找到的末端骨骼到列表
        foreach (var kvp in rightEndMap)
        {
            endBones.Add(kvp.Value);
        }
        foreach (var kvp in leftEndMap)
        {
            endBones.Add(kvp.Value);
        }
        
        return endBones;
    }
    
    /// <summary>
    /// 根据前缀查找末端骨骼（index最小的骨骼）
    /// </summary>
    private Transform FindEndBoneByPrefix(string prefix)
    {
        Transform rightEnd = null;
        Transform leftEnd = null;
        int rightMinIndex = int.MaxValue;
        int leftMinIndex = int.MaxValue;
        
        foreach (Transform bone in allBones)
        {
            string boneName = bone.name;
            
            // 检查是否以指定前缀开头
            if (boneName.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
            {
                string[] parts = boneName.Split('_');
                
                if (parts.Length >= 3)
                {
                    // 提取index（最后一个数字）
                    if (int.TryParse(parts[parts.Length - 1], out int index))
                    {
                        // 判断左右（第二部分）
                        bool isLeft = false;
                        if (parts.Length >= 2)
                        {
                            string side = parts[1].ToUpper();
                            isLeft = side.StartsWith("L");
                        }
                        
                        if (isLeft)
                        {
                            // 左侧，找最小index
                            if (index < leftMinIndex)
                            {
                                leftMinIndex = index;
                                leftEnd = bone;
                            }
                        }
                        else
                        {
                            // 右侧，找最小index
                            if (index < rightMinIndex)
                            {
                                rightMinIndex = index;
                                rightEnd = bone;
                            }
                        }
                    }
                }
            }
        }
        
        // 优先返回右侧末端，如果没有则返回左侧末端
        return rightEnd != null ? rightEnd : leftEnd;
    }
    
    /// <summary>
    /// 找到arm末端骨骼（用于抓取，保持兼容性）
    /// </summary>
    private Transform FindArmEndBone()
    {
        return FindEndBoneByPrefix("arm");
    }

    #endregion

    #region 抓取系统

    private bool CanGrab()
    {
        return !isGrabbing;
    }

    private void TryGrab()
    {
        // 使用扇形检测抓取范围内的物体
        Vector3 grabOrigin = rootBone != null ? rootBone.position : transform.position;
        Vector3 grabForward = rootBone != null ? rootBone.forward : transform.forward;
        
        // 先用球形检测获取所有可能的物体
        Collider[] objects = Physics.OverlapSphere(grabOrigin, grabRange, grabbableObjects);

        // 寻找最近的符合条件的物体
        Collider closestObject = null;
        float closestDistance = float.MaxValue;

        foreach (Collider obj in objects)
        {
            // 排除 MeshCollider（通常是地面、墙壁等静态物体）
            if (obj is MeshCollider)
            {
                continue;
            }
            
            // 检查是否是自己的骨骼
            if (IsSelfBone(obj.transform))
            {
                continue; // 跳过自己的骨骼
            }
            
            if (obj.gameObject != gameObject && obj.GetComponent<Rigidbody>() != null)
            {
                // 检查是否是字母mesh（优先抓取字母）
                KeyMeshController keyMesh = obj.GetComponent<KeyMeshController>();
                if (keyMesh != null)
                {
                    // 可以直接抓取字母mesh
                    float distanceToTarget = Vector3.Distance(grabOrigin, obj.transform.position);
                    if (distanceToTarget < closestDistance)
                    {
                        closestDistance = distanceToTarget;
                        closestObject = obj;
                    }
                    continue; // 跳过其他检查
                }
                
                // 检查是否是骨骼对象
                if (IsBoneObject(obj.transform))
                {
                    // 如果是骨骼，只允许抓取末端骨骼（arm/tail/leg/wing的_0结尾）
                    if (!IsGrabbableEndBone(obj.transform))
                    {
                        if (debugMode)
                            Debug.Log($"⚠️ 跳过不可抓取的骨骼: {obj.name}");
                        continue;
                    }
                    else if (debugMode)
                    {
                        Debug.Log($"✓ 可抓取末端骨骼: {obj.name}");
                    }
                }
                
                // 计算到碰撞体表面的最近点和距离
                Vector3 closestPoint = obj.ClosestPoint(grabOrigin);
                float distanceToObject = Vector3.Distance(grabOrigin, closestPoint);
                
                // 扇形检测：检查物体是否在前方扇形区域内
                // 使用最近点来计算方向，更准确
                Vector3 directionToObject = (closestPoint - grabOrigin).normalized;
                float angleToObject = Vector3.Angle(grabForward, directionToObject);
                
                // 只有在扇形角度内且距离范围内的物体才能被抓取
                if (angleToObject <= grabAngle / 2f && distanceToObject <= grabRange)
                {
                    // 找到最近的物体
                    if (distanceToObject < closestDistance)
                    {
                        closestDistance = distanceToObject;
                        closestObject = obj;
                    }
                }
            }
        }
        
        // 抓取最近的物体
        if (closestObject != null)
        {
            if (debugMode)
                Debug.Log($"🤏 找到抓取目标 {closestObject.name} (到碰撞体距离: {closestDistance:F2}m)");
            GrabObject(closestObject.gameObject);
        }
    }

    private void GrabObject(GameObject target)
    {
        isGrabbing = true;
        grabbedObject = target;

        // 播放抓取音效
        PlaySound(attackSound);

        // 触发抓取动画
        animator.SetTrigger(GrabTriggerHash);
        animator.SetBool(IsGrabbingHash, true);

        // 创建关节连接 - 优先使用手臂末端骨骼
        Rigidbody targetRb = target.GetComponent<Rigidbody>();
        if (targetRb != null)
        {
            // 找到手臂末端骨骼（arm_*_0）
            Transform armEndBone = FindArmEndBone();
            
            if (armEndBone != null && boneRigidbodies.ContainsKey(armEndBone))
            {
                // 使用手臂末端骨骼创建连接
                grabbedJoint = armEndBone.gameObject.AddComponent<FixedJoint>();
                grabbedJoint.connectedBody = targetRb;
                grabbingBone = armEndBone;
                
                if (debugMode)
                    Debug.Log($"🤏 使用 {armEndBone.name} 抓住了 {target.name}");
            }
            else if (rootBone != null && boneRigidbodies.ContainsKey(rootBone))
            {
                // 回退1：使用rootBone创建连接
                grabbedJoint = rootBone.gameObject.AddComponent<FixedJoint>();
                grabbedJoint.connectedBody = targetRb;
                grabbingBone = rootBone;
                
                if (debugMode)
                    Debug.Log($"🤏 使用 {rootBone.name} 抓住了 {target.name}（未找到手臂末端骨骼）");
            }
            else
            {
                // 回退2：使用主对象创建连接
                grabbedJoint = gameObject.AddComponent<FixedJoint>();
                grabbedJoint.connectedBody = targetRb;
                grabbingBone = transform;
                
                if (debugMode)
                    Debug.Log($"🤏 使用主对象抓住了 {target.name}（未找到手臂或rootBone）");
            }
            
            // 创建抓取视觉反馈
            CreateGrabVisuals();
        }
    }

    private void ReleaseGrab()
    {
        if (grabbedObject != null)
        {
            // 播放投掷音效
            PlaySound(throwSound);
            
            // 投掷
            Rigidbody targetRb = grabbedObject.GetComponent<Rigidbody>();
            if (targetRb != null)
            {
                // 使用rootBone的朝向作为投掷方向
                Vector3 forward = rootBone != null ? rootBone.forward : transform.forward;
                Vector3 throwDirection = forward + Vector3.up * 0.3f;
                
                // 检查是否是字母mesh
                KeyMeshController keyMesh = grabbedObject.GetComponent<KeyMeshController>();
                if (keyMesh != null)
                {
                    // 字母mesh直接施加投掷力
                    targetRb.AddForce(throwDirection * throwForce, ForceMode.Impulse);
                    
                    if (debugMode)
                        Debug.Log($"🚀 投掷了字母mesh {keyMesh.GetLetter()}, 投掷力: {throwForce}");
                }
                else
                {
                    // 普通目标（角色）的投掷逻辑
                    // 对骨骼rigidbody施加的力为对DummyRoot施加的力的1/10，以保证角色不被拉扯
                    float boneForce = throwForce / 10f;
                    targetRb.AddForce(throwDirection * boneForce, ForceMode.Impulse);
                    
                    // 同时对目标的DummyRoot施加完整力
                    Transform targetDummyRoot = FindDummyRootOfTransform(grabbedObject.transform);
                    if (targetDummyRoot != null && targetDummyRoot != grabbedObject.transform)
                    {
                        Rigidbody rootRb = targetDummyRoot.GetComponent<Rigidbody>();
                        if (rootRb != null)
                        {
                            rootRb.AddForce(throwDirection * throwForce, ForceMode.Impulse);
                            if (debugMode)
                                Debug.Log($"   🎯 对骨骼施加投掷力: {boneForce:F2}, 对DummyRoot施加投掷力: {throwForce:F2}");
                        }
                    }
                }
            }

            if (debugMode)
                Debug.Log($"🚀 投掷了 {grabbedObject.name}");
        }

        // 清理关节
        if (grabbedJoint != null)
        {
            if (debugMode)
                Debug.Log($"🗑️ 销毁关节: {grabbedJoint.GetType().Name} 在 {grabbedJoint.gameObject.name}");
            
            Destroy(grabbedJoint);
            grabbedJoint = null;
        }
        else if (debugMode)
        {
            Debug.LogWarning("⚠️ grabbedJoint 为 null，无法销毁");
        }

        // 销毁抓取视觉反馈
        DestroyGrabVisuals();

        grabbedObject = null;
        grabbingBone = null;
        isGrabbing = false;

        if (animator != null)
        {
            animator.SetBool(IsGrabbingHash, false);
        }
    }

    /// <summary>
    /// 创建抓取视觉反馈（LineRenderer）
    /// </summary>
    private void CreateGrabVisuals()
    {
        if (!showGrabConnection) return;
        if (grabbingBone == null || grabbedObject == null) return;
        
        // 创建一个新的GameObject来承载LineRenderer
        GameObject lineObj = new GameObject("GrabConnectionLine");
        lineObj.transform.SetParent(transform);
        
        grabLineRenderer = lineObj.AddComponent<LineRenderer>();
        
        // 配置LineRenderer
        grabLineRenderer.startWidth = grabLineWidth;
        grabLineRenderer.endWidth = grabLineWidth;
        grabLineRenderer.positionCount = 2;
        grabLineRenderer.useWorldSpace = true;
        
        // 设置材质和颜色
        if (grabLineMaterial != null)
        {
            grabLineRenderer.material = grabLineMaterial;
        }
        else
        {
            // 使用默认的Sprites/Default材质
            grabLineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        }
        
        grabLineRenderer.startColor = grabLineColor;
        grabLineRenderer.endColor = grabLineColor;
        
        // 初始化位置
        grabLineRenderer.SetPosition(0, grabbingBone.position);
        grabLineRenderer.SetPosition(1, grabbedObject.transform.position);
        
        if (debugMode)
            Debug.Log($"✨ 创建抓取连接线：{grabbingBone.name} -> {grabbedObject.name}");
    }
    
    /// <summary>
    /// 更新抓取视觉反馈
    /// </summary>
    private void UpdateGrabVisuals()
    {
        if (!isGrabbing || grabLineRenderer == null) return;
        if (grabbingBone == null || grabbedObject == null)
        {
            DestroyGrabVisuals();
            return;
        }
        
        // 更新线条两端的位置
        grabLineRenderer.SetPosition(0, grabbingBone.position);
        grabLineRenderer.SetPosition(1, grabbedObject.transform.position);
    }
    
    /// <summary>
    /// 销毁抓取视觉反馈
    /// </summary>
    private void DestroyGrabVisuals()
    {
        if (grabLineRenderer != null)
        {
            if (grabLineRenderer.gameObject != null)
            {
                Destroy(grabLineRenderer.gameObject);
            }
            grabLineRenderer = null;
            
            if (debugMode)
                Debug.Log($"🗑️ 销毁抓取连接线");
        }
    }

    #endregion

    #region Ragdoll系统

    /// <summary>
    /// 查找Root骨骼（DummyRoot）
    /// </summary>
    private void FindRootBone()
    {
        Transform[] allTransforms = GetComponentsInChildren<Transform>();
        foreach (Transform t in allTransforms)
        {
            if (t.name.Contains("DummyRoot"))
            {
                rootBone = t;
                if (debugMode)
                    Debug.Log($"✓ 找到Root骨骼: {rootBone.name}");
                return;
            }
        }

        Debug.LogError("❌ 找不到DummyRoot骨骼！请确保模型有名为DummyRoot的骨骼");
    }

    /// <summary>
    /// 设置骨骼Ragdoll系统
    /// </summary>
    private void SetupBoneRagdoll()
    {
        if (debugMode)
            Debug.Log("🦴 开始设置骨骼Ragdoll系统...");

        // 1. 收集所有骨骼
        CollectAllBones();

        // 1.5 确保rootBone在allBones列表中
        if (rootBone != null && !allBones.Contains(rootBone))
        {
            allBones.Add(rootBone);
            if (debugMode)
                Debug.Log($"✓ 手动添加Root骨骼到列表: {rootBone.name}");
        }

        // 1.6 计算每个骨骼的平均质量
        if (allBones.Count > 0)
        {
            boneAverageMass = totalMass / allBones.Count;
            if (debugMode)
                Debug.Log($"📊 总质量={totalMass}, 骨骼数={allBones.Count}, 平均质量={boneAverageMass:F3}");
        }

        // 2. 为每个骨骼添加Rigidbody和Collider
        foreach (Transform bone in allBones)
        {
            SetupBonePhysics(bone);
        }

        // 3. 为每个骨骼添加ConfigurableJoint
        foreach (Transform bone in allBones)
        {
            SetupBoneJoint(bone);
        }

        // 4. 设置rb为rootBone的Rigidbody
        if (rootBone != null && boneRigidbodies.ContainsKey(rootBone))
        {
            rb = boneRigidbodies[rootBone];
            if (debugMode)
                Debug.Log($"✓ 设置主Rigidbody为Root骨骼的Rigidbody: {rootBone.name}");
        }
        else if (rootBone != null)
        {
            Debug.LogError($"❌ Root骨骼 {rootBone.name} 没有Rigidbody！");
        }

        // 5. 查找腿部根骨骼用于行走动画
        FindLegRootBones();

        if (debugMode)
            Debug.Log($"✅ 骨骼Ragdoll设置完成！共设置了 {allBones.Count} 个骨骼");
    }

    /// <summary>
    /// 收集所有骨骼 - 根据名称匹配
    /// </summary>
    private void CollectAllBones()
    {
        allBones.Clear();

        if (animator != null)
        {
            Transform[] bones = animator.GetComponentsInChildren<Transform>();
            
            foreach (Transform bone in bones)
            {
                // 排除根对象本身
                if (bone != transform && IsBone(bone))
                {
                    allBones.Add(bone);
                }
            }
        }

        if (debugMode)
            Debug.Log($"📊 收集到 {allBones.Count} 个骨骼 {string.Join(", ", allBones.Select(b => b.name))}");
    }

    /// <summary>
    /// 判断Transform是否是骨骼
    /// </summary>
    private bool IsBone(Transform t)
    {
        string name = t.name;
        
        // 包含常见骨骼命名
        bool hasBoneKeyword = name.Contains("DummyRoot") ||
                              name.Contains("Spine") || 
                              name.Contains("arm") || 
                              name.Contains("Leg") || 
                              name.Contains("neck") || 
                              name.Contains("head") || 
                              name.Contains("tail") ||
                              name.Contains("ear") ||
                              name.Contains("Hip") ||
                              name.Contains("Chest") ||
                              name.Contains("Bone");

        // 排除Mesh渲染对象
        bool isNotMesh = t.GetComponent<MeshRenderer>() == null && 
                         t.GetComponent<SkinnedMeshRenderer>() == null;

        return hasBoneKeyword && isNotMesh;
    }
    
    /// <summary>
    /// 检查Transform是否是当前角色的骨骼
    /// </summary>
    private bool IsSelfBone(Transform t)
    {
        // 检查是否在骨骼列表中
        if (allBones.Contains(t))
        {
            return true;
        }
        
        // 检查是否是骨骼的子对象或父对象
        Transform current = t;
        while (current != null)
        {
            if (allBones.Contains(current))
            {
                return true;
            }
            current = current.parent;
        }
        
        return false;
    }
    
    /// <summary>
    /// 查找Transform所属的DummyRoot（向上查找父级）
    /// </summary>
    private Transform FindDummyRootOfTransform(Transform t)
    {
        Transform current = t;
        while (current != null)
        {
            if (current.name.Contains("DummyRoot"))
            {
                return current;
            }
            current = current.parent;
        }
        return null;
    }
    
    /// <summary>
    /// 查找腿部根骨骼（index最大的Leg骨骼）用于行走动画
    /// </summary>
    private void FindLegRootBones()
    {
        legRootBones.Clear();
        
        // 用于存储每条腿的最大index骨骼
        Dictionary<string, Transform> legRootMap = new Dictionary<string, Transform>();
        Dictionary<string, int> legMaxIndexMap = new Dictionary<string, int>();
        
        foreach (Transform bone in allBones)
        {
            string boneName = bone.name;
            
            // 检查是否是Leg骨骼 (例如: Leg_R0_2, Leg_L1_1)
            if (boneName.StartsWith("Leg", System.StringComparison.OrdinalIgnoreCase))
            {
                // 解析骨骼名称格式: Leg_[R/L][number]_[index]
                string[] parts = boneName.Split('_');
                
                if (parts.Length >= 3)
                {
                    // 提取腿的标识 (例如: "Leg_R0", "Leg_L1")
                    string legId = parts[0] + "_" + parts[1];
                    
                    // 提取index
                    if (int.TryParse(parts[2], out int index))
                    {
                        // 如果是这条腿目前发现的最大index，则更新
                        if (!legMaxIndexMap.ContainsKey(legId) || index > legMaxIndexMap[legId])
                        {
                            legMaxIndexMap[legId] = index;
                            legRootMap[legId] = bone;
                        }
                    }
                }
            }
        }
        
        // 将找到的腿部根骨骼加入列表
        foreach (var kvp in legRootMap)
        {
            legRootBones.Add(kvp.Value);
            
            // 保存初始旋转
            legInitialRotations[kvp.Value] = kvp.Value.localRotation;
            
            // 正确解析左右腿：Leg_R0_2 → R0 → 右腿, Leg_L0_2 → L0 → 左腿
            bool isLeft = false;
            string[] parts = kvp.Value.name.Split('_');
            if (parts.Length >= 2)
            {
                string legSide = parts[1].ToUpper();
                isLeft = legSide.StartsWith("L");
            }
            string side = isLeft ? "左腿" : "右腿";
            
            if (debugMode)
                Debug.Log($"🦵 找到腿部根骨骼: {kvp.Value.name} (腿部ID: {kvp.Key}, {side}, parts[1]={parts[1]}, 初始旋转={kvp.Value.localRotation.eulerAngles})");
        }
        
        if (debugMode)
            Debug.Log($"✓ 共找到 {legRootBones.Count} 个腿部根骨骼用于行走动画");
    }
    
    /// <summary>
    /// 更新行走动画
    /// </summary>
    private void UpdateWalkAnimation()
    {
        if (!enableWalkAnimation || legRootBones.Count == 0)
            return;
        
        // 只在移动时播放动画
        bool isMoving = inputVector.magnitude > 0.1f;
        
        if (isMoving)
        {
            // 更新动画时间
            walkAnimationTime += Time.deltaTime * legSwingSpeed;
            
            // 为每条腿添加摆动
            for (int i = 0; i < legRootBones.Count; i++)
            {
                Transform legRoot = legRootBones[i];
                if (legRoot == null) continue;
                
                // 根据腿的名称判断是左腿还是右腿，设置相位差
                // 名称格式: Leg_R0_2 或 Leg_L0_2
                // 检查第一个下划线后的字符是R还是L
                bool isLeftLeg = false;
                string[] parts = legRoot.name.Split('_');
                if (parts.Length >= 2)
                {
                    string legSide = parts[1].ToUpper(); // R0, L0, R1, L1等
                    isLeftLeg = legSide.StartsWith("L");
                }
                // float phaseOffset = isLeftLeg ? Mathf.PI : 0f; // 左右腿相位相反
                float phaseOffset = 0f;
                
                // 计算摆动角度 (使用sine波)
                float swingAmount = Mathf.Sin(walkAnimationTime + phaseOffset) * legSwingAngle;
                
                // 调试信息：每秒输出一次
                if (debugMode && Time.frameCount % 60 == 0)
                {
                    Debug.Log($"🦵 {legRoot.name}: {(isLeftLeg ? "左腿" : "右腿")}, 相位={phaseOffset:F2}, 时间={walkAnimationTime:F2}, 摆动角度={swingAmount:F2}");
                }
                
                // 应用旋转 (直接修改骨骼的localRotation)
                if (legInitialRotations.ContainsKey(legRoot))
                {
                    // 获取初始旋转
                    Quaternion initialRotation = legInitialRotations[legRoot];
                    
                    // 计算摆动旋转（相对旋转）
                    Vector3 rotationEuler = legSwingAxis * swingAmount;
                    Quaternion swingRotation = Quaternion.Euler(rotationEuler);
                    
                    // 应用：初始旋转 * 摆动旋转
                    legRoot.localRotation = initialRotation * swingRotation;
                }
            }
        }
        // else
        // {
        //     // 不移动时，重置腿部位置
        //     walkAnimationTime = 0f;
            
        //     foreach (Transform legRoot in legRootBones)
        //     {
        //         if (legRoot == null) continue;
                
        //         // 直接重置到初始旋转
        //         if (legInitialRotations.ContainsKey(legRoot))
        //         {
        //             legRoot.localRotation = legInitialRotations[legRoot];
        //         }
        //     }
        // }
    }
    
    /// <summary>
    /// 检查Transform是否是骨骼对象（根据名称判断）
    /// </summary>
    private bool IsBoneObject(Transform t)
    {
        string name = t.name;
        
        // 检查是否包含骨骼相关关键词
        if (name.Contains("Bone") || 
            name.Contains("bone") || 
            name.Contains("Spine") || 
            name.Contains("spine") || 
            name.Contains("DummyRoot") ||
            name.Contains("arm") ||
            name.Contains("Arm") ||
            name.Contains("leg") ||
            name.Contains("Leg") ||
            name.Contains("neck") ||
            name.Contains("Neck") ||
            name.Contains("head") ||
            name.Contains("Head") ||
            name.Contains("tail") ||
            name.Contains("Tail") ||
            name.Contains("ear") ||
            name.Contains("Hip") ||
            name.Contains("hip") ||
            name.Contains("Chest") ||
            name.Contains("chest"))
        {
            if (debugMode)
                Debug.Log($"🚫 识别为骨骼对象: {name}");
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// 检查是否是可抓取的末端骨骼（arm/tail/leg/wing开头且_0结尾）
    /// </summary>
    private bool IsGrabbableEndBone(Transform t)
    {
        string name = t.name.ToLower(); // 转换为小写进行比较
        
        // 检查是否以arm、tail、leg、wing开头，并且以_0结尾
        bool startsWithGrabbablePart = name.StartsWith("arm") || 
                                       name.StartsWith("tail") || 
                                       name.StartsWith("leg") || 
                                       name.StartsWith("ear") ||
                                       name.StartsWith("wing");
        
        bool endsWithZero = name.EndsWith("_0");
        
        return startsWithGrabbablePart && endsWithZero;
    }
    
    /// <summary>
    /// 获取当前玩家应使用的Layer名称
    /// </summary>
    private string GetPlayerLayerName()
    {
        return playerType == PlayerType.Player1 ? "AnimalBones_Player1" : "AnimalBones_Player2";
    }
    
    /// <summary>
    /// 为单个骨骼设置物理组件
    /// </summary>
    private void SetupBonePhysics(Transform bone)
    {
        // 根据玩家类型设置骨骼Layer
        string layerName = GetPlayerLayerName();
        int boneLayer = LayerMask.NameToLayer(layerName);
        if (boneLayer == -1)
        {
            Debug.LogWarning($"⚠️ Layer '{layerName}' 不存在！请在Project Settings > Tags and Layers中创建。骨骼将使用默认Layer。");
        }
        else
        {
            bone.gameObject.layer = boneLayer;
        }

        // 添加Rigidbody
        Rigidbody boneRb = bone.GetComponent<Rigidbody>();
        if (boneRb == null)
        {
            boneRb = bone.gameObject.AddComponent<Rigidbody>();
        }

        // 使用平均质量分配
        bool isRoot = bone.name.Contains("DummyRoot");
        boneRb.mass = boneAverageMass;
        
        if (debugMode)
            Debug.Log($"   设置骨骼 {bone.name} 质量={boneAverageMass:F3}");
        
        boneRb.drag = 0f;
        boneRb.angularDrag = 0f;
        boneRb.interpolation = RigidbodyInterpolation.Interpolate;
        boneRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        boneRb.maxDepenetrationVelocity = 100f;  // 默认是无限大！
        // Root骨骼约束旋转
        if (isRoot)
        {
            boneRb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        boneRigidbodies[bone] = boneRb;

        // 添加CapsuleCollider
        if (bone.GetComponent<Collider>() == null)
        {
            AddBoneCollider(bone);
        }

        if (debugMode)
            Debug.Log($"✓ 为 {bone.name} 添加了Rigidbody{(isRoot ? " (Root)" : "")} [Layer: {(boneLayer != -1 ? layerName : "Default")}]");
    }

    /// <summary>
    /// 为骨骼添加固定参数的CapsuleCollider
    /// </summary>
    private void AddBoneCollider(Transform bone)
    {
        CapsuleCollider capsule = bone.gameObject.AddComponent<CapsuleCollider>();
        capsule.height = 0.001f;
        capsule.radius = 0.0004f;
        capsule.center = new Vector3(0, 0f, 0);
        capsule.direction = 1; // Y轴方向
    }

    /// <summary>
    /// 为骨骼设置ConfigurableJoint
    /// </summary>
    private void SetupBoneJoint(Transform bone)
    {
        // 查找父骨骼
        Transform parentBone = FindParentBone(bone);
        if (parentBone == null) return;

        // 父骨骼必须有Rigidbody
        // if (!boneRigidbodies.ContainsKey(parentBone)) return;

        ConfigurableJoint joint = bone.gameObject.GetComponent<ConfigurableJoint>();
        if (joint == null)
        {
            joint = bone.gameObject.AddComponent<ConfigurableJoint>();
        }

        if (    boneRigidbodies.ContainsKey(parentBone))
        {
            joint.connectedBody = boneRigidbodies[parentBone];
            joint.autoConfigureConnectedAnchor = true;
        }
        else
        {
            Debug.LogWarning($"⚠️ 父骨骼 {parentBone.name} 没有Rigidbody！");
        }


        bool isRoot = bone.name.Contains("DummyRoot");

        if (isRoot)
        {
            // Root骨骼: X/Y/Z motion = Free, Angular = Limited
            joint.xMotion = ConfigurableJointMotion.Free;
            joint.yMotion = ConfigurableJointMotion.Free;
            joint.zMotion = ConfigurableJointMotion.Free;

            joint.angularXMotion = ConfigurableJointMotion.Free;
            joint.angularYMotion = ConfigurableJointMotion.Free;
            joint.angularZMotion = ConfigurableJointMotion.Free;
            // 设置Angular Drive - 提供阻尼和弹性
            JointDrive angularDrive = new JointDrive();
            angularDrive.positionSpring =  2000f;
            angularDrive.positionDamper = 10f;
            angularDrive.maximumForce = 100f;
            
            joint.angularXDrive = angularDrive;
            joint.angularYZDrive = angularDrive;

        }
        else
        {
            // 非Root骨骼: X/Y/Z motion = Locked, Angular = Free
            joint.xMotion = ConfigurableJointMotion.Locked;
            joint.yMotion = ConfigurableJointMotion.Locked;
            joint.zMotion = ConfigurableJointMotion.Locked;

            joint.angularXMotion = ConfigurableJointMotion.Free;
            joint.angularYMotion = ConfigurableJointMotion.Free;
            joint.angularZMotion = ConfigurableJointMotion.Free;
            
            // 设置Angular Drive - 提供阻尼和弹性
            JointDrive angularDrive = new JointDrive();
            angularDrive.positionSpring =  500f;
            angularDrive.positionDamper = 0f;
            angularDrive.maximumForce = 100f;
            
            joint.angularXDrive = angularDrive;
            joint.angularYZDrive = angularDrive;
        }

        boneJoints[bone] = joint;

        if (debugMode)
            Debug.Log($"✓ 为 {bone.name} 添加了ConfigurableJoint{(isRoot ? " (Root - Free Motion)" : " (Locked Position, Free Angular, Spring=180)")}");
    }

    /// <summary>
    /// 查找父骨骼
    /// </summary>
    private Transform FindParentBone(Transform bone)
    {
        Transform current = bone.parent;

        while (current != null)
        {
            if (allBones.Contains(current))
            {
                return current;
            }
            current = current.parent;
        }

        return null;
    }

    /// <summary>
    /// 清理Ragdoll组件
    /// </summary>
    [ContextMenu("Remove Ragdoll")]
    public void RemoveRagdoll()
    {
        foreach (Transform bone in allBones)
        {
            // 移除关节
            ConfigurableJoint joint = bone.GetComponent<ConfigurableJoint>();
            if (joint != null)
            {
                if (Application.isPlaying)
                    Destroy(joint);
                else
                    DestroyImmediate(joint);
            }

            // 移除Rigidbody
            Rigidbody boneRb = bone.GetComponent<Rigidbody>();
            if (boneRb != null)
            {
                if (Application.isPlaying)
                    Destroy(boneRb);
                else
                    DestroyImmediate(boneRb);
            }

            // 移除Collider
            Collider col = bone.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying)
                    Destroy(col);
                else
                    DestroyImmediate(col);
            }
        }

        boneRigidbodies.Clear();
        boneJoints.Clear();
        allBones.Clear();
        rb = null;
        rootBone = null;

        if (debugMode)
            Debug.Log("🗑️ Ragdoll组件已移除");
    }

    #endregion

    #region 质量伤害系统

    /// <summary>
    /// 计算当前生物造成的质量伤害（基于质量比例）
    /// </summary>
    private float CalculateMassDamage()
    {
        // massRatio = currentMass / STANDARD_MASS (10)
        // At standard mass (10), deals 0.5 damage
        // At 30 mass, deals 1.5 damage
        // At 5 mass, deals 0.25 damage
        return massRatio * BASE_MASS_DAMAGE;
    }

    /// <summary>
    /// 承受质量伤害
    /// </summary>
    public void TakeDamage(float massDamage)
    {
        if (isDefeated) return; // Already defeated
        
        // 如果处于晕眩状态，不增加受击计数
        if (!isStunned)
        {
            hitCount++;
            
            if (debugMode)
                Debug.Log($"[Hit] {gameObject.name} 受到攻击，受击计数: {hitCount}/{hitsToStun}");
            
            // 检查是否达到晕眩条件
            if (hitCount >= hitsToStun)
            {
                TriggerStun();
            }
        }
        
        currentMass -= massDamage;
        
        // Check defeat BEFORE clamping so we can detect crossing the threshold
        CheckDefeat();
        
        // Clamp after defeat check (只限制最小值，移除最大值限制)
        currentMass = Mathf.Max(currentMass, MIN_MASS);
        
        if (debugMode)
            Debug.Log($"💔 {gameObject.name} 受到质量伤害 {massDamage:F2}, 当前质量={currentMass:F1}");
        
        // Reapply mass effects (speed/force changes and update rigidbody masses)
        ApplyMassRatioEffects();
    }

    /// <summary>
    /// 修改质量（用于缩圈系统）
    /// </summary>
    public void ModifyMass(float deltaMass)
    {
        if (isDefeated) return;
        
        currentMass += deltaMass;
        
        // Check defeat before clamping (标记为缩圈导致的击败)
        CheckDefeat(true);
        
        // Clamp after defeat check (只限制最小值，移除最大值限制)
        currentMass = Mathf.Max(currentMass, MIN_MASS);
        
        // Reapply mass effects
        ApplyMassRatioEffects();
    }

    /// <summary>
    /// 检查是否被击败
    /// </summary>
    /// <param name="isFromCircleShrink">是否因缩圈扣血导致的击败</param>
    /// <returns>是否被击败</returns>
    private bool CheckDefeat(bool isFromCircleShrink = false)
    {
        if (currentMass < MIN_MASS && !isDefeated)
        {
            isDefeated = true;
            
            // 如果正在击晕状态，停止击晕恢复协程
            if (isStunned && stunRecoveryCoroutine != null)
            {
                StopCoroutine(stunRecoveryCoroutine);
                stunRecoveryCoroutine = null;
                
                if (debugMode)
                    Debug.Log($"⚠️ {gameObject.name} 在击晕期间被击败，停止击晕恢复");
            }
            
            // 清除击晕状态（击败状态优先）
            isStunned = false;
            
            if (debugMode)
                Debug.Log($"💀 {gameObject.name} 被击败了！质量={currentMass:F1}");
            
            // Show defeat UI with player type
            DefeatUI defeatUI = gameObject.AddComponent<DefeatUI>();
            defeatUI.Initialize(playerType);
            defeatUI.Show();
            
            // Enable free ragdoll effect by weakening all joints
            EnableRagdollMode();
            
            // 如果是缩圈导致的击败，给DummyRoot施加一个力让其倒下
            if (isFromCircleShrink && rootBone != null && rb != null)
            {
                ApplyDefeatForce();
            }
            
            // Notify GameStateManager instead of directly pausing arena
            GameStateManager gameStateManager = GameStateManager.Instance;
            if (gameStateManager != null)
            {
                gameStateManager.OnPlayerDefeated(playerType);
            }
            else
            {
                // Fallback: 如果没有GameStateManager，直接暂停arena
                ArenaShrinkingCircle arena = FindObjectOfType<ArenaShrinkingCircle>();
                if (arena != null)
                {
                    arena.PauseGame();
                }
            }
            
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// 应用击败时的力（让角色倒下）
    /// </summary>
    private void ApplyDefeatForce()
    {
        if (rb == null || rootBone == null) return;
        
        // 随机选择一个方向（稍微向上倾斜，确保倒下）
        float randomAngle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        Vector3 forceDirection = new Vector3(
            Mathf.Cos(randomAngle),
            0.3f, // 稍微向上，避免直接压在地面上
            Mathf.Sin(randomAngle)
        ).normalized;
        
        // 施加一个中等大小的力（确保能够打破平衡）
        float forceMagnitude = 15f; // 可调整的力大小
        rb.AddForce(forceDirection * forceMagnitude, ForceMode.Impulse);
        
        // 同时施加一个旋转扭矩，让角色旋转倒下
        Vector3 torqueDirection = Vector3.Cross(forceDirection, Vector3.up);
        float torqueMagnitude = 10f; // 可调整的扭矩大小
        rb.AddTorque(torqueDirection * torqueMagnitude, ForceMode.Impulse);
        
        if (debugMode)
            Debug.Log($"💥 {gameObject.name} 因缩圈被击败，施加倒下力: {forceDirection} * {forceMagnitude}");
    }
    
    /// <summary>
    /// 启用自由布娃娃模式 - 降低关节弹簧强度
    /// </summary>
    private void EnableRagdollMode()
    {
        EnableRagdollModeInternal(false); // 被击败时不需要保存原始设置
    }
    
    /// <summary>
    /// 启用自由布娃娃模式（内部实现，支持保存原始设置）
    /// </summary>
    private void EnableRagdollModeInternal(bool saveOriginalSettings = false)
    {
        // 查找所有ConfigurableJoint（包括所有骨骼）
        ConfigurableJoint[] joints = GetComponentsInChildren<ConfigurableJoint>();
        
        if (joints.Length == 0)
        {
            Debug.LogWarning($"[Ragdoll] 未找到ConfigurableJoint组件");
            return;
        }
        
        Debug.Log($"[Ragdoll] 启用自由ragdoll模式，调整 {joints.Length} 个关节");
        
        foreach (ConfigurableJoint joint in joints)
        {
            if (joint == null) continue;
            
            // 如果需要保存原始设置且尚未保存
            if (saveOriginalSettings && !originalJointDrives.ContainsKey(joint))
            {
                originalJointDrives[joint] = joint.angularXDrive;
            }
            
            // 调整弹簧驱动（大幅降低强度）
            JointDrive angularDrive = new JointDrive();
            angularDrive.positionSpring =  50f;
            angularDrive.positionDamper = 0f;
            angularDrive.maximumForce = 2f;
            
            joint.angularXDrive = angularDrive;
            joint.angularYZDrive = angularDrive;
            
            // 可选：增加关节的自由度（如果需要更自由的运动）
            // joint.angularXMotion = ConfigurableJointMotion.Free;
            // joint.angularYMotion = ConfigurableJointMotion.Free;
            // joint.angularZMotion = ConfigurableJointMotion.Free;
        }
        
        // 可选：降低所有Rigidbody的drag，让运动更自然
        Rigidbody[] rigidbodies = GetComponentsInChildren<Rigidbody>();
        foreach (Rigidbody rb in rigidbodies)
        {
            if (rb == null) continue;
            
            // 如果需要保存原始设置且尚未保存
            if (saveOriginalSettings)
            {
                if (!originalRigidbodyDrags.ContainsKey(rb))
                {
                    originalRigidbodyDrags[rb] = rb.drag;
                }
                if (!originalRigidbodyAngularDrags.ContainsKey(rb))
                {
                    originalRigidbodyAngularDrags[rb] = rb.angularDrag;
                }
            }
            
            rb.drag = 0f;         // 轻微阻力
            rb.angularDrag = 0f;  // 轻微角度阻力
        }
        
        if (debugMode)
            Debug.Log($"[Ragdoll] ✅ 已启用自由ragdoll效果：关节={joints.Length}, 刚体={rigidbodies.Length}");
    }
    
    /// <summary>
    /// 恢复原始joint设置
    /// </summary>
    private void RestoreOriginalJointSettings()
    {
        // 恢复所有joint的原始设置
        foreach (var kvp in originalJointDrives)
        {
            ConfigurableJoint joint = kvp.Key;
            if (joint == null) continue;
            
            JointDrive originalDrive = kvp.Value;
            joint.angularXDrive = originalDrive;
            joint.angularYZDrive = originalDrive;
        }
        
        // 恢复所有rigidbody的原始drag设置
        foreach (var kvp in originalRigidbodyDrags)
        {
            Rigidbody rb = kvp.Key;
            if (rb == null) continue;
            rb.drag = kvp.Value;
        }
        
        foreach (var kvp in originalRigidbodyAngularDrags)
        {
            Rigidbody rb = kvp.Key;
            if (rb == null) continue;
            rb.angularDrag = kvp.Value;
        }
        
        if (debugMode)
            Debug.Log($"[Ragdoll] ✅ 已恢复原始joint设置：关节={originalJointDrives.Count}, 刚体={originalRigidbodyDrags.Count}");
    }
    
    /// <summary>
    /// 触发晕眩状态
    /// </summary>
    private void TriggerStun()
    {
        if (isStunned || isDefeated) return;
        
        isStunned = true;
        hitCount = 0; // 重置受击计数
        
        // 播放被击晕音效
        PlaySound(stunnedSound);
        
        if (debugMode)
            Debug.Log($"💫 {gameObject.name} 进入晕眩状态！持续 {stunDuration} 秒");
        
        // 启用ragdoll模式（保存原始设置）
        EnableRagdollModeInternal(true);
        
        // 禁用输入
        inputVector = Vector2.zero;
        
        // 停止当前攻击/抓取
        if (isAttacking)
        {
            isAttacking = false;
            animator.SetBool(IsAttackingHash, false);
        }
        
        if (isGrabbing)
        {
            ReleaseGrab();
        }
        
        // 启动恢复协程
        if (stunRecoveryCoroutine != null)
        {
            StopCoroutine(stunRecoveryCoroutine);
        }
        stunRecoveryCoroutine = StartCoroutine(RecoverFromStun());
    }
    
    /// <summary>
    /// 从晕眩状态恢复
    /// </summary>
    private System.Collections.IEnumerator RecoverFromStun()
    {
        yield return new WaitForSeconds(stunDuration);
        
        // 如果已被击败，不恢复（保持ragdoll状态）
        if (isDefeated)
        {
            if (debugMode)
                Debug.Log($"⚠️ {gameObject.name} 在击晕期间被击败，不恢复击晕状态");
            stunRecoveryCoroutine = null;
            yield break;
        }
        
        // 恢复原始joint设置
        RestoreOriginalJointSettings();
        
        isStunned = false;
        
        if (debugMode)
            Debug.Log($"✨ {gameObject.name} 从晕眩状态恢复！");
        
        stunRecoveryCoroutine = null;
    }

    /// <summary>
    /// 获取当前质量（供UI显示用）
    /// </summary>
    public float GetCurrentMass()
    {
        return currentMass;
    }
    
    /// <summary>
    /// 获取标准质量（考虑等级倍率）
    /// </summary>
    private float GetStandardMass()
    {
        float levelMultiplier = ApplyLevelBonus();
        return STANDARD_MASS * levelMultiplier;
    }
    
    /// <summary>
    /// 重置所有状态到初始状态（用于开始新游戏）
    /// </summary>
    public void ResetAllState()
    {
        // 重置质量（应用等级倍率）
        currentMass = GetStandardMass();
        
        // 恢复击败状态
        if (isDefeated)
        {
            isDefeated = false;
            
            // 恢复原始joint设置（如果有保存的话）
            if (originalJointDrives.Count > 0)
            {
                RestoreOriginalJointSettings();
            }
            else
            {
                // 如果没有保存的原始设置，使用默认值恢复joint
                RestoreJointSettingsToDefault();
            }
            
            // 移除DefeatUI
            DefeatUI defeatUI = GetComponent<DefeatUI>();
            if (defeatUI != null)
            {
                Destroy(defeatUI);
            }
            
            // 清理DefeatUI的Canvas元素
            CleanupDefeatUI();
        }
        
        // 重置击晕状态
        if (isStunned)
        {
            isStunned = false;
            hitCount = 0;
            
            // 停止击晕恢复协程
            if (stunRecoveryCoroutine != null)
            {
                StopCoroutine(stunRecoveryCoroutine);
                stunRecoveryCoroutine = null;
            }
            
            // 恢复joint设置
            if (originalJointDrives.Count > 0)
            {
                RestoreOriginalJointSettings();
            }
            else
            {
                RestoreJointSettingsToDefault();
            }
        }
        
        // 重置受击计数
        hitCount = 0;
        
        // 释放抓取（如果有）
        if (isGrabbing)
        {
            ReleaseGrab();
        }
        
        // 重置移动状态
        inputVector = Vector2.zero;
        
        // 停止攻击动画
        if (isPlayingAttackAnimation)
        {
            isPlayingAttackAnimation = false;
        }
        
        // 重新应用质量效果
        ApplyMassRatioEffects();
        
        if (debugMode)
        {
            Debug.Log($"🔄 {gameObject.name} 所有状态已重置到初始状态");
        }
    }
    
    /// <summary>
    /// 重置质量为标准值（用于失败者重新生成后重置胜者质量）
    /// </summary>
    public void ResetMass()
    {
        currentMass = GetStandardMass();
        ApplyMassRatioEffects();
        
        if (debugMode)
            Debug.Log($"🔄 {gameObject.name} 质量已重置为标准值: {GetStandardMass():F2} (等级倍率: {ApplyLevelBonus():F2}x)");
    }
    
    /// <summary>
    /// 从被击败状态恢复（用于胜者重新生成后恢复失败者状态）
    /// </summary>
    public void RestoreFromDefeat()
    {
        if (!isDefeated) return;
        
        isDefeated = false;
        currentMass = GetStandardMass();
        
        // 恢复原始joint设置（如果有保存的话）
        if (originalJointDrives.Count > 0)
        {
            RestoreOriginalJointSettings();
        }
        else
        {
            // 如果没有保存的原始设置，使用默认值恢复joint
            RestoreJointSettingsToDefault();
        }
        
        // 重新应用质量效果
        ApplyMassRatioEffects();
        
        // 移除DefeatUI
        DefeatUI defeatUI = GetComponent<DefeatUI>();
        if (defeatUI != null)
        {
            Destroy(defeatUI);
        }
        
        // 清理DefeatUI的Canvas元素
        CleanupDefeatUI();
        
        if (debugMode)
            Debug.Log($"✨ {gameObject.name} 从被击败状态恢复！质量重置为: {GetStandardMass():F2} (等级倍率: {ApplyLevelBonus():F2}x)");
    }
    
    /// <summary>
    /// 恢复joint设置为默认值（用于恢复被击败状态）
    /// </summary>
    private void RestoreJointSettingsToDefault()
    {
        ConfigurableJoint[] joints = GetComponentsInChildren<ConfigurableJoint>();
        
        foreach (ConfigurableJoint joint in joints)
        {
            if (joint == null) continue;
            
            Transform bone = joint.transform;
            bool isRoot = bone.name.Contains("DummyRoot");
            
            // 恢复默认的Angular Drive设置
            JointDrive angularDrive = new JointDrive();
            
            if (isRoot)
            {
                // Root骨骼的默认设置
                angularDrive.positionSpring = 2000f;
                angularDrive.positionDamper = 10f;
                angularDrive.maximumForce = 100f;
            }
            else
            {
                // 非Root骨骼的默认设置
                angularDrive.positionSpring = 500f;
                angularDrive.positionDamper = 0f;
                angularDrive.maximumForce = 100f;
            }
            
            joint.angularXDrive = angularDrive;
            joint.angularYZDrive = angularDrive;
        }
        
        // 恢复Rigidbody的默认drag设置
        Rigidbody[] rigidbodies = GetComponentsInChildren<Rigidbody>();
        foreach (Rigidbody rb in rigidbodies)
        {
            if (rb == null) continue;
            rb.drag = 0f;
            rb.angularDrag = 0f;
        }
        
        if (debugMode)
            Debug.Log($"[Ragdoll] ✅ 已恢复默认joint设置：关节={joints.Length}, 刚体={rigidbodies.Length}");
    }
    
    /// <summary>
    /// 清理DefeatUI的Canvas元素
    /// </summary>
    private void CleanupDefeatUI()
    {
        TMPro.TextMeshProUGUI[] allTexts = FindObjectsOfType<TMPro.TextMeshProUGUI>();
        foreach (var text in allTexts)
        {
            if (text.name == $"DefeatText_{playerType}")
            {
                Destroy(text.gameObject);
            }
        }
    }

    #endregion

    // 属性访问器
    public bool IsGrounded => isGrounded;
    public bool IsMoving => inputVector.magnitude > 0.1f;
    public bool IsAttacking => isAttacking;
    public bool IsGrabbing => isGrabbing;
    public bool IsDefeated => isDefeated;
    public bool IsStunned => isStunned;
    public float MoveSpeed { get => moveSpeed; set => moveSpeed = value; }
    public float JumpForce { get => jumpForce; set => jumpForce = value; }
    
    // 玩家类型属性
    public PlayerType PlayerTypeValue { get => playerType; set => playerType = value; }
    
    /// <summary>
    /// 设置为Player1
    /// </summary>
    public void SetPlayer1()
    {
        playerType = PlayerType.Player1;
        if (debugMode)
            Debug.Log("🎮 设置为Player1");
    }
    
    /// <summary>
    /// 设置为Player2
    /// </summary>
    public void SetPlayer2()
    {
        playerType = PlayerType.Player2;
        if (debugMode)
            Debug.Log("🎮 设置为Player2");
    }

    /// <summary>
    /// 绘制扇形Gizmo
    /// </summary>
    private void DrawSectorGizmo(Vector3 origin, Vector3 forward, float range, float angle)
    {
        // 绘制扇形的射线（左右边界）
        Vector3 leftDirection = Quaternion.Euler(0, -angle / 2f, 0) * forward;
        Vector3 rightDirection = Quaternion.Euler(0, angle / 2f, 0) * forward;
        
        Gizmos.DrawLine(origin, origin + leftDirection * range);
        Gizmos.DrawLine(origin, origin + rightDirection * range);
        
        // 绘制扇形的弧线
        int segments = 20;
        Vector3 prevPoint = origin + leftDirection * range;
        for (int i = 1; i <= segments; i++)
        {
            float t = i / (float)segments;
            float currentAngle = -angle / 2f + angle * t;
            Vector3 direction = Quaternion.Euler(0, currentAngle, 0) * forward;
            Vector3 point = origin + direction * range;
            Gizmos.DrawLine(prevPoint, point);
            prevPoint = point;
        }
        
        // 绘制中心线
        Gizmos.DrawLine(origin, origin + forward * range);
    }
    
    private void OnDrawGizmosSelected()
    {
        Vector3 centerPos = rootBone != null ? rootBone.position : transform.position;

        // 绘制地面检测射线 - 使用所有骨骼Collider的最低点
        if (allBones.Count > 0)
        {
            // 找到最低点（与CheckGround相同的逻辑）
            Vector3 rayOrigin = Vector3.zero;
            float lowestY = float.MaxValue;
            bool foundCollider = false;

            foreach (Transform bone in allBones)
            {
                Collider col = bone.GetComponent<Collider>();
                if (col != null)
                {
                    Vector3 colliderMin = col.bounds.min;
                    if (colliderMin.y < lowestY)
                    {
                        lowestY = colliderMin.y;
                        rayOrigin = colliderMin;
                        foundCollider = true;
                    }
                }
            }

            if (!foundCollider && rootBone != null)
            {
                rayOrigin = rootBone.position;
                foundCollider = true;
            }

            if (foundCollider)
            {
                Gizmos.color = isGrounded ? Color.green : Color.red;
                Gizmos.DrawLine(rayOrigin, rayOrigin + Vector3.down * groundCheckDistance);

                // 绘制射线起点（最低点）
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(rayOrigin, 0.05f);
            }
        }

        // 绘制攻击范围（扇形）
        Gizmos.color = Color.red;
        Vector3 attackForward = rootBone != null ? rootBone.forward : transform.forward;
        DrawSectorGizmo(centerPos, attackForward, attackRange, attackAngle);

        // 绘制抓取范围（扇形）
        Gizmos.color = Color.yellow;
        Vector3 grabForward = rootBone != null ? rootBone.forward : transform.forward;
        DrawSectorGizmo(centerPos, grabForward, grabRange, grabAngle);

        // 绘制移动方向
        if (Application.isPlaying && inputVector.magnitude > 0.1f)
        {
            Gizmos.color = Color.blue;
            Vector3 moveDir = new Vector3(inputVector.x, 0, inputVector.y).normalized;
            Gizmos.DrawLine(centerPos, centerPos + moveDir * 2f);
        }

        // 绘制抓取连接线
        if (Application.isPlaying && isGrabbing && grabbedObject != null)
        {
            // 使用实际的抓取骨骼位置
            Vector3 grabStartPos = grabbingBone != null ? grabbingBone.position : centerPos;
            Vector3 grabEndPos = grabbedObject.transform.position;
            
            // 绘制连接线（橙色加粗）
            Gizmos.color = grabLineColor;
            Gizmos.DrawLine(grabStartPos, grabEndPos);
            
            // 在连接点绘制小球
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(grabStartPos, 0.08f);
            Gizmos.DrawWireSphere(grabEndPos, 0.08f);
            
            #if UNITY_EDITOR
            // 在连接线中点显示抓取状态标签
            Vector3 midPoint = (grabStartPos + grabEndPos) / 2f;
            UnityEditor.Handles.Label(midPoint, $"🤏 抓取中\n{grabbingBone?.name ?? "Unknown"} → {grabbedObject.name}");
            #endif
        }

        #if UNITY_EDITOR
        UnityEditor.Handles.Label(centerPos + Vector3.up * 2f, 
            $"🐾 Animal Controller\n玩家: {playerType}\nLayer: {GetPlayerLayerName()}\n速度: {(IsMoving ? "移动中" : "静止")}\n地面: {(IsGrounded ? "是" : "否")}\n攻击: {(IsAttacking ? "是" : "否")}\n抓取: {(IsGrabbing ? "是" : "否")}\nRoot骨骼: {(rootBone != null ? rootBone.name : "未找到")}");
        #endif
    }
}