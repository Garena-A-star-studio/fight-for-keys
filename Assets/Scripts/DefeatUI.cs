using UnityEngine;
using TMPro;

/// <summary>
/// Displays "DEFEATED" overlay when a creature is defeated (Screen Space Overlay)
/// </summary>
public class DefeatUI : MonoBehaviour
{
    private Canvas canvas;
    private TextMeshProUGUI defeatText;
    private PlayerType playerType;
    
    public void Initialize(PlayerType pType)
    {
        playerType = pType;
        
        // Clean up any existing defeat UI for this player first
        CleanupExistingDefeatUI(pType);
        
        CreateCanvas();
    }
    
    /// <summary>
    /// Remove any existing defeat UI for the specified player
    /// </summary>
    private void CleanupExistingDefeatUI(PlayerType pType)
    {
        // Find all defeat text objects in the scene
        TextMeshProUGUI[] allTexts = FindObjectsOfType<TextMeshProUGUI>();
        foreach (TextMeshProUGUI text in allTexts)
        {
            if (text.name == $"DefeatText_{pType}")
            {
                Debug.Log($"[DefeatUI] Cleaning up existing defeat UI for {pType}");
                Destroy(text.gameObject);
            }
        }
    }
    
    private void CreateCanvas()
    {
        // Find or create overlay canvas in scene (reuse mass display canvas if exists)
        Canvas[] canvases = FindObjectsOfType<Canvas>();
        foreach (Canvas c in canvases)
        {
            if (c.renderMode == RenderMode.ScreenSpaceOverlay && c.name.Contains("MassDisplayCanvas"))
            {
                canvas = c;
                break;
            }
        }
        
        if (canvas == null)
        {
            // Create new overlay canvas
            GameObject canvasObj = new GameObject("DefeatCanvas_Overlay");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150; // Higher than mass display
            
            // Add CanvasScaler for responsive UI
            var scaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            
            // Add GraphicRaycaster
            canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        }
        
        // Create TextMeshPro text
        GameObject textObj = new GameObject($"DefeatText_{playerType}");
        textObj.transform.SetParent(canvas.transform);
        
        defeatText = textObj.AddComponent<TextMeshProUGUI>();
        defeatText.fontSize = 120;
        defeatText.color = new Color(1f, 0f, 0f, 1f); // Red
        defeatText.fontStyle = FontStyles.Bold;
        
        // Add outline for better visibility
        defeatText.outlineWidth = 0.3f;
        defeatText.outlineColor = new Color(0.2f, 0f, 0f, 1f); // Dark red
        
        // Set text rect transform - position based on player type
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        
        if (playerType == PlayerType.Player1)
        {
            // Left side of screen
            defeatText.text = "P1 DEFEATED";
            defeatText.alignment = TextAlignmentOptions.Center;
            textRect.anchorMin = new Vector2(0.25f, 0.5f);
            textRect.anchorMax = new Vector2(0.25f, 0.5f);
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.anchoredPosition = Vector2.zero;
            textRect.sizeDelta = new Vector2(400, 150);
        }
        else // Player2
        {
            // Right side of screen
            defeatText.text = "P2 DEFEATED";
            defeatText.alignment = TextAlignmentOptions.Center;
            textRect.anchorMin = new Vector2(0.75f, 0.5f);
            textRect.anchorMax = new Vector2(0.75f, 0.5f);
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.anchoredPosition = Vector2.zero;
            textRect.sizeDelta = new Vector2(400, 150);
        }
        
        // Optional: Add simple scale animation
        StartCoroutine(ScaleAnimation());
        
        Debug.Log($"[DefeatUI] Created overlay defeat UI for {playerType} at screen position");
    }
    
    private System.Collections.IEnumerator ScaleAnimation()
    {
        if (defeatText == null) yield break;
        
        RectTransform textTransform = defeatText.GetComponent<RectTransform>();
        Vector3 targetScale = Vector3.one;
        Vector3 startScale = Vector3.one * 0.3f;
        
        textTransform.localScale = startScale;
        
        float duration = 0.5f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            // Ease out elastic
            float smoothT = 1f - Mathf.Pow(1f - t, 3f);
            textTransform.localScale = Vector3.Lerp(startScale, targetScale, smoothT);
            
            yield return null;
        }
        
        textTransform.localScale = targetScale;
        
        // Optional: Pulsing animation
        StartCoroutine(PulseAnimation(textTransform));
    }
    
    private System.Collections.IEnumerator PulseAnimation(RectTransform textTransform)
    {
        float pulseSpeed = 2f;
        float pulseAmount = 0.1f;
        
        while (true)
        {
            float scale = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            textTransform.localScale = Vector3.one * scale;
            yield return null;
        }
    }
    
    /// <summary>
    /// Public method to show the defeat UI (called from controller)
    /// </summary>
    public void Show()
    {
        // UI is already shown on Awake, this is just for external calls
        if (canvas != null)
        {
            canvas.gameObject.SetActive(true);
        }
    }
    
    private void OnDestroy()
    {
        if (defeatText != null && defeatText.gameObject != null)
        {
            Destroy(defeatText.gameObject);
        }
    }
}

