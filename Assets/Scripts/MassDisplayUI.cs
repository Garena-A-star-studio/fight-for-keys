using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays the creature's current mass in UI overlay (top-left for P1, top-right for P2)
/// </summary>
public class MassDisplayUI : MonoBehaviour
{
    private AllInOneAnimalController controller;
    private Canvas canvas;
    private Text massText; // 改用Unity Legacy Text以支持中文
    private PlayerType playerType;
    
    // Color thresholds
    private readonly Color colorHealthy = new Color(0f, 1f, 0f); // Green
    private readonly Color colorDamaged = new Color(1f, 1f, 0f); // Yellow
    private readonly Color colorCritical = new Color(1f, 0f, 0f); // Red
    private readonly Color colorDefeated = new Color(0.5f, 0.5f, 0.5f); // Gray
    
    /// <summary>
    /// Initialize the mass display with a reference to the controller
    /// </summary>
    public void Initialize(AllInOneAnimalController ctrl)
    {
        controller = ctrl;
        playerType = ctrl.PlayerTypeValue;
        CreateCanvas();
    }
    
    private void CreateCanvas()
    {
        // Find or create overlay canvas in scene
        canvas = FindObjectOfType<Canvas>();
        if (canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            // Create new overlay canvas
            GameObject canvasObj = new GameObject("MassDisplayCanvas_Overlay");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            
            // Add CanvasScaler for responsive UI
            var scaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            
            // Add GraphicRaycaster (optional, for UI interactions)
            canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        }
        
        // Create Unity Legacy Text (支持中文)
        GameObject textObj = new GameObject($"MassText_{playerType}");
        textObj.transform.SetParent(canvas.transform);
        
        massText = textObj.AddComponent<Text>();
        massText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        massText.fontSize = 28;
        massText.color = colorHealthy;
        massText.fontStyle = FontStyle.Bold;
        
        // Set text rect transform based on player type
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        
        if (playerType == PlayerType.Player1)
        {
            // Top-left corner
            massText.text = "P1 Lv.1 倍率(1 + 0.00): 质量：10.0";
            massText.alignment = TextAnchor.UpperLeft;
            textRect.anchorMin = new Vector2(0, 1);
            textRect.anchorMax = new Vector2(0, 1);
            textRect.pivot = new Vector2(0, 1);
            textRect.anchoredPosition = new Vector2(20, -20);
            textRect.sizeDelta = new Vector2(450, 50); // 增加宽度以适应倍率显示
        }
        else // Player2
        {
            // Top-right corner - 往左移动，防止超出屏幕
            massText.text = "P2 Lv.1 倍率(1 + 0.00): 质量：10.0";
            massText.alignment = TextAnchor.UpperRight;
            textRect.anchorMin = new Vector2(1, 1);
            textRect.anchorMax = new Vector2(1, 1);
            textRect.pivot = new Vector2(1, 1);
            textRect.anchoredPosition = new Vector2(-200, -20); // 往左移动，距离右边缘200像素
            textRect.sizeDelta = new Vector2(450, 50); // 增加宽度以适应倍率显示
        }
        
        Debug.Log($"[MassDisplayUI] Created overlay UI for {playerType} at {textRect.anchoredPosition}");
    }
    
    private void Update()
    {
        if (controller == null || massText == null) return;
        
        // Update text with level, multiplier, and mass
        float currentMass = controller.GetCurrentMass();
        int currentLevel = controller.GetCurrentLevel();
        string playerLabel = playerType == PlayerType.Player1 ? "P1" : "P2";
        
        // 计算等级倍率：基础倍率*(1 + (等级-1)*0.05)
        // 例如：1级=1.0, 2级=1.05, 3级=1.10, 25级=1+24*0.05=1+1.2=2.2
        float multiplierValue = (currentLevel - 1) * 0.05f;
        
        // 显示格式：P1 Lv.1 倍率(1 + 0.00): 质量：10.0
        // 等级1时也显示倍率信息
        massText.text = $"{playerLabel} Lv.{currentLevel} 倍率(1 + {multiplierValue:F2}): 质量：{currentMass:F1}";
        
        // Update color based on mass
        if (currentMass >= 15f)
        {
            massText.color = colorHealthy; // Green
        }
        else if (currentMass >= 6f)
        {
            massText.color = colorDamaged; // Yellow
        }
        else if (currentMass >= 3f)
        {
            massText.color = colorCritical; // Red
        }
        else
        {
            massText.color = colorDefeated; // Gray
        }
    }
    
    private void OnDestroy()
    {
        if (massText != null && massText.gameObject != null)
        {
            Destroy(massText.gameObject);
        }
    }
}

