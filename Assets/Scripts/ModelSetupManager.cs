using UnityEngine;
using System.Linq;

/// <summary>
/// Manages setup of generated models in the scene
/// Adds AllInOneAnimalController and assigns appropriate PlayerType
/// </summary>
public class ModelSetupManager : MonoBehaviour
{
    /// <summary>
    /// Setup a model GameObject in the scene
    /// Adds AllInOneAnimalController component to DummyRoot and assigns PlayerType
    /// Overload without targetPlayerType for backwards compatibility
    /// </summary>
    /// <param name="modelGameObject">The imported model GameObject</param>
    /// <returns>The configured AllInOneAnimalController component</returns>
    public AllInOneAnimalController SetupModelInScene(GameObject modelGameObject)
    {
        // Auto-assign player type based on existing players
        bool player1Exists = FindPlayer1InScene();
        PlayerType autoType = player1Exists ? PlayerType.Player2 : PlayerType.Player1;
        
        return SetupModelInScene(modelGameObject, autoType);
    }
    
    /// <summary>
    /// Setup a model GameObject in the scene with specified PlayerType
    /// Replaces existing player of the specified type if present
    /// </summary>
    /// <param name="modelGameObject">The imported model GameObject</param>
    /// <param name="targetPlayerType">The player type to assign (Player1 or Player2)</param>
    /// <returns>The configured AllInOneAnimalController component</returns>
    public AllInOneAnimalController SetupModelInScene(GameObject modelGameObject, PlayerType targetPlayerType, string prompt = "")
    {
        if (modelGameObject == null)
        {
            Debug.LogError("[ModelSetup] Model GameObject is null!");
            return null;
        }
        
        Debug.Log($"[ModelSetup] Setting up model: {modelGameObject.name} as {targetPlayerType}");
        
        // 在替换玩家之前保存等级
        int previousLevel = 0; // 默认0（表示没有之前的玩家）
        bool hasExistingPlayer = false;
        AllInOneAnimalController[] existingControllers = FindObjectsOfType<AllInOneAnimalController>();
        foreach (var existingController in existingControllers)
        {
            if (existingController.PlayerTypeValue == targetPlayerType)
            {
                previousLevel = existingController.GetCurrentLevel();
                hasExistingPlayer = true;
                Debug.Log($"[ModelSetup] {targetPlayerType} 之前等级: {previousLevel}");
                break;
            }
        }
        
        // Replace existing player of this type
        ReplaceExistingPlayer(targetPlayerType);
        
        // Position the model at initial spawn position (always at origin, regardless of replacement)
        modelGameObject.transform.position = new Vector3(0, 1, 0);
        modelGameObject.transform.rotation = Quaternion.identity;
        
        // Find DummyRoot child
        Transform dummyRoot = FindDummyRoot(modelGameObject.transform);
        
        if (dummyRoot == null)
        {
            Debug.LogError($"[ModelSetup] Could not find DummyRoot in model {modelGameObject.name}!");
            return null;
        }
        
        Debug.Log($"[ModelSetup] Found DummyRoot: {dummyRoot.name}");
        
        // Add required components to DummyRoot if not present
        GameObject dummyRootObj = dummyRoot.gameObject;
        
        if (!dummyRootObj.GetComponent<Rigidbody>())
        {
            dummyRootObj.AddComponent<Rigidbody>();
        }
        
        if (!dummyRootObj.GetComponent<Animator>())
        {
            dummyRootObj.AddComponent<Animator>();
        }
        
        // Add AllInOneAnimalController component to DummyRoot
        AllInOneAnimalController controller = dummyRootObj.GetComponent<AllInOneAnimalController>();
        if (controller == null)
        {
            controller = dummyRootObj.AddComponent<AllInOneAnimalController>();
        }
        
        // Set PlayerType to the specified type
        if (targetPlayerType == PlayerType.Player1)
        {
            controller.SetPlayer1();
            Debug.Log("[ModelSetup] ✅ Set as Player1");
        }
        else
        {
            controller.SetPlayer2();
            Debug.Log("[ModelSetup] ✅ Set as Player2");
        }
        
        // Add mass display UI
        MassDisplayUI massUI = dummyRootObj.AddComponent<MassDisplayUI>();
        massUI.Initialize(controller);
        Debug.Log("[ModelSetup] ✅ Added MassDisplayUI");
        
        // 设置等级：根据输入的字符数量计算等级
        // 每个字符升1级，初始模型为1级
        int levelIncrease = 0;
        if (!string.IsNullOrEmpty(prompt))
        {
            // 计算prompt中字母字符的数量（每个字符升1级）
            foreach (char c in prompt)
            {
                if (char.IsLetter(c))
                {
                    levelIncrease++;
                }
            }
        }
        
        // 如果有之前的玩家，继承之前的等级 + 输入的字符数量
        // 如果没有之前的玩家（初始模型），设置为1级 + 输入的字符数量
        int levelToSet = hasExistingPlayer ? previousLevel + levelIncrease : 1 + levelIncrease;
        
        // 确保初始模型至少是1级
        if (levelToSet < 1)
        {
            levelToSet = 1;
        }
        
        Debug.Log($"[ModelSetup] {targetPlayerType} 等级计算: 之前等级={previousLevel}, 输入字符数={levelIncrease}, 最终等级={levelToSet}");
        
        // 强制设置等级（多次调用确保设置成功）
        controller.SetLevel(levelToSet);
        
        // 等待一帧，确保Unity的Start()方法执行完毕（如果有的话）
        // 然后再次确认等级设置
        System.Collections.IEnumerator VerifyLevelCoroutine()
        {
            yield return null; // 等待一帧
            int actualLevel = controller.GetCurrentLevel();
            if (actualLevel != levelToSet)
            {
                Debug.LogWarning($"[ModelSetup] ⚠️ 等级验证失败！期望: {levelToSet}, 实际: {actualLevel}，重新设置");
                controller.SetLevel(levelToSet);
                actualLevel = controller.GetCurrentLevel();
                if (actualLevel != levelToSet)
                {
                    Debug.LogError($"[ModelSetup] ❌ 等级设置失败！期望: {levelToSet}, 实际: {actualLevel}");
                }
            }
            
            if (hasExistingPlayer)
            {
                Debug.Log($"[ModelSetup] ✅ {targetPlayerType} 等级设置为: {levelToSet} (之前等级 {previousLevel} + 输入字符数 {levelIncrease}), 最终验证: {actualLevel}");
            }
            else
            {
                Debug.Log($"[ModelSetup] ✅ {targetPlayerType} 等级设置为: {levelToSet} (初始模型 1 + 输入字符数 {levelIncrease}), 最终验证: {actualLevel}");
            }
        }
        
        // 立即验证一次
        int immediateLevel = controller.GetCurrentLevel();
        if (immediateLevel != levelToSet)
        {
            Debug.LogWarning($"[ModelSetup] ⚠️ 立即验证失败！期望: {levelToSet}, 实际: {immediateLevel}");
            controller.SetLevel(levelToSet);
        }
        
        if (hasExistingPlayer)
        {
            Debug.Log($"[ModelSetup] ✅ {targetPlayerType} 等级设置为: {levelToSet} (之前等级 {previousLevel} + 输入字符数 {levelIncrease}), 立即验证: {controller.GetCurrentLevel()}");
        }
        else
        {
            Debug.Log($"[ModelSetup] ✅ {targetPlayerType} 等级设置为: {levelToSet} (初始模型 1 + 输入字符数 {levelIncrease}), 立即验证: {controller.GetCurrentLevel()}");
        }
        
        // 启动协程进行延迟验证（如果需要）
        MonoBehaviour mb = controller as MonoBehaviour;
        if (mb != null)
        {
            mb.StartCoroutine(VerifyLevelCoroutine());
        }
        
        // 不要自动恢复游戏，等待统一开始按钮
        // NotifyArenaResume(); // Removed - wait for start button
        
        return controller;
    }
    
    /// <summary>
    /// Find and destroy existing player of the specified type
    /// </summary>
    private void ReplaceExistingPlayer(PlayerType targetType)
    {
        AllInOneAnimalController[] existingControllers = FindObjectsOfType<AllInOneAnimalController>();
        
        bool wasReplacedPlayerDefeated = false;
        int previousLevel = 1; // 保存被替换玩家的等级
        
        foreach (var controller in existingControllers)
        {
            if (controller.PlayerTypeValue == targetType)
            {
                Debug.Log($"[ModelSetup] 🔄 Replacing existing {targetType}");
                
                // 记录被替换的玩家是否被击败和等级（在销毁之前）
                wasReplacedPlayerDefeated = controller.IsDefeated;
                previousLevel = controller.GetCurrentLevel();
                
                // Clean up defeat UI from canvas (if exists)
                CleanupDefeatUIForPlayer(targetType);
                
                // Destroy UI components first (they have their own cleanup logic)
                MassDisplayUI massUI = controller.GetComponent<MassDisplayUI>();
                if (massUI != null)
                {
                    Destroy(massUI);
                }
                
                DefeatUI defeatUI = controller.GetComponent<DefeatUI>();
                if (defeatUI != null)
                {
                    Destroy(defeatUI);
                }
                
                // Destroy the entire model GameObject (root of the FBX)
                GameObject rootObject = controller.transform.root.gameObject;
                Destroy(rootObject);
                
                Debug.Log($"[ModelSetup] ✅ Replaced {targetType}, 之前等级: {previousLevel}");
                break;
            }
        }
        
        // 处理状态重置逻辑（传递之前的等级信息）
        HandlePlayerStateReset(targetType, wasReplacedPlayerDefeated);
    }
    
    /// <summary>
    /// 处理玩家状态重置逻辑
    /// </summary>
    private void HandlePlayerStateReset(PlayerType replacedType, bool wasReplacedDefeated)
    {
        AllInOneAnimalController[] allControllers = FindObjectsOfType<AllInOneAnimalController>();
        
        foreach (var controller in allControllers)
        {
            if (controller == null) continue;
            
            PlayerType otherType = controller.PlayerTypeValue;
            
            // 如果被替换的是被击败的玩家，重置另一个玩家的质量
            if (wasReplacedDefeated && otherType != replacedType)
            {
                Debug.Log($"[ModelSetup] 🔄 失败者重新生成，重置 {otherType} 的质量");
                controller.ResetMass();
            }
            // 如果被替换的是未被击败的玩家（胜者），恢复被击败玩家的状态
            else if (!wasReplacedDefeated && otherType != replacedType && controller.IsDefeated)
            {
                Debug.Log($"[ModelSetup] 🔄 胜者重新生成，恢复 {otherType} 的状态");
                controller.RestoreFromDefeat();
            }
        }
    }
    
    /// <summary>
    /// Notify arena system to resume game (deprecated - use GameStateManager instead)
    /// </summary>
    private void NotifyArenaResume()
    {
        // This method is kept for backwards compatibility but should not be called
        // Game flow is now managed by GameStateManager
        Debug.LogWarning("[ModelSetup] NotifyArenaResume() is deprecated. Use GameStateManager instead.");
    }
    
    /// <summary>
    /// Remove defeat UI elements from canvas for specified player
    /// </summary>
    private void CleanupDefeatUIForPlayer(PlayerType targetType)
    {
        // Find all TextMeshProUGUI in scene
        TMPro.TextMeshProUGUI[] allTexts = FindObjectsOfType<TMPro.TextMeshProUGUI>();
        foreach (var text in allTexts)
        {
            if (text.name == $"DefeatText_{targetType}")
            {
                Debug.Log($"[ModelSetup] 🧹 Cleaning up defeat UI for {targetType}");
                Destroy(text.gameObject);
            }
        }
    }
    
    /// <summary>
    /// Find DummyRoot in the model hierarchy
    /// </summary>
    private Transform FindDummyRoot(Transform root)
    {
        // First check if root itself is DummyRoot
        if (root.name.Contains("DummyRoot"))
        {
            return root;
        }
        
        // Search in direct children
        foreach (Transform child in root)
        {
            if (child.name.Contains("DummyRoot"))
            {
                return child;
            }
        }
        
        // Search recursively in all descendants
        foreach (Transform child in root)
        {
            Transform found = FindDummyRoot(child);
            if (found != null)
            {
                return found;
            }
        }
        
        return null;
    }
    
    /// <summary>
    /// Check if a Player1 controller already exists in the scene
    /// </summary>
    private bool FindPlayer1InScene()
    {
        AllInOneAnimalController[] controllers = FindObjectsOfType<AllInOneAnimalController>();
        return controllers.Any(c => c.PlayerTypeValue == PlayerType.Player1);
    }
    
    /// <summary>
    /// Setup texture materials for the model
    /// </summary>
    public void SetupModelMaterials(GameObject modelGameObject, Texture2D[] textures)
    {
        if (modelGameObject == null || textures == null || textures.Length == 0)
        {
            return;
        }
        
        Debug.Log($"[ModelSetup] Applying {textures.Length} textures to model");
        
        // Get all renderers in the model
        Renderer[] renderers = modelGameObject.GetComponentsInChildren<Renderer>();
        
        foreach (Renderer renderer in renderers)
        {
            if (renderer.material != null && textures.Length > 0)
            {
                // Apply the first texture to the material
                renderer.material.mainTexture = textures[0];
                
                // If the material doesn't have a shader set, use Standard shader
                if (renderer.material.shader.name == "Hidden/InternalErrorShader")
                {
                    renderer.material.shader = Shader.Find("Standard");
                }
            }
        }
    }
}

