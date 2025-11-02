# 默认模型自动加载 - 使用说明

## 功能说明

在游戏启动时自动加载预置的默认P1和P2模型，玩家可以立即开始游戏。后续通过生成器生成新角色时，会自动替换这些默认模型。

## 文件结构

请按以下结构放置默认模型：

```
Assets/
└── animals/
    ├── default_P1/
    │   ├── model.fbx          ← P1默认模型
    │   └── material_0.png     ← P1纹理（如果FBX包含）
    └── default_P2/
        ├── model.fbx          ← P2默认模型
        └── material_0.png     ← P2纹理（如果FBX包含）
```

## 设置步骤

### 1. 准备默认模型

将您的默认FBX模型放到指定位置：
- **P1默认模型**: `Assets/animals/default_P1/model.fbx`
- **P2默认模型**: `Assets/animals/default_P2/model.fbx`

### 2. 在场景中添加加载器

**方法1: 创建新的GameObject（推荐）**

1. 在Hierarchy中右键 → Create Empty
2. 命名为 `DefaultModelsLoader`
3. 在Inspector中点击 `Add Component`
4. 搜索并添加 `DefaultModelsLoader` 组件

**方法2: 添加到现有GameObject**

可以添加到任何持久化的GameObject上，比如：
- 添加到 `GeneratorManagers` GameObject
- 添加到 `Main Camera`
- 添加到专门的 `GameManager`

### 3. 配置组件

在Inspector中配置 `DefaultModelsLoader` 组件：

```
┌─ Default Models Loader ───────────────┐
│ Default Model Paths                   │
│   Default P1 Path:                    │
│   ├─ Assets/animals/default_P1/model.fbx │
│   Default P2 Path:                    │
│   └─ Assets/animals/default_P2/model.fbx │
│                                       │
│ Auto Load Settings                    │
│   ☑ Load On Start                    │
└───────────────────────────────────────┘
```

**参数说明**:
- **Default P1 Path**: P1默认模型的路径
- **Default P2 Path**: P2默认模型的路径
- **Load On Start**: 勾选后游戏启动时自动加载

### 4. 保存场景

`Ctrl + S` 保存场景

## 工作流程

### 游戏启动流程

```
1. 游戏开始
   ↓
2. DefaultModelsLoader.Start()
   ↓
3. 加载 default_P1/model.fbx
   ├─ 使用 FBXRuntimeImporter 加载FBX
   ├─ 使用 ModelSetupManager 设置组件
   └─ 注册为 PlayerType.Player1
   ↓
4. 加载 default_P2/model.fbx
   ├─ 使用 FBXRuntimeImporter 加载FBX
   ├─ 使用 ModelSetupManager 设置组件
   └─ 注册为 PlayerType.Player2
   ↓
5. 完成！玩家可以开始游戏
```

### 生成新角色流程

```
1. 玩家点击 "生成P1"
   ↓
2. API生成新模型
   ↓
3. ModelSetupManager.ReplaceExistingPlayer(Player1)
   ├─ 查找现有P1（默认模型）
   ├─ 销毁旧P1及其UI组件
   └─ 加载新P1模型
   ↓
4. 新P1替换默认P1 ✅
```

## 日志输出

### 成功加载

```
[DefaultLoader] Managers initialized
[DefaultLoader] Starting to load default models...
[DefaultLoader] Loading P1 from: C:\...\Assets\animals\default_P1\model.fbx

[FBXImporter] Loading FBX from: ...
[FBXImporter] ✅ Successfully loaded FBX with TriLib: model
[ModelSetup] Setting up model: DefaultModel_P1 as Player1
[ModelSetup] ✅ Set as Player1
[DefaultLoader] ✅ P1 default model loaded successfully

[DefaultLoader] Loading P2 from: ...
[FBXImporter] ✅ Successfully loaded FBX with TriLib: model
[ModelSetup] ✅ Set as Player2
[DefaultLoader] ✅ P2 default model loaded successfully

[DefaultLoader] ✅ All default models loaded! Ready to play.
```

### 文件不存在

```
[DefaultLoader] ❌ Default model not found: C:\...\Assets\animals\default_P1\model.fbx
[DefaultLoader] ⚠️ Failed to load P1 default model
```

## 自定义路径

如果您的默认模型在其他位置，可以修改路径：

### 在Inspector中修改

直接在组件的 `Default P1 Path` 和 `Default P2 Path` 字段中修改。

### 在代码中修改

```csharp
DefaultModelsLoader loader = GetComponent<DefaultModelsLoader>();
loader.defaultP1Path = "Assets/MyModels/character_p1.fbx";
loader.defaultP2Path = "Assets/MyModels/character_p2.fbx";
loader.LoadDefaultModelsManually();
```

## 高级用法

### 禁用自动加载

如果想手动控制加载时机：

1. 取消勾选 `Load On Start`
2. 在需要时调用：
```csharp
DefaultModelsLoader loader = FindObjectOfType<DefaultModelsLoader>();
loader.LoadDefaultModelsManually();
```

### 加载完成回调

如果需要在模型加载完成后执行某些操作，可以修改 `DefaultModelsLoader.cs`：

```csharp
public System.Action onDefaultModelsLoaded; // 添加回调

// 在LoadDefaultModels()的最后
if (p1Success && p2Success)
{
    onDefaultModelsLoaded?.Invoke(); // 触发回调
}
```

使用：
```csharp
loader.onDefaultModelsLoaded = () => {
    Debug.Log("默认模型加载完成！开始游戏！");
    // 显示游戏UI、播放音效等
};
```

## 注意事项

### 1. 执行顺序

`DefaultModelsLoader.cs.meta` 中设置了 `executionOrder: -100`，确保在其他脚本之前执行。

### 2. Editor vs Build

- **Editor**: 使用 `AssetDatabase` 加载（如果没有TriLib）
- **Build**: 需要 TriLib 或者将默认模型打包成AssetBundle

### 3. 路径兼容性

路径支持以下格式：
- `Assets/animals/default_P1/model.fbx` ✅
- `Assets\animals\default_P1\model.fbx` ✅
- `C:\Full\Path\To\model.fbx` ✅（绝对路径）

### 4. 性能考虑

默认模型在启动时加载，会增加初始加载时间。如果模型很大：
- 考虑使用低多边形版本作为默认模型
- 或者显示加载画面

## 故障排除

### 问题1: 找不到默认模型

**症状**:
```
[DefaultLoader] ❌ Default model not found: ...
```

**解决**:
1. 检查文件路径是否正确
2. 确认 `model.fbx` 文件确实存在
3. 检查文件名大小写（区分大小写）

### 问题2: 加载失败

**症状**:
```
[DefaultLoader] ❌ Failed to load P1: ...
```

**解决**:
1. 检查FBX文件是否损坏
2. 确认TriLib已安装并添加 `TRILIB_AVAILABLE` 宏
3. 查看完整的错误日志

### 问题3: 模型加载但没有显示

**检查**:
1. 检查模型的Transform位置
2. 确认Camera能看到模型
3. 检查材质和纹理是否正确

### 问题4: 生成新角色时默认模型没有被替换

**检查**:
1. 确认 `ModelSetupManager.ReplaceExistingPlayer()` 被调用
2. 检查PlayerType是否匹配
3. 查看Console日志中的替换信息

## 完整示例场景设置

```
Hierarchy:
├─ Main Camera
├─ Directional Light
├─ EventSystem
├─ GeneratorCanvas_Dual_Legacy
│  ├─ P1_GeneratorPanel
│  └─ P2_GeneratorPanel
├─ GeneratorManagers
│  ├─ NuwaAPIManager
│  ├─ FBXRuntimeImporter
│  └─ ModelSetupManager
└─ DefaultModelsLoader ← 添加这个！
   └─ DefaultModelsLoader (Script)
       ├─ Default P1 Path: Assets/animals/default_P1/model.fbx
       ├─ Default P2 Path: Assets/animals/default_P2/model.fbx
       └─ ☑ Load On Start
```

## 测试清单

- [ ] 默认模型文件已放置在正确位置
- [ ] DefaultModelsLoader组件已添加到场景
- [ ] 路径配置正确
- [ ] Load On Start已勾选
- [ ] 按Play运行游戏
- [ ] 检查Console日志，确认加载成功
- [ ] 确认P1和P2模型出现在场景中
- [ ] 测试生成新P1，确认替换旧的
- [ ] 测试生成新P2，确认替换旧的

## 总结

✅ **默认模型加载器已创建**
✅ **支持自动加载启动模型**
✅ **完全兼容现有生成和替换系统**
✅ **简单易用，只需配置路径**

现在您的游戏可以：
1. 启动时立即可玩（有默认角色）
2. 通过生成器替换为AI生成的角色
3. 保持流畅的游戏体验

祝使用愉快！🎮

