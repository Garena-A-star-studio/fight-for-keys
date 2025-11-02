using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

/// <summary>
/// Editor utility to quickly setup the dual AI Generator UI Canvas (P1 and P2)
/// Uses legacy UI.Text and InputField for better Chinese character support
/// Menu: Tools/Setup AI Generator Canvas (Legacy UI - Chinese Support)
/// </summary>
public class AIGeneratorCanvasSetup_LegacyUI : Editor
{
    [MenuItem("Tools/Setup AI Generator Canvas (Legacy UI - Chinese Support)")]
    public static void SetupCanvas()
    {
        // Check if canvas already exists
        Canvas existingCanvas = GameObject.FindObjectOfType<Canvas>();
        GameObject canvasObj;
        
        if (existingCanvas != null && existingCanvas.name.Contains("GeneratorCanvas"))
        {
            if (!EditorUtility.DisplayDialog(
                "Canvas Exists",
                "A GeneratorCanvas already exists. Replace it?",
                "Yes", "No"))
            {
                return;
            }
            DestroyImmediate(existingCanvas.gameObject);
        }
        
        // Create Canvas
        canvasObj = new GameObject("GeneratorCanvas_Dual_Legacy");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        
        canvasObj.AddComponent<GraphicRaycaster>();
        
        // Create EventSystem if needed
        if (GameObject.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystemObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
        
        // Create P1 Generator Panel (Top-Left)
        GameObject panelP1 = CreateGeneratorPanel(canvas, "P1_GeneratorPanel", 
            new Vector2(0, 1), new Vector2(0, 1),  // anchor top-left
            new Vector2(0, 1), new Vector2(20, -20), // pivot and position
            new Vector2(400, 250), // size
            new Color(0.1f, 0.2f, 0.4f, 0.85f), // blue tint
            "P1 Keyboard");
        
        // Create P2 Generator Panel (Top-Right)
        GameObject panelP2 = CreateGeneratorPanel(canvas, "P2_GeneratorPanel",
            new Vector2(1, 1), new Vector2(1, 1),  // anchor top-right
            new Vector2(1, 1), new Vector2(-20, -20), // pivot and position
            new Vector2(400, 250), // size
            new Color(0.4f, 0.1f, 0.1f, 0.85f), // red tint
            "P2 Keyboard");
        
        // Setup P1 Instance
        var p1Components = CreateGeneratorComponents(panelP1, "P1");
        GeneratorUIControllerInstance_Legacy instanceP1 = panelP1.AddComponent<GeneratorUIControllerInstance_Legacy>();
        
        // Use SerializedObject to set private fields so they persist in Play mode
        SerializedObject serializedP1 = new SerializedObject(instanceP1);
        serializedP1.FindProperty("playerType").enumValueIndex = (int)PlayerType.Player1;
        serializedP1.FindProperty("promptInput").objectReferenceValue = p1Components.inputField;
        serializedP1.FindProperty("generateButton").objectReferenceValue = p1Components.button;
        serializedP1.FindProperty("statusText").objectReferenceValue = p1Components.statusText;
        serializedP1.ApplyModifiedProperties();
        
        // Setup P2 Instance
        var p2Components = CreateGeneratorComponents(panelP2, "P2");
        GeneratorUIControllerInstance_Legacy instanceP2 = panelP2.AddComponent<GeneratorUIControllerInstance_Legacy>();
        
        // Use SerializedObject to set private fields so they persist in Play mode
        SerializedObject serializedP2 = new SerializedObject(instanceP2);
        serializedP2.FindProperty("playerType").enumValueIndex = (int)PlayerType.Player2;
        serializedP2.FindProperty("promptInput").objectReferenceValue = p2Components.inputField;
        serializedP2.FindProperty("generateButton").objectReferenceValue = p2Components.button;
        serializedP2.FindProperty("statusText").objectReferenceValue = p2Components.statusText;
        serializedP2.ApplyModifiedProperties();
        
        // Select the canvas
        Selection.activeGameObject = canvasObj;
        
        Debug.Log("✅ Dual AI Generator Canvas (Legacy UI) setup complete! 支持中文输入显示！");
        EditorUtility.DisplayDialog(
            "Setup Complete",
            "Dual AI Generator Canvas has been created!\n\n" +
            "Features:\n" +
            "- P1 Generator (Top-Left, Blue)\n" +
            "- P2 Generator (Top-Right, Red)\n" +
            "- Parallel generation support\n" +
            "- ✅ Full Chinese character support (使用传统UI)\n\n" +
            "You're ready to generate P1 and P2!",
            "OK"
        );
    }
    
    private static GameObject CreateGeneratorPanel(Canvas canvas, string name, 
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, Color color, string title)
    {
        GameObject panelObj = new GameObject(name);
        panelObj.transform.SetParent(canvas.transform, false);
        
        Image panelImage = panelObj.AddComponent<Image>();
        panelImage.color = color;
        
        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = anchorMin;
        panelRect.anchorMax = anchorMax;
        panelRect.pivot = pivot;
        panelRect.sizeDelta = size;
        panelRect.anchoredPosition = position;
        
        // Add Title (using legacy UI.Text)
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(panelObj.transform, false);
        
        Text titleText = titleObj.AddComponent<Text>();
        titleText.text = title;
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 24;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = Color.white;
        
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0, 1);
        titleRect.anchorMax = new Vector2(1, 1);
        titleRect.sizeDelta = new Vector2(-20, 40);
        titleRect.anchoredPosition = new Vector2(0, -25);
        
        return panelObj;
    }
    
    private static (InputField inputField, Button button, Text statusText) CreateGeneratorComponents(GameObject panel, string prefix)
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        
        // Create Input Field
        GameObject inputFieldObj = new GameObject($"{prefix}_Input");
        inputFieldObj.transform.SetParent(panel.transform, false);
        
        Image inputBg = inputFieldObj.AddComponent<Image>();
        inputBg.color = Color.white;
        
        InputField inputField = inputFieldObj.AddComponent<InputField>();
        inputField.lineType = InputField.LineType.MultiLineNewline;
        inputField.characterLimit = 500;
        
        // Input field text
        GameObject inputTextObj = new GameObject("Text");
        inputTextObj.transform.SetParent(inputFieldObj.transform, false);
        Text inputText = inputTextObj.AddComponent<Text>();
        inputText.font = font;
        inputText.fontSize = 14;
        inputText.color = Color.black;
        inputText.supportRichText = false;
        
        RectTransform inputTextRect = inputTextObj.GetComponent<RectTransform>();
        inputTextRect.anchorMin = Vector2.zero;
        inputTextRect.anchorMax = Vector2.one;
        inputTextRect.sizeDelta = new Vector2(-10, -10);
        inputTextRect.anchoredPosition = Vector2.zero;
        
        // Placeholder
        GameObject placeholderObj = new GameObject("Placeholder");
        placeholderObj.transform.SetParent(inputFieldObj.transform, false);
        Text placeholder = placeholderObj.AddComponent<Text>();
        placeholder.text = "输入动物描述... (只能输入英文哦！)";
        placeholder.font = font;
        placeholder.fontSize = 14;
        placeholder.color = new Color(0.5f, 0.5f, 0.5f, 0.8f);
        placeholder.fontStyle = FontStyle.Italic;
        
        RectTransform placeholderRect = placeholderObj.GetComponent<RectTransform>();
        placeholderRect.anchorMin = Vector2.zero;
        placeholderRect.anchorMax = Vector2.one;
        placeholderRect.sizeDelta = new Vector2(-10, -10);
        placeholderRect.anchoredPosition = Vector2.zero;
        
        inputField.textComponent = inputText;
        inputField.placeholder = placeholder;
        
        RectTransform inputFieldRect = inputFieldObj.GetComponent<RectTransform>();
        inputFieldRect.anchorMin = new Vector2(0, 1);
        inputFieldRect.anchorMax = new Vector2(1, 1);
        inputFieldRect.sizeDelta = new Vector2(-20, 60);
        inputFieldRect.anchoredPosition = new Vector2(0, -60);
        
        // Create Button
        GameObject buttonObj = new GameObject($"{prefix}_Button");
        buttonObj.transform.SetParent(panel.transform, false);
        
        Image buttonImage = buttonObj.AddComponent<Image>();
        buttonImage.color = new Color(0.2f, 0.8f, 0.3f);
        
        Button button = buttonObj.AddComponent<Button>();
        
        // Button text
        GameObject buttonTextObj = new GameObject("Text");
        buttonTextObj.transform.SetParent(buttonObj.transform, false);
        Text buttonText = buttonTextObj.AddComponent<Text>();
        buttonText.text = $"Enter ↵";
        buttonText.font = font;
        buttonText.fontSize = 16;
        buttonText.fontStyle = FontStyle.Bold;
        buttonText.alignment = TextAnchor.MiddleCenter;
        buttonText.color = Color.white;
        
        RectTransform buttonTextRect = buttonTextObj.GetComponent<RectTransform>();
        buttonTextRect.anchorMin = Vector2.zero;
        buttonTextRect.anchorMax = Vector2.one;
        buttonTextRect.sizeDelta = Vector2.zero;
        buttonTextRect.anchoredPosition = Vector2.zero;
        
        RectTransform buttonRect = buttonObj.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0, 1);
        buttonRect.anchorMax = new Vector2(1, 1);
        buttonRect.sizeDelta = new Vector2(-20, 45);
        buttonRect.anchoredPosition = new Vector2(0, -130);
        
        // Create Status Text (positioned below button)
        GameObject statusObj = new GameObject($"{prefix}_Status");
        statusObj.transform.SetParent(panel.transform, false);
        Text statusText = statusObj.AddComponent<Text>();
        statusText.text = $"{prefix} 准备就绪";
        statusText.font = font;
        statusText.fontSize = 11;
        statusText.alignment = TextAnchor.UpperCenter;
        statusText.color = new Color(0.9f, 0.9f, 0.9f);
        statusText.verticalOverflow = VerticalWrapMode.Overflow;
        statusText.horizontalOverflow = HorizontalWrapMode.Wrap;
        
        RectTransform statusRect = statusObj.GetComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0, 1);
        statusRect.anchorMax = new Vector2(1, 1);
        statusRect.sizeDelta = new Vector2(-20, 60);
        statusRect.anchoredPosition = new Vector2(0, -190);
        
        return (inputField, button, statusText);
    }
}

