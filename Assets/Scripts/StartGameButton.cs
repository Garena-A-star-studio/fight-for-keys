using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 开始游戏按钮
/// 显示在屏幕中央，只在两个玩家都准备好时可用
/// </summary>
public class StartGameButton : MonoBehaviour
{
    [Header("UI Settings")]
    [SerializeField] private bool debugMode = true;

    private Canvas canvas;
    private GameObject canvasObject;
    private Button button;
    private bool isShowing = false;

    private void Awake()
    {
        CreateCanvas();
    }

    private void CreateCanvas()
    {
        // 查找或创建Canvas
        canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            canvasObject = new GameObject("StartGameButtonCanvas");
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 250; // 比IntroMenu (200) 更高，确保显示在最上层

            // 添加CanvasScaler
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            // 添加GraphicRaycaster
            canvasObject.AddComponent<GraphicRaycaster>();
        }
        else
        {
            canvasObject = canvas.gameObject;
        }

        CreateButton();
    }

    private void CreateButton()
    {
        // 创建按钮
        GameObject buttonObj = new GameObject("StartGameButton");
        buttonObj.transform.SetParent(canvasObject.transform, false);

        button = buttonObj.AddComponent<Button>();
        Image buttonImage = buttonObj.AddComponent<Image>();
        buttonImage.color = new Color(0.2f, 0.8f, 0.2f, 1f);

        RectTransform buttonRect = buttonObj.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(300, 80);
        buttonRect.anchoredPosition = Vector2.zero;

        // 添加按钮文本
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform, false);

        Text buttonText = textObj.AddComponent<Text>();
        buttonText.text = "开始游戏";
        buttonText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        buttonText.fontSize = 36;
        buttonText.color = Color.white;
        buttonText.alignment = TextAnchor.MiddleCenter;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;
        textRect.anchoredPosition = Vector2.zero;

        // 设置按钮点击事件
        button.onClick.AddListener(OnButtonClicked);

        // 初始隐藏并禁用
        canvasObject.SetActive(false);
        button.interactable = false;
    }

    /// <summary>
    /// 显示开始按钮
    /// </summary>
    public void Show()
    {
        // 确保Canvas已创建
        if (canvasObject == null)
        {
            CreateCanvas();
        }
        
        // 确保Canvas组件存在
        if (canvas == null && canvasObject != null)
        {
            canvas = canvasObject.GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = canvasObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 250; // 确保在最上层
            }
        }
        
        if (canvasObject != null)
        {
            canvasObject.SetActive(true);
            
            // 确保sortingOrder足够高
            if (canvas != null)
            {
                canvas.sortingOrder = 250;
            }
            
            if (debugMode)
            {
                Debug.Log($"[StartGameButton] Show: canvasObject.activeSelf={canvasObject.activeSelf}, canvas.sortingOrder={canvas?.sortingOrder}");
            }
        }
        else
        {
            if (debugMode)
            {
                Debug.LogError("[StartGameButton] Show: canvasObject为null！");
            }
        }
        
        if (button != null)
        {
            button.interactable = true;
        }
        else if (debugMode)
        {
            Debug.LogWarning("[StartGameButton] Show: button为null！");
        }
        
        isShowing = true;

        if (debugMode)
        {
            Debug.Log($"[StartGameButton] 显示开始按钮 - canvasObject={canvasObject != null}, button={button != null}, isShowing={isShowing}");
        }
    }

    /// <summary>
    /// 隐藏开始按钮
    /// </summary>
    public void Hide()
    {
        canvasObject.SetActive(false);
        button.interactable = false;
        isShowing = false;

        if (debugMode)
        {
            Debug.Log("[StartGameButton] 隐藏开始按钮");
        }
    }

    /// <summary>
    /// 按钮被点击
    /// </summary>
    private void OnButtonClicked()
    {
        if (debugMode)
        {
            Debug.Log("[StartGameButton] 开始按钮被点击");
        }

        // 通知GameStateManager开始游戏
        GameStateManager.Instance.StartGame();
    }

    /// <summary>
    /// 设置按钮的可用性
    /// </summary>
    public void SetInteractable(bool interactable)
    {
        if (button != null)
        {
            button.interactable = interactable;
            
            if (debugMode)
            {
                Debug.Log($"[StartGameButton] 按钮可用性设置为: {interactable}");
            }
        }
    }

    /// <summary>
    /// 检查是否正在显示
    /// </summary>
    public bool IsShowing()
    {
        return isShowing;
    }
}

