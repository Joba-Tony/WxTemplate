#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// 导出 Unity Package 工具
/// 将微信小游戏模板导出为 .unitypackage 文件
/// </summary>
public static class PackageExporter
{
    private const string PACKAGE_NAME = "WxTemplate";
    private const string PACKAGE_VERSION = "1.0.0";

    [MenuItem("微信小游戏/导出为 UnityPackage", false, 200)]
    public static void ExportPackage()
    {
        // 要导出的资源路径
        List<string> exportPaths = new List<string>
        {
            // 核心脚本
            "Assets/Scripts/BundleConfig.cs",
            "Assets/Scripts/SimpleAssetLoader.cs",
            "Assets/Scripts/LoaderExample.cs",
            
            // Editor 工具
            "Assets/Scripts/Editor/SimpleBundleBuilder.cs",
            "Assets/Scripts/Editor/MiniGameTemplateInitializer.cs",
            "Assets/Scripts/Editor/PackageExporter.cs",
            
            // link.xml
            "Assets/link.xml",
            
            // Bundles 目录结构（需要 .gitkeep 文件）
            "Assets/Bundles",
        };

        // 过滤存在的路径
        List<string> validPaths = new List<string>();
        foreach (string path in exportPaths)
        {
            if (File.Exists(path) || Directory.Exists(path))
            {
                validPaths.Add(path);
            }
            else
            {
                Debug.LogWarning($"[PackageExporter] 跳过不存在的路径: {path}");
            }
        }

        if (validPaths.Count == 0)
        {
            EditorUtility.DisplayDialog("导出失败", "没有找到可导出的文件", "确定");
            return;
        }

        // 确保 Bundles 目录下有占位文件（空文件夹不会被导出）
        EnsureFolderPlaceholders();

        // 选择保存路径
        string defaultName = $"{PACKAGE_NAME}_v{PACKAGE_VERSION}.unitypackage";
        string savePath = EditorUtility.SaveFilePanel(
            "导出 UnityPackage",
            GetDesktopPath(),
            defaultName,
            "unitypackage"
        );

        if (string.IsNullOrEmpty(savePath))
        {
            return; // 用户取消
        }

        try
        {
            EditorUtility.DisplayProgressBar("导出中", "正在打包...", 0.5f);

            AssetDatabase.ExportPackage(
                validPaths.ToArray(),
                savePath,
                ExportPackageOptions.Recurse | ExportPackageOptions.IncludeDependencies
            );

            EditorUtility.ClearProgressBar();

            bool openFolder = EditorUtility.DisplayDialog(
                "✅ 导出成功",
                $"已导出到:\n{savePath}\n\n共包含 {validPaths.Count} 个资源路径",
                "打开文件夹",
                "确定"
            );

            if (openFolder)
            {
                EditorUtility.RevealInFinder(savePath);
            }

            Debug.Log($"[PackageExporter] 导出成功: {savePath}");
        }
        catch (System.Exception e)
        {
            EditorUtility.ClearProgressBar();
            EditorUtility.DisplayDialog("导出失败", e.Message, "确定");
            Debug.LogError($"[PackageExporter] 导出失败: {e}");
        }
    }

    /// <summary>
    /// 确保 Bundles 子文件夹有占位文件（空文件夹不会被导出）
    /// </summary>
    private static void EnsureFolderPlaceholders()
    {
        string[] folders = { "First", "UI", "Audio", "Prefabs", "Config" };
        string bundlesRoot = "Assets/Bundles";

        foreach (string folder in folders)
        {
            string folderPath = Path.Combine(bundlesRoot, folder);
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            // 创建 .gitkeep 占位文件
            string keepFile = Path.Combine(folderPath, ".gitkeep");
            if (!File.Exists(keepFile))
            {
                File.WriteAllText(keepFile, "# 占位文件，确保空文件夹被导出\n");
            }
        }

        // 创建 Bundles 根目录的 README
        string readmePath = Path.Combine(bundlesRoot, "README.txt");
        if (!File.Exists(readmePath))
        {
            File.WriteAllText(readmePath, @"AssetBundle 资源目录
====================

目录约定:
- First/    优先加载的资源
- UI/       UI 图片、图集  
- Audio/    音效、音乐
- Prefabs/  预制体
- Config/   配置文件

使用方法:
1. 将资源放入对应文件夹
2. 菜单 → 微信小游戏 → 资源打包 → 一键打包
3. 使用 SimpleAssetLoader 加载资源
");
        }

        AssetDatabase.Refresh();
    }

    private static string GetDesktopPath()
    {
        return System.Environment.GetFolderPath(System.Environment.SpecialFolder.Desktop);
    }

    [MenuItem("微信小游戏/关于 WxTemplate", false, 201)]
    public static void ShowAbout()
    {
        EditorUtility.DisplayDialog(
            "WxTemplate",
            $"Unity 微信小游戏开发模板\n\n" +
            $"版本: {PACKAGE_VERSION}\n" +
            $"Unity: 2021.3+\n\n" +
            $"功能:\n" +
            $"• 一键初始化优化设置\n" +
            $"• AssetBundle 打包工具\n" +
            $"• CDN 资源加载器\n" +
            $"• 预加载支持\n\n" +
            $"菜单: 微信小游戏 → 初始化小游戏模板",
            "确定"
        );
    }
}
#endif
