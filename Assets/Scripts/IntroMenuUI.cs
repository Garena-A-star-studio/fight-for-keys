using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 游戏介绍菜单UI
/// 显示背景图、NPC图片和对话气泡，玩家点击屏幕切换对话
/// </summary>
public class IntroMenuUI : MonoBehaviour
{
    [Header("Dialogue Settings")]
    [SerializeField] private string[] dialogueLines = new string[5]; // 5句对话文本，可在Inspector中填写（每个元素支持多行，在Inspector中点击元素右侧的文本图标可展开多行编辑）
    [SerializeField] private bool debugMode = true;

    [Header("UI References")]
    [SerializeField] private Image backgroundImage; // enter_game背景图
    [SerializeField] private Image npcImage; // NPC图片
    [SerializeField] private Image bubbleImage; // 气泡框背景
    [SerializeField] private Text dialogueText; // 对话文本
    [SerializeField] private Text clickHintText; // "点击继续"提示

    private int currentDialogueIndex = 0;
    private bool isShowing = false;

    private void Start()
    {
        // 验证UI引用
        if (backgroundImage == null || npcImage == null || bubbleImage == null || 
            dialogueText == null || clickHintText == null)
        {
            Debug.LogError("[IntroMenuUI] ⚠️ UI引用未设置！请使用Tools/Setup Intro Menu Canvas创建UI。");
            gameObject.SetActive(false);
            return;
        }

        // 加载图片
        LoadImages();

        // 初始状态：如果GameObject是激活的，保持激活；如果未激活，保持未激活
        // 实际显示由GameStateManager调用Show()控制
        // 注意：Editor工具创建的Canvas默认是隐藏的，所以这里不需要额外隐藏
    }

    private void LoadImages()
    {
        // 从Resources文件夹加载图片
        Sprite enterGameSprite = Resources.Load<Sprite>("enter_game");
        Sprite npcSprite = Resources.Load<Sprite>("NPC");

        if (enterGameSprite != null && backgroundImage != null)
        {
            backgroundImage.sprite = enterGameSprite;
            if (debugMode)
            {
                Debug.Log("[IntroMenuUI] ✓ 成功加载enter_game背景图");
            }
        }
        else if (debugMode && enterGameSprite == null)
        {
            Debug.LogWarning("[IntroMenuUI] ⚠️ 未找到enter_game图片，请确保图片位于Resources文件夹");
        }

        if (npcSprite != null && npcImage != null)
        {
            npcImage.sprite = npcSprite;

            // 设置NPC图片大小（保持原始宽高比）
            RectTransform npcRect = npcImage.GetComponent<RectTransform>();
            float spriteWidth = npcSprite.rect.width;
            float spriteHeight = npcSprite.rect.height;

            // 设置NPC图片大小（例如最大高度400像素，保持宽高比）
            float maxHeight = 400f;
            float aspectRatio = spriteWidth / spriteHeight;
            float finalHeight = Mathf.Min(maxHeight, spriteHeight);
            float finalWidth = finalHeight * aspectRatio;

            npcRect.sizeDelta = new Vector2(finalWidth, finalHeight);

            // 更新气泡框位置和高度
            UpdateBubblePosition();

            if (debugMode)
            {
                Debug.Log($"[IntroMenuUI] ✓ 成功加载NPC图片，尺寸: {finalWidth}x{finalHeight}");
            }
        }
        else if (debugMode && npcSprite == null)
        {
            Debug.LogWarning("[IntroMenuUI] ⚠️ 未找到NPC图片，请确保图片位于Resources文件夹");
            // 如果找不到NPC图片，使用默认高度更新气泡框
            if (npcImage != null)
            {
                UpdateBubblePosition();
            }
        }
    }

    private void UpdateBubblePosition()
    {
        if (bubbleImage == null || npcImage == null) return;

        RectTransform bubbleRect = bubbleImage.GetComponent<RectTransform>();
        RectTransform npcRect = npcImage.GetComponent<RectTransform>();

        // 计算NPC图片的右边缘位置
        float npcRightEdge = npcRect.anchoredPosition.x + npcRect.sizeDelta.x;
        float npcHeight = npcRect.sizeDelta.y;

        // 设置气泡框位置：在NPC右侧，留出一点间距
        float spacing = 20f;
        bubbleRect.anchoredPosition = new Vector2(npcRightEdge + spacing, 20);

        // 设置气泡框高度与NPC相同
        bubbleRect.sizeDelta = new Vector2(0, npcHeight); // width=0表示填满剩余宽度（因为anchorMax.x=1）
    }

    /// <summary>
    /// 显示介绍菜单
    /// </summary>
    public void Show()
    {
        currentDialogueIndex = 0;
        isShowing = true;
        gameObject.SetActive(true);

        // 显示第一句对话
        UpdateDialogue();

        if (debugMode)
        {
            Debug.Log("[IntroMenuUI] 显示介绍菜单");
        }
    }

    /// <summary>
    /// 隐藏介绍菜单
    /// </summary>
    public void Hide()
    {
        isShowing = false;
        gameObject.SetActive(false);

        if (debugMode)
        {
            Debug.Log("[IntroMenuUI] 隐藏介绍菜单");
        }
    }

    private void Update()
    {
        if (!isShowing) return;

        // 检测鼠标点击或触摸
        if (Input.GetMouseButtonDown(0))
        {
            OnScreenClicked();
        }
    }

    private void OnScreenClicked()
    {
        currentDialogueIndex++;

        if (currentDialogueIndex >= dialogueLines.Length)
        {
            // 对话完成
            OnDialogueComplete();
        }
        else
        {
            // 显示下一句
            UpdateDialogue();
        }
    }

    private void UpdateDialogue()
    {
        if (dialogueText == null) return;

        if (currentDialogueIndex >= 0 && currentDialogueIndex < dialogueLines.Length)
        {
            string dialogue = dialogueLines[currentDialogueIndex];
            if (!string.IsNullOrEmpty(dialogue))
            {
                dialogueText.text = dialogue;
            }
            else
            {
                dialogueText.text = "(空对话)";
            }

            if (debugMode)
            {
                Debug.Log($"[IntroMenuUI] 显示对话 {currentDialogueIndex + 1}/{dialogueLines.Length}: {dialogue}");
            }
        }
    }

    private void OnDialogueComplete()
    {
        if (debugMode)
        {
            Debug.Log("[IntroMenuUI] 对话完成，进入ReadyToStart状态");
        }

        // 隐藏菜单
        Hide();

        // 通知GameStateManager对话完成
        GameStateManager gameStateManager = GameStateManager.Instance;
        if (gameStateManager != null)
        {
            gameStateManager.OnIntroMenuComplete();
        }
        else
        {
            Debug.LogWarning("[IntroMenuUI] ⚠️ 未找到GameStateManager");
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

