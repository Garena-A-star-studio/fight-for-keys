# AI动物生成器 - 项目文档

## 📖 快速导航

### 🎯 主要文档

| 文档 | 说明 |
|------|------|
| **[项目文档总览.md](项目文档总览.md)** | 📘 项目入口，快速了解 |
| **[使用说明.md](使用说明.md)** | 📗 详细使用指南 |
| **[DEFAULT_MODELS_SETUP.md](DEFAULT_MODELS_SETUP.md)** | 📙 默认模型配置 |
| **[TRILIB_SETUP_COMPLETE.md](TRILIB_SETUP_COMPLETE.md)** | 📕 TriLib和打包配置 |

---

## 🎮 项目简介

Unity双人对战游戏，支持AI生成自定义角色模型。

### 核心功能
- ✅ AI文本生成3D角色（NUWA API）
- ✅ 双生成器系统（P1和P2独立生成）
- ✅ 运行时FBX加载（TriLib）
- ✅ 动态质量战斗系统
- ✅ Ragdoll物理效果
- ✅ 完美中文支持

---

## 🚀 5分钟快速开始

### 1. 创建UI
```
Unity菜单 → Tools → Setup AI Generator Canvas (Legacy UI - Chinese Support)
```

### 2. 设置默认模型（可选）
```
放置FBX到:
Assets/animals/default_P1/model.fbx
Assets/animals/default_P2/model.fbx

场景添加: DefaultModelsLoader 组件
```

### 3. 运行游戏
```
按Play ▶️ → 输入描述 → 点击"生成P1/P2" → 开始游戏！
```

---

## 📁 文件结构

```
Assets/Scripts/
├── 📖 项目文档总览.md              (主入口)
├── 📗 使用说明.md                  (详细指南)
├── 📙 DEFAULT_MODELS_SETUP.md      (默认模型)
├── 📕 TRILIB_SETUP_COMPLETE.md     (打包配置)
│
├── GeneratorUIControllerInstance_Legacy.cs    (生成器)
├── NuwaAPIManager.cs                          (API)
├── FBXRuntimeImporter.cs                      (FBX加载)
├── ModelSetupManager.cs                       (模型设置)
├── DefaultModelsLoader.cs                     (默认加载)
├── MassDisplayUI.cs                           (UI-质量)
├── DefeatUI.cs                                (UI-失败)
│
├── Character/
│   └── AllInOneAnimalController.cs            (角色控制)
│
└── Editor/
    └── AIGeneratorCanvasSetup_LegacyUI.cs     (UI工具)
```

---

## 🎯 控制方案

| 玩家 | 移动 | 攻击 | 抓取 | 跳跃 |
|------|------|------|------|------|
| **P1** | WASD | Q | E | Space |
| **P2** | ↑↓←→ | J | L | K |

---

## ⚙️ 系统要求

- **Unity**: 2022.3+ LTS
- **TriLib**: 2.x（打包必需）
- **API**: NUWA（需网络连接）

---

## 📝 常见问题

### Q: 按钮没反应？
**A**: 删除旧Canvas，重新运行设置工具

### Q: 打包后无法加载FBX？
**A**: 确认TriLib已安装，并添加 `TRILIB_AVAILABLE` 宏定义

### Q: 中文显示为方框？
**A**: 使用Legacy UI版本（带Chinese Support）

详细故障排除请查看 **[使用说明.md](使用说明.md)**

---

## 🎨 特色功能

### 质量战斗系统
- 初始质量10，范围3-30
- 攻击减少对手质量
- 质量影响速度和攻击力
- 质量<3时失败

### Ragdoll效果
- 失败后关节弹簧归零
- 自然物理倒地效果
- 保持真实物理反馈

### 双生成器
- P1和P2独立生成
- 支持并行生成
- 智能替换旧角色

---

## 📚 推荐阅读顺序

### 新用户
1. **项目文档总览.md** - 快速了解
2. **使用说明.md** - 详细操作
3. **DEFAULT_MODELS_SETUP.md** - 默认模型（可选）

### 打包发布
1. **TRILIB_SETUP_COMPLETE.md** - 配置TriLib
2. **使用说明.md** - 完整功能

---

## 🔧 技术栈

- Unity 2022.3 LTS
- TriLib 2.x (FBX加载)
- NUWA API (AI生成)
- Legacy UI (中文支持)
- C#

---

## 📊 项目状态

✅ **核心功能完成**
✅ **文档完善**
✅ **打包支持**
✅ **中文完美支持**

---

**开始您的AI角色生成之旅吧！** 🎮✨

