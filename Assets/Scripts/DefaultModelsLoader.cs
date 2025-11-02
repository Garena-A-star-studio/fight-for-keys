using System.Collections;
using UnityEngine;

/// <summary>
/// 在游戏开始时自动加载默认的P1和P2模型
/// </summary>
public class DefaultModelsLoader : MonoBehaviour
{
    [Header("Default Model Paths")]
    [Tooltip("P1默认模型FBX路径（相对于StreamingAssets或Assets文件夹）")]
    public string defaultP1Path = "animals/default_P1/model.fbx";
    
    [Tooltip("P2默认模型FBX路径（相对于StreamingAssets或Assets文件夹）")]
    public string defaultP2Path = "animals/default_P2/model.fbx";
    
    [Header("Auto Load Settings")]
    [Tooltip("游戏启动时自动加载默认模型")]
    public bool loadOnStart = true;
    
    [Header("References (Auto-found)")]
    private FBXRuntimeImporter fbxImporter;
    private ModelSetupManager modelSetupManager;
    
    private bool isLoading = false;
    
    private void Start()
    {
        // 查找或创建必要的管理器
        FindOrCreateManagers();
        
        if (loadOnStart)
        {
            StartCoroutine(LoadDefaultModels());
        }
    }
    
    private void FindOrCreateManagers()
    {
        // 查找FBXImporter
        fbxImporter = FindObjectOfType<FBXRuntimeImporter>();
        if (fbxImporter == null)
        {
            GameObject managerObj = GameObject.Find("GeneratorManagers");
            if (managerObj == null)
            {
                managerObj = new GameObject("GeneratorManagers");
            }
            fbxImporter = managerObj.AddComponent<FBXRuntimeImporter>();
        }
        
        // 查找ModelSetupManager
        modelSetupManager = FindObjectOfType<ModelSetupManager>();
        if (modelSetupManager == null)
        {
            GameObject managerObj = GameObject.Find("GeneratorManagers");
            if (managerObj == null)
            {
                managerObj = new GameObject("GeneratorManagers");
            }
            modelSetupManager = managerObj.AddComponent<ModelSetupManager>();
        }
        
        Debug.Log("[DefaultLoader] Managers initialized");
    }
    
    /// <summary>
    /// 加载默认的P1和P2模型
    /// </summary>
    public IEnumerator LoadDefaultModels()
    {
        if (isLoading)
        {
            Debug.LogWarning("[DefaultLoader] Already loading default models");
            yield break;
        }
        
        isLoading = true;
        Debug.Log("[DefaultLoader] Starting to load default models...");
        
        // 转换为绝对路径
        string p1AbsolutePath = GetAbsolutePath(defaultP1Path);
        string p2AbsolutePath = GetAbsolutePath(defaultP2Path);
        
        // 加载P1
        bool p1Success = false;
        yield return LoadAndSetupModel(
            p1AbsolutePath, 
            PlayerType.Player1,
            success => p1Success = success
        );
        
        if (p1Success)
        {
            Debug.Log("[DefaultLoader] ✅ P1 default model loaded successfully");
        }
        else
        {
            Debug.LogWarning("[DefaultLoader] ⚠️ Failed to load P1 default model");
        }
        
        // 等待一帧，避免同时加载造成问题
        yield return new WaitForSeconds(0.5f);
        
        // 加载P2
        bool p2Success = false;
        yield return LoadAndSetupModel(
            p2AbsolutePath,
            PlayerType.Player2,
            success => p2Success = success
        );
        
        if (p2Success)
        {
            Debug.Log("[DefaultLoader] ✅ P2 default model loaded successfully");
        }
        else
        {
            Debug.LogWarning("[DefaultLoader] ⚠️ Failed to load P2 default model");
        }
        
        isLoading = false;
        
        if (p1Success && p2Success)
        {
            Debug.Log("[DefaultLoader] ✅ All default models loaded! Ready to play.");
            
            // 通知GameStateManager默认模型已加载完成
            // 但不自动开始游戏，等待IntroMenu完成后用户点击"开始游戏"按钮
            GameStateManager gameStateManager = GameStateManager.Instance;
            if (gameStateManager != null)
            {
                // 标记两个玩家都准备好了
                gameStateManager.OnModelGenerated(PlayerType.Player1);
                gameStateManager.OnModelGenerated(PlayerType.Player2);
                
                // 不自动开始游戏，等待用户点击"开始游戏"按钮
                // 游戏状态会在IntroMenu完成后自动进入ReadyToStart状态
            }
        }
        else
        {
            Debug.LogWarning("[DefaultLoader] ⚠️ Some default models failed to load. Game may not work correctly.");
        }
    }
    
    /// <summary>
    /// 加载单个模型并设置组件
    /// </summary>
    private IEnumerator LoadAndSetupModel(string fbxPath, PlayerType playerType, System.Action<bool> onComplete)
    {
        string playerLabel = playerType == PlayerType.Player1 ? "P1" : "P2";
        Debug.Log($"[DefaultLoader] Loading {playerLabel} from: {fbxPath}");
        
        // 检查文件是否存在
        if (!System.IO.File.Exists(fbxPath))
        {
            Debug.LogError($"[DefaultLoader] ❌ Default model not found: {fbxPath}");
            onComplete?.Invoke(false);
            yield break;
        }
        
        GameObject loadedModel = null;
        bool loadSuccess = false;
        
        // 使用FBXImporter加载模型
        yield return fbxImporter.LoadFBXFromFile(
            fbxPath,
            onComplete: (model) =>
            {
                loadedModel = model;
                loadSuccess = true;
            },
            onError: (error) =>
            {
                Debug.LogError($"[DefaultLoader] ❌ Failed to load {playerLabel}: {error}");
                loadSuccess = false;
            }
        );
        
        if (!loadSuccess || loadedModel == null)
        {
            onComplete?.Invoke(false);
            yield break;
        }
        
        // 设置模型名称
        loadedModel.name = $"DefaultModel_{playerLabel}";
        
        // 使用ModelSetupManager设置组件
        AllInOneAnimalController controller = modelSetupManager.SetupModelInScene(loadedModel, playerType);
        
        if (controller != null)
        {
            Debug.Log($"[DefaultLoader] ✅ {playerLabel} setup complete!");
            onComplete?.Invoke(true);
        }
        else
        {
            Debug.LogError($"[DefaultLoader] ❌ Failed to setup {playerLabel}");
            onComplete?.Invoke(false);
        }
    }
    
    /// <summary>
    /// 转换为绝对路径（支持Editor和Build模式）
    /// </summary>
    private string GetAbsolutePath(string relativePath)
    {
        // 如果已经是绝对路径，直接返回
        if (System.IO.Path.IsPathRooted(relativePath))
        {
            return relativePath;
        }
        
        // 移除开头的斜杠或反斜杠
        relativePath = relativePath.TrimStart('/', '\\');
        
#if UNITY_EDITOR
        // Editor模式：优先检查Assets路径，如果不存在则检查StreamingAssets
        string assetsPath = relativePath;
        if (!assetsPath.StartsWith("Assets/") && !assetsPath.StartsWith("Assets\\"))
        {
            assetsPath = "Assets/" + relativePath;
        }
        
        string fullAssetsPath = System.IO.Path.Combine(Application.dataPath, relativePath);
        if (System.IO.File.Exists(fullAssetsPath))
        {
            return fullAssetsPath;
        }
        
        // 如果Assets路径不存在，尝试StreamingAssets
        string streamingPath = System.IO.Path.Combine(Application.streamingAssetsPath, relativePath);
        if (System.IO.File.Exists(streamingPath))
        {
            return streamingPath;
        }
        
        // 默认返回Assets路径（即使文件不存在，让后续错误处理）
        return fullAssetsPath;
#else
        // Build模式：使用StreamingAssets文件夹
        return System.IO.Path.Combine(Application.streamingAssetsPath, relativePath);
#endif
    }
    
    /// <summary>
    /// 公开方法：手动触发加载
    /// </summary>
    public void LoadDefaultModelsManually()
    {
        if (!isLoading)
        {
            StartCoroutine(LoadDefaultModels());
        }
    }
}

