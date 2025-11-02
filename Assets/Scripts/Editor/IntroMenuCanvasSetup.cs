using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

/// <summary>
/// Editor utility to quickly setup the Intro Menu UI Canvas
/// Menu: Tools/Setup Intro Menu Canvas
/// </summary>
public class IntroMenuCanvasSetup : Editor
{
    [MenuItem("Tools/Setup Intro Menu Canvas")]
    public static void SetupCanvas()
    {
        // Check if canvas already exists
        Canvas existingCanvas = GameObject.FindObjectOfType<Canvas>();
        if (existingCanvas != null && existingCanvas.name.Contains("IntroMenuCanvas"))
        {
            if (!EditorUtility.DisplayDialog(
                "Canvas Exists",
                "An IntroMenuCanvas already exists. Replace it?",
                "Yes", "No"))
            {
                return;
            }
            DestroyImmediate(existingCanvas.gameObject);
        }

        // Create Canvas
        GameObject canvasObj = new GameObject("IntroMenuCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200; // 最高层，确保在所有UI之上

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

        // Load sprites from Resources
        Sprite enterGameSprite = Resources.Load<Sprite>("enter_game");
        Sprite npcSprite = Resources.Load<Sprite>("NPC");

        // Create Background Image (full screen)
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image backgroundImage = bgObj.AddComponent<Image>();
        if (enterGameSprite != null)
        {
            backgroundImage.sprite = enterGameSprite;
        }
        else
        {
            backgroundImage.color = new Color(0.2f, 0.2f, 0.3f, 1f); // Default dark blue if sprite not found
            Debug.LogWarning("⚠️ enter_game sprite not found in Resources folder. Using default color.");
        }

        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        bgRect.anchoredPosition = Vector2.zero;

        // Create NPC Image (bottom-left)
        GameObject npcObj = new GameObject("NPCImage");
        npcObj.transform.SetParent(canvasObj.transform, false);
        Image npcImage = npcObj.AddComponent<Image>();
        if (npcSprite != null)
        {
            npcImage.sprite = npcSprite;
        }
        else
        {
            npcImage.color = new Color(0.8f, 0.8f, 0.8f, 1f); // Default gray if sprite not found
            Debug.LogWarning("⚠️ NPC sprite not found in Resources folder. Using default color.");
        }

        RectTransform npcRect = npcObj.GetComponent<RectTransform>();
        npcRect.anchorMin = new Vector2(0, 0);
        npcRect.anchorMax = new Vector2(0, 0);
        npcRect.pivot = new Vector2(0, 0);
        npcRect.anchoredPosition = new Vector2(20, 20); // Bottom-left offset

        // Set NPC image size (max height 400px, maintain aspect ratio)
        if (npcSprite != null)
        {
            float spriteWidth = npcSprite.rect.width;
            float spriteHeight = npcSprite.rect.height;
            float maxHeight = 400f;
            float aspectRatio = spriteWidth / spriteHeight;
            float finalHeight = Mathf.Min(maxHeight, spriteHeight);
            float finalWidth = finalHeight * aspectRatio;
            npcRect.sizeDelta = new Vector2(finalWidth, finalHeight);
        }
        else
        {
            npcRect.sizeDelta = new Vector2(200, 400); // Default size
        }

        // Create Bubble Container (to the right of NPC)
        GameObject bubbleObj = new GameObject("Bubble");
        bubbleObj.transform.SetParent(canvasObj.transform, false);
        Image bubbleImage = bubbleObj.AddComponent<Image>();
        bubbleImage.color = new Color(1f, 1f, 1f, 0.9f); // White semi-transparent

        RectTransform bubbleRect = bubbleObj.GetComponent<RectTransform>();
        bubbleRect.anchorMin = new Vector2(0, 0);
        bubbleRect.anchorMax = new Vector2(1, 0); // Width fills screen
        bubbleRect.pivot = new Vector2(0, 0);

        // Calculate bubble position (to the right of NPC)
        float npcRightEdge = npcRect.anchoredPosition.x + npcRect.sizeDelta.x;
        float spacing = 20f;
        float npcHeight = npcRect.sizeDelta.y;
        bubbleRect.anchoredPosition = new Vector2(npcRightEdge + spacing, 20);
        bubbleRect.sizeDelta = new Vector2(0, npcHeight); // Height matches NPC

        // Create Dialogue Text
        GameObject textObj = new GameObject("DialogueText");
        textObj.transform.SetParent(bubbleObj.transform, false);
        Text dialogueText = textObj.AddComponent<Text>();
        dialogueText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        dialogueText.fontSize = 28;
        dialogueText.color = Color.black;
        dialogueText.alignment = TextAnchor.UpperLeft;
        dialogueText.supportRichText = true;
        dialogueText.horizontalOverflow = HorizontalWrapMode.Wrap;
        dialogueText.verticalOverflow = VerticalWrapMode.Overflow;
        dialogueText.text = "对话文本将在这里显示...";

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0, 0);
        textRect.anchorMax = new Vector2(1, 1);
        textRect.sizeDelta = Vector2.zero;
        textRect.anchoredPosition = Vector2.zero;
        textRect.offsetMin = new Vector2(30, 20); // Padding
        textRect.offsetMax = new Vector2(-30, -50); // Bottom space for hint

        // Create Click Hint Text
        GameObject hintObj = new GameObject("ClickHint");
        hintObj.transform.SetParent(bubbleObj.transform, false);
        Text clickHintText = hintObj.AddComponent<Text>();
        clickHintText.text = "点击继续...";
        clickHintText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        clickHintText.fontSize = 20;
        clickHintText.color = new Color(0.5f, 0.5f, 0.5f, 0.8f); // Gray semi-transparent
        clickHintText.alignment = TextAnchor.LowerRight;

        RectTransform hintRect = hintObj.GetComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(1, 0);
        hintRect.anchorMax = new Vector2(1, 0);
        hintRect.pivot = new Vector2(1, 0);
        hintRect.sizeDelta = new Vector2(150, 30);
        hintRect.anchoredPosition = new Vector2(-20, 10); // Bottom-right offset

        // Add IntroMenuUI component
        IntroMenuUI introMenuUI = canvasObj.AddComponent<IntroMenuUI>();

        // Use SerializedObject to set private fields
        SerializedObject serializedUI = new SerializedObject(introMenuUI);
        serializedUI.FindProperty("backgroundImage").objectReferenceValue = backgroundImage;
        serializedUI.FindProperty("npcImage").objectReferenceValue = npcImage;
        serializedUI.FindProperty("bubbleImage").objectReferenceValue = bubbleImage;
        serializedUI.FindProperty("dialogueText").objectReferenceValue = dialogueText;
        serializedUI.FindProperty("clickHintText").objectReferenceValue = clickHintText;
        serializedUI.ApplyModifiedProperties();

        // Initial hide the canvas
        canvasObj.SetActive(false);

        // Select the canvas
        Selection.activeGameObject = canvasObj;

        Debug.Log("✅ Intro Menu Canvas setup complete!");
        EditorUtility.DisplayDialog(
            "Setup Complete",
            "Intro Menu Canvas has been created!\n\n" +
            "Features:\n" +
            "- Full screen background (enter_game)\n" +
            "- NPC image (bottom-left)\n" +
            "- Dialogue bubble (to the right of NPC)\n" +
            "- Click to advance dialogue\n\n" +
            "Next steps:\n" +
            "1. Ensure enter_game and NPC sprites are in Resources folder\n" +
            "2. Configure dialogue lines in IntroMenuUI component\n" +
            "3. The menu will show automatically when game starts",
            "OK"
        );
    }
}

