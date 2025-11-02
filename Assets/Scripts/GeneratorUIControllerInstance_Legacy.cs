using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Controls a single AI Generator UI instance for one player (P1 or P2)
/// Uses legacy UI.Text and InputField for full Chinese character support
/// Can work independently to support parallel generation
/// </summary>
public class GeneratorUIControllerInstance_Legacy : MonoBehaviour
{
    [Header("Player Assignment")]
    [SerializeField] private PlayerType playerType = PlayerType.Player1;
    
    /// <summary>
    /// 获取玩家类型
    /// </summary>
    public PlayerType PlayerTypeValue => playerType;
    
    [Header("UI References")]
    [SerializeField] private InputField promptInput;
    [SerializeField] private Button generateButton;
    [SerializeField] private Text statusText;
    private Text availableKeysText; // 显示可用字母的文本（动态创建）
    private Canvas availableKeysCanvas; // 独立的Canvas用于显示可用字母
    
    [Header("Manager References (Auto-found)")]
    private NuwaAPIManager apiManager;
    private FBXRuntimeImporter fbxImporter;
    private ModelSetupManager modelSetupManager;
    private PlayerKeyManager keyManager;
    
    private bool isGenerating = false;
    private float lastUpdateTime = 0f;
    private const float UPDATE_INTERVAL = 0.5f; // 每0.5秒更新一次
    
    private void Awake()
    {
        // 确保playerType已设置（如果通过Inspector设置）
        // 创建独立的Canvas用于显示可用字母（延迟到Start，确保playerType已设置）
    }
    
    private void Start()
    {
        // 创建独立的Canvas用于显示可用字母
        CreateAvailableKeysCanvas();
        
        // Setup button listener when game starts
        if (generateButton != null)
        {
            generateButton.onClick.RemoveAllListeners(); // Clear any existing listeners
            generateButton.onClick.AddListener(OnGenerateButtonClicked);
        }
        
        // Find or create managers (shared across instances)
        FindOrCreateManagers();
        
        // Create available keys display
        CreateAvailableKeysDisplay();
        
        // Setup input validation
        if (promptInput != null)
        {
            promptInput.onValueChanged.AddListener(OnInputValueChanged);
        }
        
        string playerLabel = playerType == PlayerType.Player1 ? "P1" : "P2";
        UpdateStatusText($"{playerLabel} 准备就绪");
        UpdateAvailableKeysDisplay();
        
        Debug.Log($"[Generator{playerLabel}] Initialized in Play mode (Legacy UI with Chinese support)");
    }
    
    private void OnEnable()
    {
        // 确保UI显示存在
        EnsureAvailableKeysDisplay();
    }
    
    private void Update()
    {
        // 定期更新可用字母显示（无论游戏状态如何）
        if (Time.time - lastUpdateTime >= UPDATE_INTERVAL)
        {
            EnsureAvailableKeysDisplay();
            UpdateAvailableKeysDisplay();
            lastUpdateTime = Time.time;
        }
    }
    
    /// <summary>
    /// Initialize this generator instance for a specific player (for manual setup)
    /// </summary>
    public void Initialize(PlayerType type, InputField input, Button button, Text status)
    {
        playerType = type;
        promptInput = input;
        generateButton = button;
        statusText = status;
        
        // 创建独立的Canvas用于显示可用字母
        CreateAvailableKeysCanvas();
        
        // Setup button listener
        if (generateButton != null)
        {
            generateButton.onClick.RemoveAllListeners();
            generateButton.onClick.AddListener(OnGenerateButtonClicked);
        }
        
        // Find or create managers (shared across instances)
        FindOrCreateManagers();
        
        // Create available keys display
        CreateAvailableKeysDisplay();
        
        // Setup input validation
        if (promptInput != null)
        {
            promptInput.onValueChanged.AddListener(OnInputValueChanged);
        }
        
        string playerLabel = playerType == PlayerType.Player1 ? "P1" : "P2";
        UpdateStatusText($"{playerLabel} 准备就绪");
        UpdateAvailableKeysDisplay();
        
        Debug.Log($"[Generator{playerLabel}] Initialized manually (Legacy UI with Chinese support)");
    }
    
    private void FindOrCreateManagers()
    {
        // Try to find existing managers first
        apiManager = FindObjectOfType<NuwaAPIManager>();
        fbxImporter = FindObjectOfType<FBXRuntimeImporter>();
        modelSetupManager = FindObjectOfType<ModelSetupManager>();
        keyManager = PlayerKeyManager.Instance;
        
        // Create if not found (attach to a shared manager object)
        if (apiManager == null)
        {
            GameObject managerObj = GameObject.Find("GeneratorManagers");
            if (managerObj == null)
            {
                managerObj = new GameObject("GeneratorManagers");
            }
            apiManager = managerObj.GetComponent<NuwaAPIManager>();
            if (apiManager == null)
            {
                apiManager = managerObj.AddComponent<NuwaAPIManager>();
            }
        }
        
        if (fbxImporter == null)
        {
            GameObject managerObj = GameObject.Find("GeneratorManagers");
            if (managerObj == null)
            {
                managerObj = new GameObject("GeneratorManagers");
            }
            fbxImporter = managerObj.GetComponent<FBXRuntimeImporter>();
            if (fbxImporter == null)
            {
                fbxImporter = managerObj.AddComponent<FBXRuntimeImporter>();
            }
        }
        
        if (modelSetupManager == null)
        {
            GameObject managerObj = GameObject.Find("GeneratorManagers");
            if (managerObj == null)
            {
                managerObj = new GameObject("GeneratorManagers");
            }
            modelSetupManager = managerObj.GetComponent<ModelSetupManager>();
            if (modelSetupManager == null)
            {
                modelSetupManager = managerObj.AddComponent<ModelSetupManager>();
            }
        }
    }
    
    /// <summary>
    /// 创建独立的Canvas用于显示可用字母
    /// </summary>
    private void CreateAvailableKeysCanvas()
    {
        // 查找或创建独立的Canvas
        GameObject canvasObj = GameObject.Find($"AvailableKeysCanvas_{playerType}");
        if (canvasObj == null)
        {
            canvasObj = new GameObject($"AvailableKeysCanvas_{playerType}");
            availableKeysCanvas = canvasObj.AddComponent<Canvas>();
            availableKeysCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            availableKeysCanvas.sortingOrder = 100; // 设置较高的排序，确保显示在最上层
            
            // 添加CanvasScaler以确保在不同分辨率下正确显示
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            
            // 添加GraphicRaycaster（虽然不需要点击，但Unity推荐添加）
            canvasObj.AddComponent<GraphicRaycaster>();
            
            // 确保Canvas不会被销毁
            DontDestroyOnLoad(canvasObj);
        }
        else
        {
            availableKeysCanvas = canvasObj.GetComponent<Canvas>();
            if (availableKeysCanvas == null)
            {
                availableKeysCanvas = canvasObj.AddComponent<Canvas>();
                availableKeysCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                availableKeysCanvas.sortingOrder = 100;
            }
        }
        
        // 确保Canvas始终启用
        if (availableKeysCanvas != null)
        {
            availableKeysCanvas.gameObject.SetActive(true);
        }
    }
    
    /// <summary>
    /// 创建可用字母显示
    /// </summary>
    private void CreateAvailableKeysDisplay()
    {
        // 确保Canvas存在
        if (availableKeysCanvas == null)
        {
            CreateAvailableKeysCanvas();
        }
        
        if (availableKeysCanvas == null) return;
        
        // 如果已经存在，先销毁
        if (availableKeysText != null && availableKeysText.gameObject != null)
        {
            Destroy(availableKeysText.gameObject);
            availableKeysText = null;
        }
        
        // 创建显示可用字母的Text
        GameObject keysTextObj = new GameObject($"AvailableKeysText_{playerType}");
        keysTextObj.transform.SetParent(availableKeysCanvas.transform, false);
        
        availableKeysText = keysTextObj.AddComponent<Text>();
        availableKeysText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        availableKeysText.fontSize = 20;
        availableKeysText.color = Color.red;
        availableKeysText.supportRichText = false;
        
        RectTransform keysRect = keysTextObj.GetComponent<RectTransform>();
        
        // 根据玩家类型放置在左上角或右上角（质量框下方）
        // P1质量框：左上角，位置(20, -20)，高度50
        // P2质量框：右上角，位置(-20, -20)，高度50
        const float massBoxHeight = 50f; // 质量框高度
        const float spacing = 10f; // 间距
        
        if (playerType == PlayerType.Player1)
        {
            // P1: 左上角，质量框下方
            keysRect.anchorMin = new Vector2(0, 1);
            keysRect.anchorMax = new Vector2(0, 1);
            keysRect.pivot = new Vector2(0, 1);
            keysRect.anchoredPosition = new Vector2(20, -20 - massBoxHeight - spacing); // 质量框下方
        }
        else
        {
            // P2: 右上角，质量框下方
            keysRect.anchorMin = new Vector2(1, 1);
            keysRect.anchorMax = new Vector2(1, 1);
            keysRect.pivot = new Vector2(1, 1);
            keysRect.anchoredPosition = new Vector2(-20, -20 - massBoxHeight - spacing); // 质量框下方
        }
        
        keysRect.sizeDelta = new Vector2(400, 30); // 固定宽度400，高度30（单行）
        
        // 根据玩家类型设置对齐方式
        if (playerType == PlayerType.Player1)
        {
            availableKeysText.alignment = TextAnchor.MiddleLeft; // P1左对齐
        }
        else
        {
            availableKeysText.alignment = TextAnchor.MiddleRight; // P2右对齐
        }
        
        // 立即更新显示
        UpdateAvailableKeysDisplay();
    }
    
    /// <summary>
    /// 更新可用字母显示（根据当前输入显示剩余可用字母）
    /// </summary>
    public void UpdateAvailableKeysDisplay()
    {
        if (availableKeysText == null || keyManager == null) return;
        
        // 获取当前输入文本
        string currentInput = promptInput != null ? promptInput.text : "";
        
        // 获取剩余可用字母（扣除已输入的字母）
        string remainingKeysString = keyManager.GetRemainingKeysString(playerType, currentInput);
        int remainingKeyCount = keyManager.GetRemainingKeyCount(playerType, currentInput);
        
        // 获取全部可用字母（用于显示总数）
        int allKeyCount = keyManager.GetAvailableKeyCount(playerType);
        
        string playerLabel = playerType == PlayerType.Player1 ? "P1" : "P2";
        
        // 如果有输入，显示剩余可用字母；否则显示全部可用字母
        if (!string.IsNullOrEmpty(currentInput))
        {
            availableKeysText.text = $"{playerLabel} 剩余可用 ({remainingKeyCount}/{allKeyCount}): {remainingKeysString}";
        }
        else
        {
            string allKeysString = keyManager.GetAvailableKeysString(playerType);
            availableKeysText.text = $"{playerLabel} 拥有keys ({allKeyCount}): {allKeysString}";
        }
    }
    
    /// <summary>
    /// 输入值改变时的验证
    /// </summary>
    private void OnInputValueChanged(string value)
    {
        if (keyManager == null) return;
        
        // 过滤输入，只保留已获得的字母，且每个字母只能使用一次
        string filtered = keyManager.FilterText(playerType, value);
        
        // 如果过滤后的文本与原始文本不同，更新InputField
        if (filtered != value && promptInput != null)
        {
            // 移除监听器，避免递归调用
            promptInput.onValueChanged.RemoveListener(OnInputValueChanged);
            promptInput.text = filtered;
            // 重新添加监听器
            promptInput.onValueChanged.AddListener(OnInputValueChanged);
            // 使用过滤后的文本更新显示
            value = filtered;
        }
        
        // 实时更新剩余可用字母显示（使用过滤后的文本）
        UpdateAvailableKeysDisplay();
    }
    
    /// <summary>
    /// 清空输入框
    /// </summary>
    public void ClearInput()
    {
        if (promptInput != null)
        {
            promptInput.onValueChanged.RemoveListener(OnInputValueChanged);
            promptInput.text = "";
            promptInput.onValueChanged.AddListener(OnInputValueChanged);
            UpdateAvailableKeysDisplay();
        }
    }
    
    /// <summary>
    /// 确保UI显示存在（如果不存在则重新创建）
    /// </summary>
    public void EnsureAvailableKeysDisplay()
    {
        if (availableKeysText == null || availableKeysText.gameObject == null)
        {
            CreateAvailableKeysDisplay();
        }
        else
        {
            UpdateAvailableKeysDisplay();
        }
    }
    
    /// <summary>
    /// 验证输入的文本是否有效
    /// </summary>
    private bool ValidateInput(string input)
    {
        if (keyManager == null) return true; // 如果没有keyManager，允许所有输入
        
        return keyManager.ValidateText(playerType, input);
    }
    
    /// <summary>
    /// 消耗使用的字母
    /// </summary>
    private void ConsumeUsedKeys(string prompt)
    {
        if (keyManager == null) return;
        
        var consumedKeys = keyManager.ConsumeKeysFromText(playerType, prompt);
        
        if (consumedKeys.Count > 0)
        {
            string playerLabel = playerType == PlayerType.Player1 ? "P1" : "P2";
            Debug.Log($"[Generator{playerLabel}] 消耗字母: {string.Join(", ", consumedKeys)}");
        }
    }
    
    private void OnGenerateButtonClicked()
    {
        string playerLabel = playerType == PlayerType.Player1 ? "P1" : "P2";
        Debug.Log($"[Generator{playerLabel}] Button clicked!");
        
        if (isGenerating)
        {
            UpdateStatusText($"{playerLabel} 正在生成中...");
            return;
        }
        
        string prompt = promptInput?.text?.Trim();
        
        if (string.IsNullOrEmpty(prompt))
        {
            UpdateStatusText($"{playerLabel} 错误: 请输入描述!");
            return;
        }
        
        // 验证输入是否只包含已获得的字母
        if (!ValidateInput(prompt))
        {
            UpdateStatusText($"{playerLabel} 错误: 只能使用已获得的字母!");
            return;
        }
        
        // 检查是否有可用字母
        if (keyManager != null && keyManager.GetAvailableKeyCount(playerType) == 0)
        {
            UpdateStatusText($"{playerLabel} 错误: 没有可用字母!");
            return;
        }
        
        StartCoroutine(GenerateModelPipeline(prompt));
    }
    
    /// <summary>
    /// Full pipeline: Prompt -> Image -> Model -> Import -> Setup
    /// </summary>
    private IEnumerator GenerateModelPipeline(string prompt)
    {
        isGenerating = true;
        SetButtonEnabled(false);
        
        string playerLabel = playerType == PlayerType.Player1 ? "P1" : "P2";
        string imagePath = null;
        string modelPath = null;
        
        // Step 1: Generate Image
        UpdateStatusText($"{playerLabel} 1/4: 生成图片中...");
        
        bool imageSuccess = false;
        yield return apiManager.GenerateImage(
            prompt,
            onSuccess: (path) =>
            {
                imagePath = path;
                imageSuccess = true;
            },
            onError: (error) =>
            {
                UpdateStatusText($"{playerLabel} ❌ 图片生成失败: {error}");
            }
        );
        
        if (!imageSuccess || string.IsNullOrEmpty(imagePath))
        {
            isGenerating = false;
            SetButtonEnabled(true);
            yield break;
        }
        
        UpdateStatusText($"{playerLabel} ✅ 1/4: 图片完成!");
        yield return new WaitForSeconds(0.5f);
        
        // Step 2: Generate 3D Model
        UpdateStatusText($"{playerLabel} 2/4: 生成3D模型中...");
        
        bool modelSuccess = false;
        yield return apiManager.GenerateModel(
            imagePath,
            onSuccess: (path) =>
            {
                modelPath = path;
                modelSuccess = true;
            },
            onError: (error) =>
            {
                UpdateStatusText($"{playerLabel} ❌ 模型生成失败: {error}");
            }
        );
        
        if (!modelSuccess || string.IsNullOrEmpty(modelPath))
        {
            isGenerating = false;
            SetButtonEnabled(true);
            yield break;
        }
        
        UpdateStatusText($"{playerLabel} ✅ 2/4: 模型完成!");
        yield return new WaitForSeconds(0.5f);
        
        // Step 3: Import FBX at Runtime
        UpdateStatusText($"{playerLabel} 3/4: 导入FBX中...");
        
        GameObject importedModel = null;
        bool importSuccess = false;
        
        yield return fbxImporter.LoadFBXFromFile(
            modelPath,
            onComplete: (model) =>
            {
                importedModel = model;
                importSuccess = true;
            },
            onError: (error) =>
            {
                UpdateStatusText($"{playerLabel} ❌ 导入失败: {error}");
            }
        );
        
        if (!importSuccess || importedModel == null)
        {
            isGenerating = false;
            SetButtonEnabled(true);
            yield break;
        }
        
        UpdateStatusText($"{playerLabel} ✅ 3/4: 导入完成!");
        yield return new WaitForSeconds(0.5f);
        
        // Step 4: Setup in Scene (with player type specified and prompt for level calculation)
        UpdateStatusText($"{playerLabel} 4/4: 场景设置中...");
        
        AllInOneAnimalController controller = modelSetupManager.SetupModelInScene(importedModel, playerType, prompt);
        
        if (controller != null)
        {
            // 消耗使用的字母
            ConsumeUsedKeys(prompt);
            
            // 注意：等级已经在ModelSetupManager.SetupModelInScene中设置了
            // 等级 = 之前等级 + 输入字符数量（每个字符升1级）
            
            // 更新可用字母显示
            UpdateAvailableKeysDisplay();
            
            // 通知GameStateManager模型已生成
            GameStateManager.Instance?.OnModelGenerated(playerType);
            
            int currentLevel = controller.GetCurrentLevel();
            UpdateStatusText($"{playerLabel} ✅ 完成! 等级 {currentLevel}, 准备就绪。");
        }
        else
        {
            UpdateStatusText($"{playerLabel} ❌ 设置失败");
        }
        
        isGenerating = false;
        SetButtonEnabled(true);
    }
    
    private void UpdateStatusText(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
        
        string playerLabel = playerType == PlayerType.Player1 ? "P1" : "P2";
        Debug.Log($"[Generator{playerLabel}] {message}");
    }
    
    private void SetButtonEnabled(bool enabled)
    {
        if (generateButton != null)
        {
            generateButton.interactable = enabled;
        }
    }
    
    /// <summary>
    /// Public method to trigger generation from other scripts
    /// </summary>
    public void GenerateFromPrompt(string prompt)
    {
        if (promptInput != null)
        {
            promptInput.text = prompt;
        }
        OnGenerateButtonClicked();
    }
}

