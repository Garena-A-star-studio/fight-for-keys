using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

#if TRILIB_AVAILABLE
using TriLibCore;
#endif

/// <summary>
/// Handles runtime FBX import and texture extraction
/// Note: Requires TriLib 2.0+ for full FBX support with embedded textures
/// Alternative: Can use Unity's AssetDatabase in Editor mode
/// </summary>
public class FBXRuntimeImporter : MonoBehaviour
{
    [Tooltip("Folder to save extracted textures")]
    public string textureOutputFolder = "Assets/animals";
    
    /// <summary>
    /// Load an FBX file at runtime and extract textures
    /// </summary>
    /// <param name="fbxPath">Path to the FBX file</param>
    /// <param name="onComplete">Callback with loaded GameObject</param>
    /// <param name="onError">Callback with error message</param>
    public IEnumerator LoadFBXFromFile(string fbxPath, Action<GameObject> onComplete, Action<string> onError)
    {
        Debug.Log($"[FBXImporter] Loading FBX from: {fbxPath}");
        
        if (!File.Exists(fbxPath))
        {
            onError?.Invoke($"FBX file not found: {fbxPath}");
            yield break;
        }
        
#if TRILIB_AVAILABLE
        // Use TriLib for runtime FBX loading
        yield return LoadFBXWithTriLib(fbxPath, onComplete, onError);
#else
        // Fallback: Use Unity's AssetDatabase (Editor only)
        // In runtime build, this won't work and we need TriLib or similar
        if (Application.isEditor)
        {
#if UNITY_EDITOR
            yield return LoadFBXWithAssetDatabase(fbxPath, onComplete, onError);
#endif
        }
        else
        {
            // For runtime in builds, we need TriLib or convert to AssetBundle
            string errorMsg = "Runtime FBX loading requires TriLib plugin. " +
                            "Please install TriLib 2.0+ from Unity Asset Store, " +
                            "or use AssetBundle workflow for builds.";
            Debug.LogWarning($"[FBXImporter] {errorMsg}");
            
            // Create a simple placeholder cube as fallback
            GameObject placeholder = CreatePlaceholderModel(fbxPath);
            onComplete?.Invoke(placeholder);
        }
#endif
    }
    
#if TRILIB_AVAILABLE
    private IEnumerator LoadFBXWithTriLib(string fbxPath, Action<GameObject> onComplete, Action<string> onError)
    {
        GameObject loadedModel = null;
        bool isComplete = false;
        string errorMessage = null;
        
        Debug.Log($"[FBXImporter] Loading FBX with TriLib: {fbxPath}");
        
        // Create default loader options
        var assetLoaderOptions = AssetLoader.CreateDefaultLoaderOptions();
        
        // Load the FBX model
        AssetLoader.LoadModelFromFile(
            fbxPath,
            onLoad: (assetLoaderContext) =>
            {
                loadedModel = assetLoaderContext.RootGameObject;
                isComplete = true;
                Debug.Log($"[FBXImporter] ✅ FBX loaded successfully with TriLib");
            },
            onMaterialsLoad: null,
            onProgress: null,
            onError: (contextualizedError) =>
            {
                // TriLib 2.x uses IContextualizedError which has GetInnerException()
                errorMessage = contextualizedError?.GetInnerException()?.Message ?? "Unknown TriLib error";
                isComplete = true;
                Debug.LogError($"[FBXImporter] ❌ TriLib error: {errorMessage}");
            },
            null,
            assetLoaderOptions
        );
        
        // Wait for loading to complete
        while (!isComplete)
        {
            yield return null;
        }
        
        if (loadedModel != null)
        {
            Debug.Log($"[FBXImporter] ✅ Successfully loaded FBX with TriLib: {loadedModel.name}");
            onComplete?.Invoke(loadedModel);
        }
        else
        {
            string finalError = errorMessage ?? "Failed to load FBX with TriLib";
            Debug.LogError($"[FBXImporter] ❌ {finalError}");
            onError?.Invoke(finalError);
        }
    }
#endif
    
#if UNITY_EDITOR
    private IEnumerator LoadFBXWithAssetDatabase(string fbxPath, Action<GameObject> onComplete, Action<string> onError)
    {
        // Normalize path separators to forward slashes (Unity standard)
        fbxPath = fbxPath.Replace('\\', '/');
        string dataPath = Application.dataPath.Replace('\\', '/');
        
        // Convert absolute path to Unity assets relative path
        string assetsPath;
        if (fbxPath.StartsWith(dataPath))
        {
            assetsPath = "Assets" + fbxPath.Substring(dataPath.Length);
        }
        else
        {
            onError?.Invoke($"FBX path is not inside Assets folder: {fbxPath}");
            yield break;
        }
        
        Debug.Log($"[FBXImporter] Converting path:");
        Debug.Log($"  Full path: {fbxPath}");
        Debug.Log($"  Assets path: {assetsPath}");
        
        // Check if FBX file exists
        string absolutePath = fbxPath.Replace('/', '\\'); // Convert back for File.Exists
        if (!System.IO.File.Exists(absolutePath))
        {
            onError?.Invoke($"FBX file not found: {absolutePath}");
            yield break;
        }
        
        // Refresh AssetDatabase to import the FBX
        UnityEditor.AssetDatabase.Refresh();
        
        // Wait longer for import to complete (especially for new folders)
        yield return new WaitForSeconds(2f);
        
        // Load the imported asset (with error handling outside yield)
        GameObject fbxAsset = null;
        GameObject instance = null;
        string errorMessage = null;
        
        // Extract textures FIRST (before instantiation) - outside try-catch
        try
        {
            ExtractTexturesFromFBXMaterial(assetsPath);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[FBXImporter] Texture extraction failed: {ex.Message}");
        }
        
        // Wait before refresh to avoid Inspector issues
        yield return new WaitForSeconds(0.3f);
        
        // Refresh to ensure extracted textures are imported
        UnityEditor.AssetDatabase.Refresh();
        yield return new WaitForSeconds(0.3f);
        
        // Now load the FBX asset
        try
        {
            Debug.Log($"[FBXImporter] Attempting to load FBX from: {assetsPath}");
            
            // Check if the asset exists in AssetDatabase
            var assetType = UnityEditor.AssetDatabase.GetMainAssetTypeAtPath(assetsPath);
            Debug.Log($"[FBXImporter] Asset type at path: {assetType}");
            
            fbxAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(assetsPath);
            
            if (fbxAsset != null)
            {
                Debug.Log($"[FBXImporter] FBX asset loaded successfully: {fbxAsset.name}");
                
                // Instantiate the FBX in the scene
                instance = Instantiate(fbxAsset);
                
                Debug.Log($"[FBXImporter] ✅ Successfully loaded FBX with AssetDatabase");
            }
            else
            {
                // Try to find what's actually at this path
                UnityEngine.Object[] allAssets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(assetsPath);
                Debug.LogWarning($"[FBXImporter] Found {allAssets.Length} assets at path:");
                foreach (var asset in allAssets)
                {
                    Debug.LogWarning($"  - {asset.name} ({asset.GetType().Name})");
                }
                
                errorMessage = $"Failed to load FBX asset from AssetDatabase. Path: {assetsPath}";
            }
        }
        catch (Exception ex)
        {
            errorMessage = $"AssetDatabase loading error: {ex.Message}";
            Debug.LogError($"[FBXImporter] {errorMessage}");
        }
        
        // Invoke callbacks after try-catch
        if (instance != null)
        {
            onComplete?.Invoke(instance);
        }
        else
        {
            onError?.Invoke(errorMessage ?? "Unknown error occurred");
        }
    }
    
    /// <summary>
    /// Extract textures from FBX material using Unity's built-in extract feature
    /// This mimics clicking "Extract Textures" in the Inspector
    /// Textures are extracted to the same folder as the FBX file
    /// </summary>
    private void ExtractTexturesFromFBXMaterial(string fbxAssetPath)
    {
        try
        {
            // Get the model importer
            UnityEditor.ModelImporter modelImporter = UnityEditor.AssetImporter.GetAtPath(fbxAssetPath) as UnityEditor.ModelImporter;
            
            if (modelImporter == null)
            {
                Debug.LogWarning($"[FBXImporter] Could not get ModelImporter for {fbxAssetPath}");
                return;
            }
            
            // Extract textures to the same folder as the FBX file
            string fbxDirectory = System.IO.Path.GetDirectoryName(fbxAssetPath);
            
            // Extract textures using ModelImporter API
            // This is the programmatic equivalent of clicking "Extract Textures" in Inspector
            try
            {
                // Use reflection to call ExtractTextures (it's available in Unity 2018+)
                var extractTexturesMethod = typeof(UnityEditor.ModelImporter).GetMethod(
                    "ExtractTextures",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                );
                
                if (extractTexturesMethod != null)
                {
                    // Call: modelImporter.ExtractTextures(fbxDirectory)
                    extractTexturesMethod.Invoke(modelImporter, new object[] { fbxDirectory });
                    
                    UnityEditor.AssetDatabase.Refresh();
                    
                    // Count extracted textures
                    string destinationFolder = fbxDirectory.Replace("Assets", Application.dataPath);
                    string[] textures = System.IO.Directory.GetFiles(destinationFolder, "*.png");
                    int textureCount = textures.Length;
                    
                    if (textureCount > 0)
                    {
                        Debug.Log($"[FBXImporter] ✅ Extracted {textureCount} textures to {fbxDirectory}");
                    }
                    else
                    {
                        Debug.LogWarning($"[FBXImporter] No textures were extracted from {fbxAssetPath}");
                    }
                }
                else
                {
                    Debug.LogWarning("[FBXImporter] ExtractTextures method not found. Using fallback method.");
                    ExtractTexturesFallback(fbxAssetPath, fbxDirectory);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FBXImporter] ExtractTextures failed: {ex.Message}, trying fallback method");
                ExtractTexturesFallback(fbxAssetPath, fbxDirectory);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[FBXImporter] Error extracting textures: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Fallback method to extract textures manually
    /// </summary>
    private void ExtractTexturesFallback(string fbxAssetPath, string destinationFolder)
    {
        // Get materials from the FBX
        UnityEngine.Object[] assets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(fbxAssetPath);
        
        int textureCount = 0;
        foreach (var asset in assets)
        {
            if (asset is Material material)
            {
                // Get all textures from the material
                Shader shader = material.shader;
                for (int i = 0; i < UnityEditor.ShaderUtil.GetPropertyCount(shader); i++)
                {
                    if (UnityEditor.ShaderUtil.GetPropertyType(shader, i) == UnityEditor.ShaderUtil.ShaderPropertyType.TexEnv)
                    {
                        string propertyName = UnityEditor.ShaderUtil.GetPropertyName(shader, i);
                        Texture texture = material.GetTexture(propertyName);
                        
                        if (texture != null && texture is Texture2D tex2D)
                        {
                            try
                            {
                                Texture2D readableTexture = MakeTextureReadable(tex2D);
                                byte[] pngData = readableTexture.EncodeToPNG();
                                
                                if (pngData != null && pngData.Length > 0)
                                {
                                    string textureName = string.IsNullOrEmpty(texture.name) ? $"texture_{textureCount}" : texture.name;
                                    string texturePath = System.IO.Path.Combine(destinationFolder, $"{textureName}.png");
                                    string fullPath = texturePath.Replace("Assets", Application.dataPath);
                                    
                                    System.IO.File.WriteAllBytes(fullPath, pngData);
                                    textureCount++;
                                    Debug.Log($"[FBXImporter] Extracted texture (fallback): {texturePath}");
                                }
                                
                                if (readableTexture != tex2D)
                                {
                                    Destroy(readableTexture);
                                }
                            }
                            catch (Exception texEx)
                            {
                                Debug.LogWarning($"[FBXImporter] Could not extract texture {texture.name}: {texEx.Message}");
                            }
                        }
                    }
                }
            }
        }
        
        if (textureCount > 0)
        {
            Debug.Log($"[FBXImporter] ✅ Extracted {textureCount} textures (fallback method)");
            UnityEditor.AssetDatabase.Refresh();
        }
        else
        {
            Debug.LogWarning($"[FBXImporter] No embedded textures found in {fbxAssetPath}");
        }
    }
    
    private void ExtractTexturesFromAsset(string assetPath)
    {
        // Get all sub-assets (including textures)
        UnityEngine.Object[] assets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(assetPath);
        
        // Create texture output folder if it doesn't exist
        if (!Directory.Exists(textureOutputFolder))
        {
            Directory.CreateDirectory(textureOutputFolder);
        }
        
        int textureIndex = 0;
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        
        foreach (UnityEngine.Object asset in assets)
        {
            if (asset is Texture2D texture)
            {
                // Save texture to animals folder
                SaveTextureToPNG(texture, $"texture_{timestamp}_{textureIndex}.png");
                textureIndex++;
            }
        }
        
        Debug.Log($"[FBXImporter] Extracted {textureIndex} textures to {textureOutputFolder}");
        
        if (textureIndex > 0)
        {
            UnityEditor.AssetDatabase.Refresh();
        }
    }
#endif
    
    /// <summary>
    /// Save a Texture2D to PNG file
    /// </summary>
    private void SaveTextureToPNG(Texture2D texture, string filename)
    {
        try
        {
            // Make texture readable if it isn't
            Texture2D readableTexture = MakeTextureReadable(texture);
            
            // Encode to PNG
            byte[] pngData = readableTexture.EncodeToPNG();
            
            // Save to file
            string filePath = Path.Combine(textureOutputFolder, filename);
            File.WriteAllBytes(filePath, pngData);
            
            Debug.Log($"[FBXImporter] Saved texture: {filePath}");
            
            // Clean up temporary texture if we created one
            if (readableTexture != texture)
            {
                Destroy(readableTexture);
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[FBXImporter] Failed to save texture {filename}: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Make a texture readable (copy if necessary)
    /// </summary>
    private Texture2D MakeTextureReadable(Texture2D texture)
    {
        // If texture is already readable, return it
        if (texture.isReadable)
        {
            return texture;
        }
        
        // Create a temporary RenderTexture to copy the texture
        RenderTexture tmp = RenderTexture.GetTemporary(
            texture.width,
            texture.height,
            0,
            RenderTextureFormat.ARGB32,
            RenderTextureReadWrite.sRGB
        );
        
        // Copy the texture to the RenderTexture
        Graphics.Blit(texture, tmp);
        
        // Read the RenderTexture into a new Texture2D
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = tmp;
        
        Texture2D readableTexture = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
        readableTexture.ReadPixels(new Rect(0, 0, tmp.width, tmp.height), 0, 0);
        readableTexture.Apply();
        
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(tmp);
        
        return readableTexture;
    }
    
    /// <summary>
    /// Create a simple placeholder model when FBX loading is not available
    /// </summary>
    private GameObject CreatePlaceholderModel(string fbxPath)
    {
        Debug.Log("[FBXImporter] Creating placeholder model (FBX loading not available in build)");
        
        GameObject placeholder = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        placeholder.name = $"Placeholder_{Path.GetFileNameWithoutExtension(fbxPath)}";
        
        // Add a colored material
        Material mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.8f, 0.6f, 0.4f); // Beige color
        placeholder.GetComponent<Renderer>().material = mat;
        
        // Scale it up a bit
        placeholder.transform.localScale = new Vector3(0.5f, 1f, 0.5f);
        
        return placeholder;
    }
}

