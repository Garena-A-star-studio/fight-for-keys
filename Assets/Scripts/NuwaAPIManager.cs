using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Manages API calls to NUWA service for image and model generation
/// </summary>
public class NuwaAPIManager : MonoBehaviour
{
    private const string NUWA_BASE_URL = "https://nuwa-pynocchio.staging.id.gametech.garenanow.com";
    
    [System.Serializable]
    private class ImageResponse
    {
        public ImageData data;
    }
    
    [System.Serializable]
    private class ImageData
    {
        public string image;
    }
    
    [System.Serializable]
    private class ModelResponse
    {
        public ModelData data;
    }
    
    [System.Serializable]
    private class ModelData
    {
        public string fbx;
    }
    
    [System.Serializable]
    private class ImageRequest
    {
        public string prompt;
    }
    
    [System.Serializable]
    private class ModelRequest
    {
        public string image;
        public bool use_gpt = true;
        public string backend = "trellis";
        public ModelKwargs kwargs;
    }
    
    [System.Serializable]
    private class ModelKwargs
    {
        // Empty for now, can add parameters as needed
    }
    
    /// <summary>
    /// Generate an image from a text prompt
    /// </summary>
    /// <param name="prompt">Text description of the image to generate</param>
    /// <param name="onSuccess">Callback with the saved image file path</param>
    /// <param name="onError">Callback with error message</param>
    public IEnumerator GenerateImage(string prompt, Action<string> onSuccess, Action<string> onError)
    {
        Debug.Log($"[NuwaAPI] Generating image from prompt: {prompt}");
        
        // Create request payload
        ImageRequest requestData = new ImageRequest { prompt = prompt };
        string jsonPayload = JsonUtility.ToJson(requestData);
        
        // Create web request
        using (UnityWebRequest request = new UnityWebRequest($"{NUWA_BASE_URL}/img_gpt", "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            // Send request
            yield return request.SendWebRequest();
            
            // Handle response
            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    // Parse response
                    string responseText = request.downloadHandler.text;
                    ImageResponse response = JsonUtility.FromJson<ImageResponse>(responseText);
                    
                    if (response?.data?.image == null)
                    {
                        onError?.Invoke("Invalid response format from server");
                        yield break;
                    }
                    
                    // Extract base64 image data (remove data:image/png;base64, header if present)
                    string base64Data = response.data.image;
                    if (base64Data.Contains(","))
                    {
                        base64Data = base64Data.Split(',')[1];
                    }
                    
                    // Decode base64 to bytes
                    byte[] imageBytes = Convert.FromBase64String(base64Data);
                    
                    // Create timestamped folder for this generation
                    string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    
                    // Use different paths for Editor vs Build
#if UNITY_EDITOR
                    // Editor: Save to Assets/Generated (easy to view in Project window)
                    string generatedBaseFolder = System.IO.Path.Combine(Application.dataPath, "Generated");
#else
                    // Build: Save to persistentDataPath (writable location)
                    string generatedBaseFolder = System.IO.Path.Combine(Application.persistentDataPath, "Generated");
#endif
                    string timestampFolder = System.IO.Path.Combine(generatedBaseFolder, timestamp);
                    
                    Debug.Log($"[NuwaAPI] Saving files to: {timestampFolder}");
                    
                    if (!System.IO.Directory.Exists(timestampFolder))
                    {
                        System.IO.Directory.CreateDirectory(timestampFolder);
                    }
                    
                    // Save image to timestamped folder
                    string filename = "image.png";
                    string filePath = System.IO.Path.Combine(timestampFolder, filename);
                    
                    System.IO.File.WriteAllBytes(filePath, imageBytes);
                    
                    Debug.Log($"[NuwaAPI] ✅ Image saved successfully: {filePath}");
                    onSuccess?.Invoke(filePath);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[NuwaAPI] Error processing image response: {ex.Message}");
                    onError?.Invoke($"Error processing response: {ex.Message}");
                }
            }
            else
            {
                string errorMsg = $"API Error: {request.responseCode} - {request.error}";
                Debug.LogError($"[NuwaAPI] ❌ {errorMsg}");
                onError?.Invoke(errorMsg);
            }
        }
    }
    
    /// <summary>
    /// Generate a 3D model from an image file
    /// </summary>
    /// <param name="imagePath">Path to the input image file</param>
    /// <param name="onSuccess">Callback with the saved FBX file path</param>
    /// <param name="onError">Callback with error message</param>
    public IEnumerator GenerateModel(string imagePath, Action<string> onSuccess, Action<string> onError)
    {
        Debug.Log($"[NuwaAPI] Generating model from image: {imagePath}");
        
        // Check if image exists
        if (!System.IO.File.Exists(imagePath))
        {
            onError?.Invoke($"Image file not found: {imagePath}");
            yield break;
        }
        
        // Prepare request data outside try-catch
        byte[] imageBytes = null;
        string jsonPayload = null;
        
        try
        {
            // Read image and encode to base64
            imageBytes = System.IO.File.ReadAllBytes(imagePath);
            string base64Image = Convert.ToBase64String(imageBytes);
            string dataUri = $"data:image/jpeg;base64,{base64Image}";
            
            // Create request payload
            ModelRequest requestData = new ModelRequest
            {
                image = dataUri,
                use_gpt = true,
                backend = "trellis",
                kwargs = new ModelKwargs()
            };
            
            jsonPayload = JsonUtility.ToJson(requestData);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[NuwaAPI] Error preparing request: {ex.Message}");
            onError?.Invoke($"Error: {ex.Message}");
            yield break;
        }
        
        // Create web request and send (yield outside try-catch)
        using (UnityWebRequest request = new UnityWebRequest($"{NUWA_BASE_URL}/model", "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            // This might take a while
            request.timeout = 300; // 5 minutes timeout
            
            // Send request (yield here, outside try-catch)
            yield return request.SendWebRequest();
            
            // Handle response (process after yield)
            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    // Parse response
                    string responseText = request.downloadHandler.text;
                    ModelResponse response = JsonUtility.FromJson<ModelResponse>(responseText);
                    
                    if (response?.data?.fbx == null)
                    {
                        onError?.Invoke("Invalid response format from server");
                        yield break;
                    }
                    
                    // Decode base64 FBX data
                    byte[] fbxBytes = Convert.FromBase64String(response.data.fbx);
                    
                    // Get the same timestamped folder as the image
                    string imageFolder = System.IO.Path.GetDirectoryName(imagePath);
                    
                    // Save FBX to same folder as image
                    string filename = "model.fbx";
                    string filePath = System.IO.Path.Combine(imageFolder, filename);
                    
                    System.IO.File.WriteAllBytes(filePath, fbxBytes);
                    
                    Debug.Log($"[NuwaAPI] ✅ Model saved successfully: {filePath}");
                    onSuccess?.Invoke(filePath);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[NuwaAPI] Error processing model response: {ex.Message}");
                    onError?.Invoke($"Error processing response: {ex.Message}");
                }
            }
            else
            {
                string errorMsg = $"API Error: {request.responseCode} - {request.error}";
                Debug.LogError($"[NuwaAPI] ❌ {errorMsg}");
                onError?.Invoke(errorMsg);
            }
        }
    }
}

