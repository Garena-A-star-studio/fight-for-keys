using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 玩家KEY管理器（单例）
/// 管理每个玩家获得的字母KEY，处理KEY的获得、消耗、查询
/// </summary>
public class PlayerKeyManager : MonoBehaviour
{
    private static PlayerKeyManager instance;
    public static PlayerKeyManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<PlayerKeyManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("PlayerKeyManager");
                    instance = go.AddComponent<PlayerKeyManager>();
                }
            }
            return instance;
        }
    }

    [Header("Debug")]
    [SerializeField] private bool debugMode = true;

    // 每个玩家拥有的字母KEY列表（支持重复）
    private Dictionary<PlayerType, List<char>> playerKeys = new Dictionary<PlayerType, List<char>>();
    
    // 每个玩家已使用的字母KEY集合（用于追踪）
    private Dictionary<PlayerType, HashSet<char>> usedKeys = new Dictionary<PlayerType, HashSet<char>>();

    // 所有可用字母（A-Z）
    private readonly char[] allLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray();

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

        // 初始化两个玩家的KEY列表
        playerKeys[PlayerType.Player1] = new List<char>();
        playerKeys[PlayerType.Player2] = new List<char>();
        usedKeys[PlayerType.Player1] = new HashSet<char>();
        usedKeys[PlayerType.Player2] = new HashSet<char>();
    }

    /// <summary>
    /// 直接添加字母KEY（用于KEY选择UI，支持重复添加）
    /// </summary>
    /// <param name="player">玩家类型</param>
    /// <param name="key">要添加的字母</param>
    public void AddKeyDirectly(PlayerType player, char key)
    {
        if (!playerKeys.ContainsKey(player))
        {
            playerKeys[player] = new List<char>();
        }

        char upperKey = char.ToUpper(key);
        
        // 允许重复添加
        playerKeys[player].Add(upperKey);
        
        if (debugMode)
        {
            Debug.Log($"[PlayerKeyManager] {player} 添加字母KEY: {upperKey}");
            Debug.Log($"[PlayerKeyManager] {player} 当前拥有: {GetAvailableKeysString(player)}");
        }
    }

    /// <summary>
    /// 给玩家分配指定数量的随机字母KEY
    /// </summary>
    /// <param name="player">玩家类型</param>
    /// <param name="count">分配数量</param>
    public void AwardKeys(PlayerType player, int count)
    {
        if (!playerKeys.ContainsKey(player))
        {
            playerKeys[player] = new List<char>();
        }

        // 获取当前未拥有的字母（使用HashSet去重检查）
        HashSet<char> ownedSet = new HashSet<char>(playerKeys[player]);
        List<char> availableLetters = allLetters.Where(letter => !ownedSet.Contains(letter)).ToList();

        if (availableLetters.Count < count)
        {
            Debug.LogWarning($"[PlayerKeyManager] 可用字母不足！需要 {count} 个，但只有 {availableLetters.Count} 个可用");
            count = availableLetters.Count;
        }

        // 随机选择字母
        HashSet<char> awardedKeys = new HashSet<char>();
        while (awardedKeys.Count < count && availableLetters.Count > 0)
        {
            int randomIndex = Random.Range(0, availableLetters.Count);
            char selectedLetter = availableLetters[randomIndex];
            awardedKeys.Add(selectedLetter);
            availableLetters.RemoveAt(randomIndex);
        }

        // 添加到玩家KEY列表
        foreach (char key in awardedKeys)
        {
            playerKeys[player].Add(key);
        }

        if (debugMode)
        {
            string keysString = string.Join(", ", awardedKeys.OrderBy(c => c));
            Debug.Log($"[PlayerKeyManager] {player} 获得 {count} 个字母KEY: {keysString}");
            Debug.Log($"[PlayerKeyManager] {player} 当前拥有: {GetAvailableKeysString(player)}");
        }
    }

    /// <summary>
    /// 消耗玩家的一个字母KEY
    /// </summary>
    /// <param name="player">玩家类型</param>
    /// <param name="key">要消耗的字母</param>
    /// <returns>是否成功消耗</returns>
    public bool ConsumeKey(PlayerType player, char key)
    {
        if (!playerKeys.ContainsKey(player))
        {
            return false;
        }

        char upperKey = char.ToUpper(key);

        // 从列表中移除第一个匹配的字母
        if (playerKeys[player].Contains(upperKey))
        {
            playerKeys[player].Remove(upperKey);
            
            if (!usedKeys.ContainsKey(player))
            {
                usedKeys[player] = new HashSet<char>();
            }
            usedKeys[player].Add(upperKey);

            if (debugMode)
            {
                Debug.Log($"[PlayerKeyManager] {player} 消耗字母KEY: {upperKey}");
                Debug.Log($"[PlayerKeyManager] {player} 剩余KEY: {GetAvailableKeysString(player)}");
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// 消耗玩家字符串中使用的所有字母KEY
    /// </summary>
    /// <param name="player">玩家类型</param>
    /// <param name="text">文本内容</param>
    /// <returns>成功消耗的字母列表</returns>
    public List<char> ConsumeKeysFromText(PlayerType player, string text)
    {
        List<char> consumedKeys = new List<char>();

        // 统计每个字母出现的次数
        Dictionary<char, int> letterCounts = new Dictionary<char, int>();
        foreach (char c in text)
        {
            if (char.IsLetter(c))
            {
                char upper = char.ToUpper(c);
                if (letterCounts.ContainsKey(upper))
                {
                    letterCounts[upper]++;
                }
                else
                {
                    letterCounts[upper] = 1;
                }
            }
        }

        // 按顺序消耗字母（支持重复）
        foreach (char c in text)
        {
            if (char.IsLetter(c))
            {
                char upper = char.ToUpper(c);
                if (ConsumeKey(player, upper))
                {
                    consumedKeys.Add(upper);
                }
            }
        }

        return consumedKeys;
    }

    /// <summary>
    /// 检查玩家是否拥有指定的字母KEY（至少一个）
    /// </summary>
    /// <param name="player">玩家类型</param>
    /// <param name="key">字母</param>
    /// <returns>是否拥有</returns>
    public bool HasKey(PlayerType player, char key)
    {
        if (!playerKeys.ContainsKey(player))
        {
            return false;
        }

        return playerKeys[player].Contains(char.ToUpper(key));
    }

    /// <summary>
    /// 获取玩家当前可用的字母KEY列表（支持重复）
    /// </summary>
    /// <param name="player">玩家类型</param>
    /// <returns>可用字母列表</returns>
    public List<char> GetAvailableKeys(PlayerType player)
    {
        if (!playerKeys.ContainsKey(player))
        {
            return new List<char>();
        }

        return new List<char>(playerKeys[player]);
    }

    /// <summary>
    /// 获取玩家可用字母的字符串表示（按字母顺序排序：A-Z）
    /// </summary>
    /// <param name="player">玩家类型</param>
    /// <returns>字母字符串，如 "ABC" 或 "AAA"</returns>
    public string GetAvailableKeysString(PlayerType player)
    {
        var keys = GetAvailableKeys(player);
        if (keys.Count == 0)
        {
            return "(无)";
        }

        // 按字母顺序排序（A-Z）
        return string.Join("", keys.OrderBy(c => c));
    }

    /// <summary>
    /// 获取玩家可用字母的数量
    /// </summary>
    /// <param name="player">玩家类型</param>
    /// <returns>字母数量</returns>
    public int GetAvailableKeyCount(PlayerType player)
    {
        if (!playerKeys.ContainsKey(player))
        {
            return 0;
        }

        return playerKeys[player].Count;
    }

    /// <summary>
    /// 验证文本是否只包含玩家拥有的字母（支持重复使用）
    /// </summary>
    /// <param name="player">玩家类型</param>
    /// <param name="text">文本内容</param>
    /// <returns>是否有效</returns>
    public bool ValidateText(PlayerType player, string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        if (!playerKeys.ContainsKey(player))
        {
            return false;
        }

        // 创建可用字母的副本列表（支持重复）
        List<char> availableKeys = new List<char>(playerKeys[player]);

        foreach (char c in text)
        {
            if (char.IsLetter(c))
            {
                char upper = char.ToUpper(c);
                // 检查是否拥有该字母
                if (!availableKeys.Contains(upper))
                {
                    return false;
                }
                // 使用后从可用列表中移除（移除第一个匹配的）
                availableKeys.Remove(upper);
            }
            // 非字母字符（空格、标点等）允许通过
        }

        return true;
    }

    /// <summary>
    /// 过滤文本，只保留玩家拥有的字母（支持重复使用）
    /// </summary>
    /// <param name="player">玩家类型</param>
    /// <param name="text">原始文本</param>
    /// <returns>过滤后的文本</returns>
    public string FilterText(PlayerType player, string text)
    {
        if (!playerKeys.ContainsKey(player))
        {
            return "";
        }

        // 创建可用字母的副本列表（支持重复）
        List<char> availableKeys = new List<char>(playerKeys[player]);
        System.Text.StringBuilder filtered = new System.Text.StringBuilder();

        foreach (char c in text)
        {
            if (char.IsLetter(c))
            {
                char upper = char.ToUpper(c);
                // 只有当玩家拥有该字母时，才添加到结果中
                if (availableKeys.Contains(upper))
                {
                    filtered.Append(c);
                    availableKeys.Remove(upper); // 使用后从可用列表中移除（移除第一个匹配的）
                }
            }
            else
            {
                // 保留非字母字符（空格、标点等）
                filtered.Append(c);
            }
        }

        return filtered.ToString();
    }
    
    /// <summary>
    /// 获取剩余可用字母（扣除已输入的字母，支持重复）
    /// </summary>
    /// <param name="player">玩家类型</param>
    /// <param name="inputText">已输入的文本</param>
    /// <returns>剩余可用字母列表</returns>
    public List<char> GetRemainingKeys(PlayerType player, string inputText)
    {
        if (!playerKeys.ContainsKey(player))
        {
            return new List<char>();
        }

        // 创建可用字母的副本列表
        List<char> remainingKeys = new List<char>(playerKeys[player]);

        // 从已输入的文本中移除已使用的字母（移除第一个匹配的）
        foreach (char c in inputText)
        {
            if (char.IsLetter(c))
            {
                char upper = char.ToUpper(c);
                remainingKeys.Remove(upper);
            }
        }

        return remainingKeys;
    }
    
    /// <summary>
    /// 获取剩余可用字母的字符串表示（按字母顺序排序：A-Z）
    /// </summary>
    /// <param name="player">玩家类型</param>
    /// <param name="inputText">已输入的文本</param>
    /// <returns>剩余字母字符串，如 "ABC" 或 "AAA"</returns>
    public string GetRemainingKeysString(PlayerType player, string inputText)
    {
        var remainingKeys = GetRemainingKeys(player, inputText);
        if (remainingKeys.Count == 0)
        {
            return "(无)";
        }

        // 按字母顺序排序（A-Z）
        return string.Join("", remainingKeys.OrderBy(c => c));
    }
    
    /// <summary>
    /// 获取剩余可用字母的数量
    /// </summary>
    /// <param name="player">玩家类型</param>
    /// <param name="inputText">已输入的文本</param>
    /// <returns>剩余字母数量</returns>
    public int GetRemainingKeyCount(PlayerType player, string inputText)
    {
        return GetRemainingKeys(player, inputText).Count;
    }

    /// <summary>
    /// 重置玩家的所有KEY（用于测试或重置游戏）
    /// </summary>
    /// <param name="player">玩家类型</param>
    public void ResetKeys(PlayerType player)
    {
        if (playerKeys.ContainsKey(player))
        {
            playerKeys[player].Clear();
        }
        if (usedKeys.ContainsKey(player))
        {
            usedKeys[player].Clear();
        }

        if (debugMode)
        {
            Debug.Log($"[PlayerKeyManager] {player} 的KEY已重置");
        }
    }

    /// <summary>
    /// 重置所有玩家的KEY
    /// </summary>
    public void ResetAllKeys()
    {
        ResetKeys(PlayerType.Player1);
        ResetKeys(PlayerType.Player2);
    }
}

