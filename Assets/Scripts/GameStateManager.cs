using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 游戏状态枚举
/// </summary>
public enum GameState
{
    Playing,        // 游戏中
    Settlement,     // 结算状态（选择KEY）
    Generation,     // 生成状态（可以生成模型）
    ReadyToStart    // 准备开始（等待开始按钮）
}

/// <summary>
/// 游戏状态管理器
/// 管理游戏流程：Playing -> Settlement -> Generation -> ReadyToStart -> Playing
/// </summary>
public class GameStateManager : MonoBehaviour
{
    private static GameStateManager instance;
    public static GameStateManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<GameStateManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("GameStateManager");
                    instance = go.AddComponent<GameStateManager>();
                }
            }
            return instance;
        }
    }

    [Header("Debug")]
    [SerializeField] private bool debugMode = true;

    private GameState currentState = GameState.ReadyToStart; // 初始状态，会在Start()中根据IntroMenu情况调整
    
    // 跟踪每个玩家的状态
    private Dictionary<PlayerType, bool> keySelectionComplete = new Dictionary<PlayerType, bool>();
    private Dictionary<PlayerType, bool> modelReady = new Dictionary<PlayerType, bool>();
    
    // 保存当前回合的胜者和败者
    private PlayerType currentWinner = PlayerType.Player1;
    private PlayerType currentLoser = PlayerType.Player2;
    
    private ArenaShrinkingCircle arena;
    private KeySelectionUI keySelectionUI;
    private StartGameButton startGameButton;
    private KeyDropManager keyDropManager;
    private IntroMenuUI introMenuUI;
    private bool isIntroMenuShowing = false; // 标记IntroMenu是否正在显示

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

        // 初始化玩家状态
        keySelectionComplete[PlayerType.Player1] = false;
        keySelectionComplete[PlayerType.Player2] = false;
        modelReady[PlayerType.Player1] = false;
        modelReady[PlayerType.Player2] = false;
    }

    private void Start()
    {
        // 查找或创建必要的组件
        arena = FindObjectOfType<ArenaShrinkingCircle>();
        if (arena == null)
        {
            Debug.LogWarning("[GameStateManager] ArenaShrinkingCircle not found!");
        }
        else
        {
            // 确保Arena初始状态不是Playing（等待IntroMenu完成）
            arena.SetGameState(GameState.ReadyToStart);
        }

        keySelectionUI = FindObjectOfType<KeySelectionUI>();
        if (keySelectionUI == null)
        {
            GameObject keyUI = new GameObject("KeySelectionUI");
            keySelectionUI = keyUI.AddComponent<KeySelectionUI>();
        }

        startGameButton = FindObjectOfType<StartGameButton>();
        if (startGameButton == null)
        {
            GameObject buttonObj = new GameObject("StartGameButton");
            startGameButton = buttonObj.AddComponent<StartGameButton>();
        }

        keyDropManager = FindObjectOfType<KeyDropManager>();
        if (keyDropManager == null)
        {
            GameObject keyDropObj = new GameObject("KeyDropManager");
            keyDropManager = keyDropObj.AddComponent<KeyDropManager>();
        }

        // 查找IntroMenuUI（包括未激活的对象）
        introMenuUI = FindObjectOfType<IntroMenuUI>(true); // true表示查找未激活的对象
        if (introMenuUI == null)
        {
            if (debugMode)
            {
                Debug.LogWarning("[GameStateManager] IntroMenuUI未找到，直接进入ReadyToStart状态");
            }
            SetState(GameState.ReadyToStart);
            return;
        }

        // 初始状态：不设置任何状态，等待IntroMenu完成
        // 在IntroMenu显示期间，游戏状态保持在ReadyToStart（但不执行游戏逻辑）
        // 使用协程延迟一帧调用，确保IntroMenuUI的Start()已经执行完成
        StartCoroutine(ShowIntroMenuDelayed());
    }

    /// <summary>
    /// 延迟显示介绍菜单（确保IntroMenuUI的Start()已完成）
    /// </summary>
    private System.Collections.IEnumerator ShowIntroMenuDelayed()
    {
        yield return null; // 等待一帧，确保所有Start()方法都执行完成
        if (introMenuUI != null)
        {
            if (debugMode)
            {
                Debug.Log("[GameStateManager] 显示介绍菜单");
            }
            isIntroMenuShowing = true; // 标记IntroMenu正在显示
            introMenuUI.Show();
        }
    }

    /// <summary>
    /// 设置游戏状态
    /// </summary>
    private void SetState(GameState newState)
    {
        // 如果IntroMenu正在显示，不允许切换到Playing状态
        if (isIntroMenuShowing && newState == GameState.Playing)
        {
            if (debugMode)
            {
                Debug.LogWarning("[GameStateManager] IntroMenu正在显示，不允许进入Playing状态");
            }
            return;
        }
        
        if (currentState == newState) return;

        GameState oldState = currentState;
        currentState = newState;

        if (debugMode)
        {
            Debug.Log($"[GameStateManager] 状态转换: {oldState} -> {newState}");
        }

        // 通知相关系统状态变化
        if (arena != null)
        {
            arena.SetGameState(newState);
        }
        
        // 通知KeyDropManager状态变化
        if (keyDropManager != null)
        {
            keyDropManager.OnGameStateChanged(newState);
        }

        // 根据状态执行相应操作
        switch (newState)
        {
            case GameState.Playing:
                OnEnterPlaying();
                break;
            case GameState.Settlement:
                OnEnterSettlement();
                break;
            case GameState.Generation:
                OnEnterGeneration();
                break;
            case GameState.ReadyToStart:
                OnEnterReadyToStart();
                break;
        }
    }

    /// <summary>
    /// 玩家被击败时调用
    /// </summary>
    public void OnPlayerDefeated(PlayerType defeatedPlayer)
    {
        // 允许在Playing或ReadyToStart状态时处理击败事件
        // ReadyToStart状态可能是默认模型加载后自动开始的情况
        if (currentState != GameState.Playing && currentState != GameState.ReadyToStart)
        {
            if (debugMode)
            {
                Debug.LogWarning($"[GameStateManager] 忽略击败事件：当前状态为 {currentState}，不是 Playing 或 ReadyToStart");
            }
            return;
        }

        PlayerType winner = defeatedPlayer == PlayerType.Player1 ? PlayerType.Player2 : PlayerType.Player1;

        if (debugMode)
        {
            Debug.Log($"[GameStateManager] {defeatedPlayer} 被击败，{winner} 获胜！当前状态: {currentState}");
        }

        // 不在这里分配KEY，等玩家在KEY选择UI中选择后再分配
        // KEY将通过KeySelectionUI的AddKeyDirectly方法添加

        // 重置状态追踪
        keySelectionComplete[PlayerType.Player1] = false;
        keySelectionComplete[PlayerType.Player2] = false;
        modelReady[PlayerType.Player1] = false;
        modelReady[PlayerType.Player2] = false;
        
        // 保存当前回合的胜者和败者
        currentWinner = DetermineWinner();
        currentLoser = defeatedPlayer;
        
        if (debugMode)
        {
            Debug.Log($"[GameStateManager] 胜者: {currentWinner}, 败者: {currentLoser}");
        }

        // 进入结算状态
        SetState(GameState.Settlement);
    }

    /// <summary>
    /// 玩家完成KEY选择时调用
    /// </summary>
    public void OnKeySelectionComplete(PlayerType player)
    {
        keySelectionComplete[player] = true;

        if (debugMode)
        {
            Debug.Log($"[GameStateManager] {player} 完成KEY选择");
        }

        // 检查是否所有玩家都完成了KEY选择
        if (keySelectionComplete[PlayerType.Player1] && keySelectionComplete[PlayerType.Player2])
        {
            // 两个玩家都选择完成，进入Generation状态
            if (debugMode)
            {
                Debug.Log("[GameStateManager] 所有玩家完成KEY选择，进入Generation状态");
            }
            SetState(GameState.Generation);
        }
        else
        {
            // 如果胜者刚完成选择，显示败者的选择界面
            if (player == currentWinner)
            {
                // 胜者选择完成，显示败者的选择界面（败者选择1个）
                if (keySelectionUI != null && !keySelectionComplete[currentLoser])
                {
                    if (debugMode)
                    {
                        Debug.Log($"[GameStateManager] 胜者完成选择，显示败者 {currentLoser} 的选择界面");
                    }
                    StartCoroutine(ShowLoserSelectionDelayed());
                }
            }
        }
    }
    
    /// <summary>
    /// 延迟显示败者的选择界面
    /// </summary>
    private System.Collections.IEnumerator ShowLoserSelectionDelayed()
    {
        yield return new WaitForSeconds(0.5f);
        if (keySelectionUI != null && !keySelectionComplete[currentLoser])
        {
            keySelectionUI.Show(currentLoser, 1);
        }
    }

    /// <summary>
    /// 玩家完成模型生成时调用（或选择不生成）
    /// </summary>
    public void OnModelGenerated(PlayerType player)
    {
        modelReady[player] = true;

        if (debugMode)
        {
            Debug.Log($"[GameStateManager] {player} 模型准备就绪");
        }

        // 检查是否所有玩家都准备好了
        CheckReadyToStart();
    }

    /// <summary>
    /// 玩家选择不生成模型时调用
    /// </summary>
    public void OnPlayerSkippedGeneration(PlayerType player)
    {
        modelReady[player] = true;

        if (debugMode)
        {
            Debug.Log($"[GameStateManager] {player} 选择跳过生成");
        }

        CheckReadyToStart();
    }

    /// <summary>
    /// 检查是否可以进入ReadyToStart状态
    /// </summary>
    private void CheckReadyToStart()
    {
        // 检查是否所有玩家都存在
        AllInOneAnimalController[] controllers = FindObjectsOfType<AllInOneAnimalController>();
        bool p1Exists = false, p2Exists = false;

        foreach (var controller in controllers)
        {
            if (controller.PlayerTypeValue == PlayerType.Player1) p1Exists = true;
            if (controller.PlayerTypeValue == PlayerType.Player2) p2Exists = true;
        }
        
        // 确保两个玩家都存在
        bool bothPlayersExist = p1Exists && p2Exists;

        // 如果在Generation状态，检查是否所有玩家都准备好了
        if (currentState == GameState.Generation)
        {
            // 如果玩家存在，必须准备好；如果不存在，不需要准备
            bool p1Ready = !p1Exists || modelReady[PlayerType.Player1];
            bool p2Ready = !p2Exists || modelReady[PlayerType.Player2];

            if (bothPlayersExist && p1Ready && p2Ready)
            {
                if (debugMode)
                {
                    Debug.Log("[GameStateManager] 所有玩家准备就绪，进入ReadyToStart状态");
                }
                SetState(GameState.ReadyToStart);
            }
        }
        // 如果在ReadyToStart状态，更新按钮状态
        else if (currentState == GameState.ReadyToStart)
        {
            // 确保按钮显示（防止按钮被意外隐藏）
            if (startGameButton != null)
            {
                // 如果按钮没有显示，重新显示它
                if (!startGameButton.IsShowing())
                {
                    if (debugMode)
                    {
                        Debug.Log("[GameStateManager] CheckReadyToStart: 按钮未显示，重新显示");
                    }
                    startGameButton.Show();
                }
                
                // 更新开始按钮的可用性（两个玩家都存在就可以开始）
                startGameButton.SetInteractable(bothPlayersExist);
                
                if (debugMode)
                {
                    Debug.Log($"[GameStateManager] CheckReadyToStart: 按钮状态 - 显示={startGameButton.IsShowing()}, 可用={bothPlayersExist}, P1存在={p1Exists}, P2存在={p2Exists}");
                }
            }
            else
            {
                if (debugMode)
                {
                    Debug.LogWarning("[GameStateManager] CheckReadyToStart: startGameButton为null！");
                }
            }
        }
    }

    /// <summary>
    /// 开始游戏（由开始按钮调用）
    /// </summary>
    public void StartGame()
    {
        if (currentState != GameState.ReadyToStart) return;

        SetState(GameState.Playing);
    }

    /// <summary>
    /// 进入Playing状态
    /// </summary>
    private void OnEnterPlaying()
    {
        // 重置圈
        if (arena != null)
        {
            arena.ResetCircle();
            arena.SetGameState(GameState.Playing);
        }

        // 重置所有玩家的状态和质量（无论是否重新生成）
        AllInOneAnimalController[] allControllers = FindObjectsOfType<AllInOneAnimalController>();
        foreach (var controller in allControllers)
        {
            if (controller != null)
            {
                controller.ResetAllState();
            }
        }

        // 隐藏开始按钮
        if (startGameButton != null)
        {
            startGameButton.Hide();
        }
    }

    /// <summary>
    /// 进入Settlement状态
    /// </summary>
    private void OnEnterSettlement()
    {
        // 设置arena状态
        if (arena != null)
        {
            arena.SetGameState(GameState.Settlement);
        }
        
        // 清理所有掉落的字母
        if (keyDropManager != null)
        {
            keyDropManager.CleanupAllKeys();
        }
        
        // 显示KEY选择UI
        if (keySelectionUI != null)
        {
            // 先显示胜者的选择界面（胜者选择3个）
            keySelectionUI.Show(currentWinner, 3);
        }
    }

    /// <summary>
    /// 进入Generation状态
    /// </summary>
    private void OnEnterGeneration()
    {
        // 隐藏KEY选择UI
        if (keySelectionUI != null)
        {
            keySelectionUI.Hide();
        }

        // 重置模型准备状态
        modelReady[PlayerType.Player1] = false;
        modelReady[PlayerType.Player2] = false;
        
        // 检查现有玩家：如果玩家存在，标记为已准备好（允许不生成新模型）
        AllInOneAnimalController[] controllers = FindObjectsOfType<AllInOneAnimalController>();
        foreach (var controller in controllers)
        {
            if (controller != null)
            {
                modelReady[controller.PlayerTypeValue] = true; // 玩家存在就算准备好
            }
        }
        
        // 清空所有Generator的输入框
        GeneratorUIControllerInstance_Legacy[] generators = FindObjectsOfType<GeneratorUIControllerInstance_Legacy>();
        foreach (var generator in generators)
        {
            if (generator != null)
            {
                generator.ClearInput();
                // 确保UI显示存在
                generator.EnsureAvailableKeysDisplay();
            }
        }
        
        // 设置arena状态
        if (arena != null)
        {
            arena.SetGameState(GameState.Generation);
        }
        
        // 立即检查是否可以进入ReadyToStart（如果玩家都已存在且不需要生成）
        StartCoroutine(CheckReadyToStartDelayed());
    }

    /// <summary>
    /// 进入ReadyToStart状态
    /// </summary>
    private void OnEnterReadyToStart()
    {
        // 设置arena状态
        if (arena != null)
        {
            arena.SetGameState(GameState.ReadyToStart);
        }
        
        // 确保startGameButton已初始化
        if (startGameButton == null)
        {
            startGameButton = FindObjectOfType<StartGameButton>();
            if (startGameButton == null)
            {
                GameObject buttonObj = new GameObject("StartGameButton");
                startGameButton = buttonObj.AddComponent<StartGameButton>();
            }
        }
        
        // 显示开始按钮（确保按钮显示）
        if (startGameButton != null)
        {
            if (debugMode)
            {
                Debug.Log("[GameStateManager] OnEnterReadyToStart: 显示开始按钮");
            }
            startGameButton.Show();
            
            // 检查是否可以开始游戏（两个玩家都准备好了）
            // 延迟一帧检查，确保所有状态更新完成
            StartCoroutine(CheckReadyToStartDelayed());
        }
        else
        {
            if (debugMode)
            {
                Debug.LogError("[GameStateManager] OnEnterReadyToStart: startGameButton为null！");
            }
        }
    }

    /// <summary>
    /// 延迟检查是否可以开始游戏（确保状态更新完成）
    /// </summary>
    private System.Collections.IEnumerator CheckReadyToStartDelayed()
    {
        yield return null; // 等待一帧
        CheckReadyToStart();
    }

    /// <summary>
    /// 确定胜者（简单实现：找到未击败的玩家）
    /// </summary>
    private PlayerType DetermineWinner()
    {
        AllInOneAnimalController[] controllers = FindObjectsOfType<AllInOneAnimalController>();
        foreach (var controller in controllers)
        {
            if (!controller.IsDefeated)
            {
                return controller.PlayerTypeValue;
            }
        }
        return PlayerType.Player1; // 默认返回Player1
    }

    /// <summary>
    /// 获取当前游戏状态
    /// </summary>
    public GameState GetCurrentState()
    {
        return currentState;
    }

    /// <summary>
    /// 检查是否可以生成模型
    /// </summary>
    public bool CanGenerateModel()
    {
        return currentState == GameState.Generation || currentState == GameState.ReadyToStart;
    }

    /// <summary>
    /// 介绍菜单完成时调用（由IntroMenuUI调用）
    /// </summary>
    public void OnIntroMenuComplete()
    {
        if (debugMode)
        {
            Debug.Log("[GameStateManager] 介绍菜单完成，进入ReadyToStart状态");
        }
        
        // 标记IntroMenu不再显示
        isIntroMenuShowing = false;
        
        // 确保startGameButton已初始化（可能IntroMenu显示时还没有创建）
        if (startGameButton == null)
        {
            startGameButton = FindObjectOfType<StartGameButton>();
            if (startGameButton == null)
            {
                GameObject buttonObj = new GameObject("StartGameButton");
                startGameButton = buttonObj.AddComponent<StartGameButton>();
                if (debugMode)
                {
                    Debug.Log("[GameStateManager] 创建了StartGameButton实例");
                }
            }
        }
        
        // 立即显示开始按钮（在状态转换之前）
        if (startGameButton != null)
        {
            if (debugMode)
            {
                Debug.Log("[GameStateManager] OnIntroMenuComplete: 立即显示开始按钮");
            }
            startGameButton.Show();
        }
        
        // 进入ReadyToStart状态
        SetState(GameState.ReadyToStart);
    }
}

