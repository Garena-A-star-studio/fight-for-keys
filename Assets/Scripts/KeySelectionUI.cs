using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// KEY选择UI
/// 弹出式界面，显示26个字母供玩家选择
/// </summary>
public class KeySelectionUI : MonoBehaviour
{
    [Header("UI Settings")]
    [SerializeField] private GameObject canvasPrefab; // 可选：预制的Canvas
    [SerializeField] private bool debugMode = true;

    private Canvas canvas;
    private GameObject canvasObject;
    private Text titleText;
    private Button confirmButton;
    private Dictionary<char, Button> letterButtons = new Dictionary<char, Button>();
    private List<char> selectedLetters = new List<char>(); // 当前选择的字母（支持重复）

    private PlayerType currentPlayer;
    private int requiredKeyCount;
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
            canvasObject = new GameObject("KeySelectionCanvas");
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200; // 确保在最上层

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

        CreateUI();
    }

    private void CreateUI()
    {
        // 创建背景面板
        GameObject panelObj = new GameObject("KeySelectionPanel");
        panelObj.transform.SetParent(canvasObject.transform, false);

        Image panelImage = panelObj.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.8f); // 半透明黑色背景

        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.sizeDelta = Vector2.zero;
        panelRect.anchoredPosition = Vector2.zero;

        // 创建主容器
        GameObject containerObj = new GameObject("Container");
        containerObj.transform.SetParent(panelObj.transform, false);

        // 先添加Image组件，这样Unity会自动添加RectTransform
        Image containerImage = containerObj.AddComponent<Image>();
        containerImage.color = new Color(0.2f, 0.2f, 0.2f, 1f);

        // 现在可以安全地获取RectTransform
        RectTransform containerRect = containerObj.GetComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.5f, 0.5f);
        containerRect.anchorMax = new Vector2(0.5f, 0.5f);
        containerRect.sizeDelta = new Vector2(800, 600);
        containerRect.anchoredPosition = Vector2.zero;

        // 创建标题文本
        GameObject titleObj = new GameObject("TitleText");
        titleObj.transform.SetParent(containerObj.transform, false);

        titleText = titleObj.AddComponent<Text>();
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 32;
        titleText.color = Color.white;
        titleText.alignment = TextAnchor.MiddleCenter;

        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(700, 80);
        titleRect.anchoredPosition = new Vector2(0, -30);

        // 创建字母按钮容器
        GameObject buttonContainerObj = new GameObject("LetterButtons");
        buttonContainerObj.transform.SetParent(containerObj.transform, false);

        // 添加LayoutElement组件以触发RectTransform的自动添加
        UnityEngine.UI.LayoutElement layoutElement = buttonContainerObj.AddComponent<UnityEngine.UI.LayoutElement>();
        
        // 现在可以安全地获取RectTransform
        RectTransform buttonContainerRect = buttonContainerObj.GetComponent<RectTransform>();
        buttonContainerRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonContainerRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonContainerRect.sizeDelta = new Vector2(700, 400);
        buttonContainerRect.anchoredPosition = new Vector2(0, -20);

        // 创建26个字母按钮（6列5行布局，最后一列只有1个）
        float buttonSize = 80f;
        float spacing = 10f;
        int columns = 6;
        int rows = 5;

        for (int i = 0; i < 26; i++)
        {
            char letter = (char)('A' + i);
            int col = i % columns;
            int row = i / columns;

            GameObject buttonObj = new GameObject($"Button_{letter}");
            buttonObj.transform.SetParent(buttonContainerObj.transform, false);

            Button button = buttonObj.AddComponent<Button>();
            Image buttonImage = buttonObj.AddComponent<Image>();
            buttonImage.color = new Color(0.4f, 0.4f, 0.4f, 1f);

            RectTransform buttonRect = buttonObj.GetComponent<RectTransform>();
            float xPos = (col - (columns - 1) / 2f) * (buttonSize + spacing);
            float yPos = (rows - 1) / 2f * (buttonSize + spacing) - row * (buttonSize + spacing);
            buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
            buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
            buttonRect.sizeDelta = new Vector2(buttonSize, buttonSize);
            buttonRect.anchoredPosition = new Vector2(xPos, yPos);

            // 添加字母文本
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(buttonObj.transform, false);

            Text buttonText = textObj.AddComponent<Text>();
            buttonText.text = letter.ToString();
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
            char letterCopy = letter; // 避免闭包问题
            button.onClick.AddListener(() => OnLetterSelected(letterCopy));

            letterButtons[letter] = button;
        }

        // 创建确认按钮
        GameObject confirmObj = new GameObject("ConfirmButton");
        confirmObj.transform.SetParent(containerObj.transform, false);

        confirmButton = confirmObj.AddComponent<Button>();
        Image confirmImage = confirmObj.AddComponent<Image>();
        confirmImage.color = new Color(0.2f, 0.8f, 0.2f, 1f);

        RectTransform confirmRect = confirmObj.GetComponent<RectTransform>();
        confirmRect.anchorMin = new Vector2(0.5f, 0f);
        confirmRect.anchorMax = new Vector2(0.5f, 0f);
        confirmRect.sizeDelta = new Vector2(200, 60);
        confirmRect.anchoredPosition = new Vector2(0, 30);

        // 确认按钮文本
        GameObject confirmTextObj = new GameObject("Text");
        confirmTextObj.transform.SetParent(confirmObj.transform, false);

        Text confirmText = confirmTextObj.AddComponent<Text>();
        confirmText.text = "确认";
        confirmText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        confirmText.fontSize = 28;
        confirmText.color = Color.white;
        confirmText.alignment = TextAnchor.MiddleCenter;

        RectTransform confirmTextRect = confirmTextObj.GetComponent<RectTransform>();
        confirmTextRect.anchorMin = Vector2.zero;
        confirmTextRect.anchorMax = Vector2.one;
        confirmTextRect.sizeDelta = Vector2.zero;
        confirmTextRect.anchoredPosition = Vector2.zero;

        confirmButton.onClick.AddListener(OnConfirmClicked);
        confirmButton.interactable = false;

        // 初始隐藏
        canvasObject.SetActive(false);
    }

    /// <summary>
    /// 显示KEY选择界面
    /// </summary>
    /// <param name="player">玩家类型</param>
    /// <param name="keyCount">需要选择的字母数量</param>
    public void Show(PlayerType player, int keyCount)
    {
        currentPlayer = player;
        requiredKeyCount = keyCount;
        selectedLetters.Clear();

        // 更新标题显示
        UpdateTitleDisplay();

        // 重置所有按钮状态（不显示高亮）
        foreach (var kvp in letterButtons)
        {
            char letter = kvp.Key;
            Button button = kvp.Value;
            Image buttonImage = button.GetComponent<Image>();
            
            // 统一使用灰色，不显示高亮
            buttonImage.color = new Color(0.4f, 0.4f, 0.4f, 1f);
            button.interactable = true;
        }

        // 禁用确认按钮
        confirmButton.interactable = false;

        // 显示Canvas
        canvasObject.SetActive(true);
        isShowing = true;

        if (debugMode)
        {
            Debug.Log($"[KeySelectionUI] 显示 {player} 的选择界面，需要选择 {keyCount} 个字母");
        }
    }

    /// <summary>
    /// 隐藏KEY选择界面
    /// </summary>
    public void Hide()
    {
        canvasObject.SetActive(false);
        isShowing = false;

        if (debugMode)
        {
            Debug.Log("[KeySelectionUI] 隐藏选择界面");
        }
    }

    /// <summary>
    /// 字母按钮被点击（允许重复选择）
    /// </summary>
    private void OnLetterSelected(char letter)
    {
        if (!isShowing) return;

        // 检查是否已选择足够的字母
        if (selectedLetters.Count >= requiredKeyCount)
        {
            // 如果已选择足够，不允许继续选择
            return;
        }

        // 显示点击高亮效果（黄色高亮然后恢复）
        Button button = letterButtons[letter];
        if (button != null)
        {
            StartCoroutine(FlashButtonHighlight(button));
        }

        // 直接添加字母（允许重复）
        selectedLetters.Add(letter);

        // 立即更新标题显示（每次点击都更新）
        UpdateTitleDisplay();

        // 更新确认按钮状态
        confirmButton.interactable = selectedLetters.Count == requiredKeyCount;
        
        if (debugMode)
        {
            Debug.Log($"[KeySelectionUI] {currentPlayer} 选择了字母: {letter}, 已选择: {selectedLetters.Count}/{requiredKeyCount}");
        }
    }

    /// <summary>
    /// 按钮点击高亮效果（迅速变成黄色然后恢复）
    /// </summary>
    private System.Collections.IEnumerator FlashButtonHighlight(Button button)
    {
        if (button == null) yield break;

        Image buttonImage = button.GetComponent<Image>();
        if (buttonImage == null) yield break;

        // 保存原始颜色
        Color originalColor = buttonImage.color;

        // 变为高亮黄色
        buttonImage.color = Color.yellow;

        // 等待0.1秒
        yield return new WaitForSeconds(0.1f);

        // 恢复原始颜色
        if (buttonImage != null)
        {
            buttonImage.color = originalColor;
        }
    }

    /// <summary>
    /// 更新标题显示（显示拥有的字母列表和已选择的字母）
    /// </summary>
    private void UpdateTitleDisplay()
    {
        if (titleText == null) return;

        string playerLabel = currentPlayer == PlayerType.Player1 ? "P1" : "P2";
        PlayerKeyManager keyMgr = PlayerKeyManager.Instance;
        
        // 获取当前拥有的字母列表（包括新选择的）
        // 先临时添加已选择的字母到列表中，用于显示
        List<char> tempKeys = new List<char>();
        if (keyMgr != null)
        {
            tempKeys.AddRange(keyMgr.GetAvailableKeys(currentPlayer));
        }
        tempKeys.AddRange(selectedLetters);
        
        // 按字母顺序排序（A-Z）
        tempKeys.Sort();
        
        // 显示拥有的字母列表（实时更新，已排序）
        string availableKeysStr = tempKeys.Count > 0 ? string.Join("", tempKeys) : "(无)";
        
        // 显示已选择的字母（也按字母顺序排序）
        List<char> sortedSelected = new List<char>(selectedLetters);
        sortedSelected.Sort();
        string selectedStr = sortedSelected.Count > 0 ? string.Join("", sortedSelected) : "(无)";
        
        // 更新标题文本（强制立即更新）
        titleText.text = $"{playerLabel} 请选择 {requiredKeyCount} 个字母\n拥有keys: {availableKeysStr}\n已选择: {selectedStr}";
        
        // 强制刷新UI（确保立即显示）
        Canvas.ForceUpdateCanvases();
        
        if (debugMode)
        {
            Debug.Log($"[KeySelectionUI] 更新显示 - 拥有: {availableKeysStr}, 已选择: {selectedStr}");
        }
    }

    /// <summary>
    /// 确认按钮被点击
    /// </summary>
    private void OnConfirmClicked()
    {
        if (selectedLetters.Count != requiredKeyCount)
        {
            return;
        }

        // 将选择的字母添加到PlayerKeyManager
        PlayerKeyManager keyManager = PlayerKeyManager.Instance;
        foreach (char letter in selectedLetters)
        {
            // 直接将选择的字母添加到玩家的KEY集合
            keyManager.AddKeyDirectly(currentPlayer, letter);
        }

        if (debugMode)
        {
            string selectedStr = string.Join(", ", selectedLetters);
            Debug.Log($"[KeySelectionUI] {currentPlayer} 确认选择: {selectedStr}");
        }

        // 通知GameStateManager选择完成
        GameStateManager.Instance.OnKeySelectionComplete(currentPlayer);

        // 通知GeneratorUI更新显示
        GeneratorUIControllerInstance_Legacy[] generators = FindObjectsOfType<GeneratorUIControllerInstance_Legacy>();
        foreach (var generator in generators)
        {
            if (generator != null && generator.PlayerTypeValue == currentPlayer)
            {
                generator.UpdateAvailableKeysDisplay();
            }
        }

        // 隐藏界面（GameStateManager会负责显示下一个玩家的界面）
        Hide();
    }

    /// <summary>
    /// 检查是否正在显示
    /// </summary>
    public bool IsShowing()
    {
        return isShowing;
    }
}

