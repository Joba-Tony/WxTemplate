#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// AssetBundle 打包工具
/// 基于 BundleConfig 配置进行打包，支持自定义文件夹
/// </summary>
public static class SimpleBundleBuilder
{
    private const string BUNDLES_ROOT = "Assets/Bundles";

    #region ========== 菜单：资源打包 ==========

    [MenuItem("微信小游戏/资源打包/一键打包", false, 10)]
    public static void BuildAllBundles()
    {
        var config = BundleConfig.GetOrCreateConfig();
        
        EnsureBundleFoldersExist(config);
        var bundleBuilds = ScanBundleFolders(config);

        if (bundleBuilds.Count == 0)
        {
            string folders = string.Join("\n", config.bundleFolders.Select(f => $"  • Assets/Bundles/{f.folderName}/"));
            EditorUtility.DisplayDialog("提示",
                $"没有找到可打包的资源。\n\n请将资源放到以下文件夹：\n{folders}\n\n可在配置中添加更多文件夹。",
                "确定");
            return;
        }

        string outputPath = GetOutputPath(config);
        if (!Directory.Exists(outputPath))
        {
            Directory.CreateDirectory(outputPath);
        }

        try
        {
            EditorUtility.DisplayProgressBar("打包中", "正在打包 AssetBundle...", 0.5f);

            var manifest = BuildPipeline.BuildAssetBundles(
                outputPath,
                bundleBuilds.ToArray(),
                BuildAssetBundleOptions.ChunkBasedCompression,
                BuildTarget.WebGL
            );

            EditorUtility.ClearProgressBar();

            if (manifest != null)
            {
                GenerateVersionFile(config, bundleBuilds, outputPath);
                GenerateUploadGuide(config, outputPath);

                bool openFolder = EditorUtility.DisplayDialog("✅ 打包成功",
                    $"共打包 {bundleBuilds.Count} 个 Bundle\n\n" +
                    $"输出目录：{outputPath}\n\n" +
                    "已生成 UPLOAD_GUIDE.md 上传指南",
                    "打开目录", "关闭");

                if (openFolder)
                {
                    EditorUtility.RevealInFinder(outputPath);
                }
            }
            else
            {
                EditorUtility.DisplayDialog("打包失败", "请查看 Console 日志", "确定");
            }
        }
        catch (System.Exception e)
        {
            EditorUtility.ClearProgressBar();
            Debug.LogError($"[SimpleBundleBuilder] 打包异常: {e.Message}\n{e.StackTrace}");
            EditorUtility.DisplayDialog("打包异常", e.Message, "确定");
        }
    }

    [MenuItem("微信小游戏/资源打包/打开输出目录", false, 11)]
    public static void OpenOutputFolder()
    {
        var config = BundleConfig.GetOrCreateConfig();
        string outputPath = GetOutputPath(config);

        if (Directory.Exists(outputPath))
        {
            EditorUtility.RevealInFinder(outputPath);
        }
        else
        {
            EditorUtility.DisplayDialog("提示", "输出目录不存在，请先执行打包", "确定");
        }
    }

    [MenuItem("微信小游戏/资源打包/清空输出目录", false, 12)]
    public static void ClearOutputFolder()
    {
        var config = BundleConfig.GetOrCreateConfig();
        string outputPath = GetOutputPath(config);

        if (!Directory.Exists(outputPath))
        {
            EditorUtility.DisplayDialog("提示", "输出目录不存在", "确定");
            return;
        }

        if (EditorUtility.DisplayDialog("确认", $"确定要清空输出目录吗？\n\n{outputPath}", "确定", "取消"))
        {
            Directory.Delete(outputPath, true);
            Directory.CreateDirectory(outputPath);
            Debug.Log("[SimpleBundleBuilder] 输出目录已清空");
        }
    }

    // 分隔线后的配置菜单
    [MenuItem("微信小游戏/资源打包/编辑打包配置", false, 30)]
    public static void SelectConfig()
    {
        var config = BundleConfig.GetOrCreateConfig();
        Selection.activeObject = config;
        EditorGUIUtility.PingObject(config);
    }

    [MenuItem("微信小游戏/资源打包/初始化资源文件夹", false, 121)]
    public static void InitializeFolders()
    {
        var config = BundleConfig.GetOrCreateConfig();
        EnsureBundleFoldersExist(config);
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("完成", "资源文件夹已根据配置初始化", "确定");
    }

    #endregion

    #region ========== 内部方法 ==========

    private static string GetOutputPath(BundleConfig config)
    {
        return Path.Combine(Directory.GetParent(Application.dataPath).FullName, config.outputFolderName);
    }

    private static void EnsureBundleFoldersExist(BundleConfig config)
    {
        if (!Directory.Exists(BUNDLES_ROOT))
        {
            Directory.CreateDirectory(BUNDLES_ROOT);
        }

        foreach (var folder in config.bundleFolders)
        {
            string path = Path.Combine(BUNDLES_ROOT, folder.folderName);
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
                File.WriteAllText(Path.Combine(path, ".gitkeep"), "");
                Debug.Log($"[SimpleBundleBuilder] 创建文件夹: {path}");
            }
        }

        AssetDatabase.Refresh();
    }

    private static List<AssetBundleBuild> ScanBundleFolders(BundleConfig config)
    {
        var builds = new List<AssetBundleBuild>();

        if (!Directory.Exists(BUNDLES_ROOT))
        {
            return builds;
        }

        // 扫描配置中的文件夹
        foreach (var folderConfig in config.bundleFolders)
        {
            string folderPath = Path.Combine(BUNDLES_ROOT, folderConfig.folderName);
            if (!Directory.Exists(folderPath)) continue;

            // 子文件夹拆分模式
            if (folderConfig.splitSubFolders)
            {
                // 先收集根目录的资源（不递归）
                var rootAssets = CollectAssetsInFolder(folderPath, false);
                if (rootAssets.Count > 0)
                {
                    string bundleName = folderConfig.folderName.ToLower() + ".bundle";
                    builds.Add(new AssetBundleBuild
                    {
                        assetBundleName = bundleName,
                        assetNames = rootAssets.ToArray()
                    });
                    Debug.Log($"[SimpleBundleBuilder] '{folderConfig.folderName}' (根目录): {rootAssets.Count} 个资源 → {bundleName}");
                }

                // 每个子文件夹单独打包
                foreach (var subDir in Directory.GetDirectories(folderPath))
                {
                    string subFolderName = Path.GetFileName(subDir);
                    if (subFolderName.StartsWith(".")) continue;

                    var subAssets = CollectAssetsInFolder(subDir, true);
                    if (subAssets.Count > 0)
                    {
                        // Bundle 命名: ui_common.bundle, ui_shop.bundle
                        string bundleName = $"{folderConfig.folderName}_{subFolderName}".ToLower() + ".bundle";
                        builds.Add(new AssetBundleBuild
                        {
                            assetBundleName = bundleName,
                            assetNames = subAssets.ToArray()
                        });
                        Debug.Log($"[SimpleBundleBuilder] '{folderConfig.folderName}/{subFolderName}': {subAssets.Count} 个资源 → {bundleName}");
                    }
                }
            }
            else
            {
                // 常规模式：整个文件夹打成一个 Bundle
                var assets = CollectAssetsInFolder(folderPath, true);
                if (assets.Count > 0)
                {
                    string bundleName = folderConfig.folderName.ToLower() + ".bundle";
                    builds.Add(new AssetBundleBuild
                    {
                        assetBundleName = bundleName,
                        assetNames = assets.ToArray()
                    });
                    Debug.Log($"[SimpleBundleBuilder] '{folderConfig.folderName}': {assets.Count} 个资源 → {bundleName}");
                }
            }
        }

        // 扫描未在配置中的额外文件夹
        var configuredFolders = config.bundleFolders.Select(f => f.folderName.ToLower()).ToHashSet();
        foreach (var dir in Directory.GetDirectories(BUNDLES_ROOT))
        {
            string folderName = Path.GetFileName(dir);
            if (folderName.StartsWith(".") || configuredFolders.Contains(folderName.ToLower()))
                continue;

            var assets = CollectAssetsInFolder(dir, true);
            if (assets.Count > 0)
            {
                string bundleName = folderName.ToLower() + ".bundle";
                builds.Add(new AssetBundleBuild
                {
                    assetBundleName = bundleName,
                    assetNames = assets.ToArray()
                });
                Debug.Log($"[SimpleBundleBuilder] 额外分组 '{folderName}': {assets.Count} 个资源 → {bundleName}");
            }
        }

        return builds;
    }

    private static List<string> CollectAssetsInFolder(string folderPath, bool includeSubFolders)
    {
        var assets = new List<string>();
        var searchOption = includeSubFolders ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        var files = Directory.GetFiles(folderPath, "*.*", searchOption);

        foreach (var file in files)
        {
            if (file.EndsWith(".meta") || Path.GetFileName(file).StartsWith("."))
                continue;

            string assetPath = file.Replace("\\", "/");
            if (!assetPath.StartsWith("Assets/"))
            {
                int idx = assetPath.IndexOf("Assets/");
                if (idx >= 0) assetPath = assetPath.Substring(idx);
            }

            if (AssetDatabase.LoadAssetAtPath<Object>(assetPath) != null)
            {
                assets.Add(assetPath);
            }
        }

        return assets;
    }

    private static void GenerateVersionFile(BundleConfig config, List<AssetBundleBuild> builds, string outputPath)
    {
        var versionInfo = new VersionInfo
        {
            version = System.DateTime.Now.ToString("yyyyMMddHHmmss"),
            buildTime = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            cdnRoot = config.cdnRoot,
            bundles = new List<BundleInfo>()
        };

        foreach (var build in builds)
        {
            string bundlePath = Path.Combine(outputPath, build.assetBundleName);
            if (File.Exists(bundlePath))
            {
                var fileInfo = new FileInfo(bundlePath);
                versionInfo.bundles.Add(new BundleInfo
                {
                    name = build.assetBundleName,
                    size = fileInfo.Length,
                    hash = ComputeMD5(bundlePath),
                    assetCount = build.assetNames.Length
                });
            }
        }

        string json = JsonUtility.ToJson(versionInfo, true);
        File.WriteAllText(Path.Combine(outputPath, "version.json"), json);
        Debug.Log("[SimpleBundleBuilder] 版本文件已生成: version.json");
    }

    private static void GenerateUploadGuide(BundleConfig config, string outputPath)
    {
        string guide = $@"# AssetBundle 上传指南

## 📦 打包信息

- **打包时间**: {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}
- **CDN 地址**: {config.cdnRoot}

---

## 🚀 上传步骤

### 第一步：上传文件到 CDN

将 **此目录下** 的以下文件上传到你的 CDN 服务器：

**✅ 需要上传：**
- 所有 `.bundle` 文件
- `version.json`

**❌ 不需要上传：**
- `{config.outputFolderName}` (Unity manifest 文件)
- `{config.outputFolderName}.manifest`
- `UPLOAD_GUIDE.md`

上传后的 CDN 目录结构：
```
{config.cdnRoot}/
├── ui.bundle
├── audio.bundle
├── prefabs.bundle
├── config.bundle
├── version.json
└── ... (其他 bundle)
```

### 第二步：配置 CORS（跨域）

在 CDN 或服务器上配置允许跨域访问：

```
Access-Control-Allow-Origin: *
Access-Control-Allow-Methods: GET
```

### 第三步：在 Unity 中配置 CDN 地址

**方法 A：通过配置文件（推荐）**
1. 菜单 `微信小游戏 → 资源打包 → 编辑打包配置`
2. 修改 `CDN Root` 为你的实际 CDN 地址

**方法 B：通过 SimpleAssetLoader 组件**
1. 在场景中找到挂载了 `SimpleAssetLoader` 的物体
2. 修改 `cdnRoot` 字段

**方法 C：通过代码**
```csharp
SimpleAssetLoader.Instance.cdnRoot = ""{config.cdnRoot}"";
```

---

## ☁️ 常见 CDN 服务

| 服务商 | 说明 | 推荐度 |
|--------|------|--------|
| 腾讯云 COS | 微信生态，延迟低 | ⭐⭐⭐⭐⭐ |
| 阿里云 OSS | 稳定可靠 | ⭐⭐⭐⭐ |
| 七牛云 | 有免费额度 | ⭐⭐⭐ |

---

## ✅ 测试

上传完成后，在浏览器中访问：

```
{config.cdnRoot}/version.json
```

如果能正常返回 JSON 内容，说明配置成功！
";

        File.WriteAllText(Path.Combine(outputPath, "UPLOAD_GUIDE.md"), guide);
    }

    private static string ComputeMD5(string filePath)
    {
        using (var md5 = System.Security.Cryptography.MD5.Create())
        using (var stream = File.OpenRead(filePath))
        {
            var hash = md5.ComputeHash(stream);
            return System.BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }
    }

    #endregion

    #region ========== 数据类 ==========

    [System.Serializable]
    private class VersionInfo
    {
        public string version;
        public string buildTime;
        public string cdnRoot;
        public List<BundleInfo> bundles;
    }

    [System.Serializable]
    private class BundleInfo
    {
        public string name;
        public long size;
        public string hash;
        public int assetCount;
    }

    #endregion
}
#endif
