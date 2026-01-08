# 🎮 WxTemplate - Unity 微信小游戏开发模板

> 约定大于配置，一键初始化，开箱即用

## 快速开始

### 1. 一键初始化
**Unity 菜单** → **微信小游戏** → **初始化小游戏模板**

工具会自动配置：
- ✅ 颜色空间 → Gamma（解决兼容性问题）
- ✅ 关闭异常支持/调试符号（减少包体）
- ✅ 代码剥离 → High
- ✅ Brotli 压缩
- ✅ 微信 SDK 优化选项
- ✅ 创建 link.xml、BundleConfig、Bundles 目录

### 2. 打包资源
**Unity 菜单** → **微信小游戏** → **资源打包** → **一键打包**

### 3. 导出小游戏
**Unity 菜单** → **微信小游戏** → **转换小游戏**

---

## 目录结构

```
Assets/
├── Bundles/                    # 【资源目录】放这里会被打成 Bundle
│   ├── First/                  # 优先加载的资源
│   ├── UI/                     # UI 图片、图集
│   ├── Audio/                  # 音效、音乐
│   ├── Prefabs/                # 预制体
│   └── Config/                 # 配置文件
├── Resources/
│   └── BundleConfig.asset      # 资源加载配置
├── Scripts/
│   ├── BundleConfig.cs         # 配置类定义
│   ├── SimpleAssetLoader.cs    # 资源加载器
│   └── Editor/
│       ├── SimpleBundleBuilder.cs        # 打包工具
│       └── MiniGameTemplateInitializer.cs # 初始化工具
└── link.xml                    # 防止代码被剥离

AssetBundlesOutput/             # 【项目外】Bundle 输出目录
├── *.bundle                    # 各个 Bundle 文件
└── version.json                # 版本清单（含 hash）
```

---

## 资源加载

### 配置 CDN 地址

编辑 `Assets/Resources/BundleConfig.asset`：

| 字段 | 说明 | 示例 |
|------|------|------|
| CDN Base Url | Bundle 服务器地址 | `https://cdn.example.com/bundles/` |
| Preload Order | 预加载顺序 | `First`, `UI`, `Config` |
| Split Sub Folders | 是否拆分子文件夹 | ✅ 勾选 |
| Max Concurrent Downloads | 最大并发数 | 4 |

### 代码示例

```csharp
using UnityEngine;
using UnityEngine.UI;

public class GameLoader : MonoBehaviour
{
    public Image myImage;
    
    void Start()
    {
        // 方式1：预加载后使用（推荐）
        SimpleAssetLoader.Instance.StartPreload(
            onComplete: () => {
                // 预加载完成，开始游戏
                LoadGameResources();
            },
            onProgress: (p) => Debug.Log($"加载进度: {p * 100}%")
        );
    }
    
    void LoadGameResources()
    {
        // 加载资源
        SimpleAssetLoader.Instance.LoadAsset<Sprite>("ui", "icon_start",
            onSuccess: (sprite) => myImage.sprite = sprite,
            onError: (err) => Debug.LogError(err)
        );
    }
}
```

---

## 优化设置速查

### Unity Player Settings

| 设置 | 位置 | 推荐值 | 原因 |
|------|------|--------|------|
| Color Space | Other Settings | **Gamma** | WebGL 必须 |
| Exception Support | Other Settings | **None** | 减少约 0.5MB |
| Debug Symbols | Other Settings | **Off** | 发布时关闭 |
| Managed Stripping | Other Settings | **High** | 最大裁剪 |
| Compression Format | Publishing Settings | **Brotli** | 更高压缩率 |
| WebGL Template | Resolution | **Default** | 避免启动画面变形 |

### 微信 MiniGameConfig

| 设置 | 推荐值 | 说明 |
|------|--------|------|
| Il2CppOptimizeSize | ✅ 开启 | 优先优化大小 |
| profilingFuncs | ❌ 关闭 | 减少包体 |
| Webgl2 | ✅ 开启 | 更好性能 |
| fbslim | ✅ 开启 | 首包优化 |
| brotliMT | ❌ 关闭 | 避免内存不足 |
| CompressTexture | ✅ 开启 | 纹理压缩 |

---

## 打包规则

### 资源组织约定

```
Assets/Bundles/
├── First/              → first.bundle    # 优先加载
│   ├── 01_Common/      → first/01_common.bundle (若开启子文件夹拆分)
│   └── 02_Core/        → first/02_core.bundle
├── UI/                 → ui.bundle
├── Audio/              → audio.bundle
└── [自定义文件夹]/     → [文件夹名].bundle
```

### 子文件夹拆分

当 `Split Sub Folders = true` 时：

```
Assets/Bundles/First/
├── 01_Common/    → first/01_common.bundle
├── 02_Core/      → first/02_core.bundle
└── 03_Extra/     → first/03_extra.bundle
```

**加载顺序**：按字母顺序排列（01_Common → 02_Core → 03_Extra）

---

## 常见问题

### Q: 运行报错"Color Space' 不兼容"？
运行初始化工具，或手动：Player Settings → Other Settings → Color Space → Gamma

### Q: 启动画面变形？
Player Settings → Resolution → WebGL Template → **Default**（不要用 WXTemplate2022）

### Q: 代码剥离后报错？
编辑 `Assets/link.xml`，添加被剥离的程序集：
```xml
<linker>
    <assembly fullname="YourAssembly" preserve="all"/>
</linker>
```

### Q: AssetBundle 加载失败？
1. 检查 CDN 地址是否正确（末尾要有 `/`）
2. 检查跨域配置（CORS）
3. 查看微信开发者工具 Network 面板

### Q: 包体太大？
1. 移除不用的 Unity 模块（Physics、AI 等）
2. 减少内置资源，使用 AssetBundle 按需加载
3. 检查纹理压缩是否开启

---

## 菜单一览

| 菜单路径 | 功能 |
|---------|------|
| 微信小游戏 → 初始化小游戏模板 | 一键配置所有优化设置 |
| 微信小游戏 → 资源打包 → 一键打包 | 打包 Bundles 目录下的所有资源 |
| 微信小游戏 → 资源打包 → 查看配置 | 打开 BundleConfig 配置 |
| 微信小游戏 → 转换小游戏 | 导出微信小游戏（SDK 自带） |

---

## 版本信息

- **模板版本**: 1.0.0
- **Unity 版本**: 2021.3+ (LTS 推荐)
- **微信 SDK**: WX-WASM-SDK-V2

## 安装方式

### 方式 1：导入 UnityPackage（推荐）

1. 下载 `WxTemplate_v1.0.0.unitypackage`
2. Unity 中双击导入，或 Assets → Import Package → Custom Package
3. 菜单 → 微信小游戏 → 初始化小游戏模板

### 方式 2：克隆模板项目

直接使用本项目作为新项目的起点。

### 导出 Package

如果修改了模板想分享：菜单 → 微信小游戏 → **导出为 UnityPackage**

---

## 参考链接

- [微信小游戏官方文档](https://developers.weixin.qq.com/minigame/dev/guide/)
- [Unity WebGL 官方文档](https://docs.unity3d.com/Manual/webgl.html)
