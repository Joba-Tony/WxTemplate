using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
using System.Collections.Generic;

/// <summary>
/// 微信小游戏模板初始化工具
/// 一键配置所有优化设置
/// </summary>
public class MiniGameTemplateInitializer : EditorWindow
{
    #region 配置项（默认值来自优化文档）
    
    [Header("=== 基础设置 ===")]
    public bool setColorSpaceGamma = true;          // 颜色空间改为 Gamma
    public bool disableExceptionSupport = true;     // 关闭异常支持（减少包体）
    public bool disableDebugSymbols = true;         // 关闭调试符号
    public bool enableHighStripping = true;         // 开启 High 代码剥离
    public bool useDefaultWebGLTemplate = true;     // 使用 Default 模板（避免启动画面变形）
    
    [Header("=== 压缩设置 ===")]
    public bool enableBrotliCompression = true;     // 开启 Brotli 压缩
    public bool disableBrotliMultiThread = true;    // 关闭多线程 Brotli（更快构建）
    
    [Header("=== 微信小游戏优化 ===")]
    public bool enableIl2CppOptimizeSize = true;    // IL2CPP 大小优化
    public bool disableProfilingFuncs = true;       // 关闭 Profiling
    public bool enableWebGL2 = true;                // 开启 WebGL 2.0
    public bool enableFbSlim = true;                // 开启首包资源优化
    public bool enableTextureCompression = true;    // 开启纹理压缩
    
    [Header("=== 文件创建 ===")]
    public bool createLinkXml = true;               // 创建 link.xml
    public bool createBundleConfig = true;          // 创建 BundleConfig
    public bool createBundlesFolders = true;        // 创建 Bundles 目录结构
    
    #endregion
    
    private Vector2 scrollPos;
    private static MiniGameTemplateInitializer window;
    
    [MenuItem("微信小游戏/初始化小游戏模板", false, 0)]
    public static void ShowWindow()
    {
        window = GetWindow<MiniGameTemplateInitializer>("初始化小游戏模板");
        window.minSize = new Vector2(450, 600);
    }
    
    void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
        
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("🎮 微信小游戏模板初始化工具", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("一键配置所有优化设置，默认值来自最佳实践文档。\n取消勾选可跳过对应设置。", MessageType.Info);
        
        EditorGUILayout.Space(15);
        
        // ========== 基础设置 ==========
        DrawSection("基础设置", () =>
        {
            setColorSpaceGamma = EditorGUILayout.Toggle(
                new GUIContent("颜色空间 → Gamma", "解决 'Color Space' 兼容性问题"), 
                setColorSpaceGamma);
            
            disableExceptionSupport = EditorGUILayout.Toggle(
                new GUIContent("关闭异常支持", "减少约 0.5MB 包体"), 
                disableExceptionSupport);
            
            disableDebugSymbols = EditorGUILayout.Toggle(
                new GUIContent("关闭调试符号", "发布版本应关闭"), 
                disableDebugSymbols);
            
            enableHighStripping = EditorGUILayout.Toggle(
                new GUIContent("代码剥离 → High", "最大程度减少包体"), 
                enableHighStripping);
            
            useDefaultWebGLTemplate = EditorGUILayout.Toggle(
                new GUIContent("WebGL模板 → Default", "避免启动画面变形"), 
                useDefaultWebGLTemplate);
        });
        
        // ========== 压缩设置 ==========
        DrawSection("压缩设置", () =>
        {
            enableBrotliCompression = EditorGUILayout.Toggle(
                new GUIContent("开启 Brotli 压缩", "更高压缩率"), 
                enableBrotliCompression);
            
            disableBrotliMultiThread = EditorGUILayout.Toggle(
                new GUIContent("关闭多线程 Brotli", "避免构建时内存不足"), 
                disableBrotliMultiThread);
        });
        
        // ========== 微信小游戏优化 ==========
        DrawSection("微信小游戏专用优化", () =>
        {
            enableIl2CppOptimizeSize = EditorGUILayout.Toggle(
                new GUIContent("IL2CPP 大小优化", "优先优化包体大小"), 
                enableIl2CppOptimizeSize);
            
            disableProfilingFuncs = EditorGUILayout.Toggle(
                new GUIContent("关闭 Profiling", "减少包体，发布时应关闭"), 
                disableProfilingFuncs);
            
            enableWebGL2 = EditorGUILayout.Toggle(
                new GUIContent("开启 WebGL 2.0", "更好的渲染性能"), 
                enableWebGL2);
            
            enableFbSlim = EditorGUILayout.Toggle(
                new GUIContent("开启首包资源优化", "减少首包大小"), 
                enableFbSlim);
            
            enableTextureCompression = EditorGUILayout.Toggle(
                new GUIContent("开启纹理压缩", "推荐使用 ASTC 格式"), 
                enableTextureCompression);
        });
        
        // ========== 文件创建 ==========
        DrawSection("文件创建", () =>
        {
            createLinkXml = EditorGUILayout.Toggle(
                new GUIContent("创建 link.xml", "防止代码被剥离"), 
                createLinkXml);
            
            createBundleConfig = EditorGUILayout.Toggle(
                new GUIContent("创建 BundleConfig", "资源加载配置文件"), 
                createBundleConfig);
            
            createBundlesFolders = EditorGUILayout.Toggle(
                new GUIContent("创建 Bundles 目录", "约定的资源目录结构"), 
                createBundlesFolders);
        });
        
        EditorGUILayout.Space(20);
        
        // 快捷按钮
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("全选", GUILayout.Height(25)))
        {
            SetAllOptions(true);
        }
        if (GUILayout.Button("全不选", GUILayout.Height(25)))
        {
            SetAllOptions(false);
        }
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        
        // 执行按钮
        GUI.backgroundColor = new Color(0.4f, 0.8f, 0.4f);
        if (GUILayout.Button("🚀 一键初始化", GUILayout.Height(40)))
        {
            ExecuteInitialization();
        }
        GUI.backgroundColor = Color.white;
        
        EditorGUILayout.Space(10);
        
        // 单独功能按钮
        EditorGUILayout.LabelField("单独执行", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("仅修改设置"))
        {
            ApplyProjectSettings();
            ApplyMiniGameConfig();
            Debug.Log("✅ 设置修改完成");
        }
        if (GUILayout.Button("仅创建文件"))
        {
            CreateRequiredFiles();
            Debug.Log("✅ 文件创建完成");
        }
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.EndScrollView();
    }
    
    private void DrawSection(string title, System.Action content)
    {
        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField($"▶ {title}", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;
        content?.Invoke();
        EditorGUI.indentLevel--;
        EditorGUILayout.Space(5);
    }
    
    private void SetAllOptions(bool value)
    {
        setColorSpaceGamma = value;
        disableExceptionSupport = value;
        disableDebugSymbols = value;
        enableHighStripping = value;
        useDefaultWebGLTemplate = value;
        enableBrotliCompression = value;
        disableBrotliMultiThread = value;
        enableIl2CppOptimizeSize = value;
        disableProfilingFuncs = value;
        enableWebGL2 = value;
        enableFbSlim = value;
        enableTextureCompression = value;
        createLinkXml = value;
        createBundleConfig = value;
        createBundlesFolders = value;
    }
    
    private void ExecuteInitialization()
    {
        int totalSteps = 0;
        int completedSteps = 0;
        List<string> results = new List<string>();
        
        // 计算总步骤
        if (setColorSpaceGamma || disableExceptionSupport || disableDebugSymbols || 
            enableHighStripping || useDefaultWebGLTemplate || enableBrotliCompression) 
            totalSteps++;
        if (enableIl2CppOptimizeSize || disableProfilingFuncs || enableWebGL2 || 
            enableFbSlim || enableTextureCompression || disableBrotliMultiThread) 
            totalSteps++;
        if (createLinkXml || createBundleConfig || createBundlesFolders) 
            totalSteps++;
        
        try
        {
            // Step 1: ProjectSettings
            EditorUtility.DisplayProgressBar("初始化中", "正在修改 ProjectSettings...", 0.3f);
            results.AddRange(ApplyProjectSettings());
            completedSteps++;
            
            // Step 2: MiniGameConfig
            EditorUtility.DisplayProgressBar("初始化中", "正在修改 MiniGameConfig...", 0.6f);
            results.AddRange(ApplyMiniGameConfig());
            completedSteps++;
            
            // Step 3: 创建文件
            EditorUtility.DisplayProgressBar("初始化中", "正在创建文件...", 0.9f);
            results.AddRange(CreateRequiredFiles());
            completedSteps++;
            
            EditorUtility.ClearProgressBar();
            
            // 显示结果
            string resultText = string.Join("\n", results);
            EditorUtility.DisplayDialog("初始化完成", 
                $"✅ 初始化完成！\n\n{resultText}\n\n请重新打开 Unity 以确保所有设置生效。", 
                "确定");
            
            Debug.Log($"✅ 微信小游戏模板初始化完成:\n{resultText}");
        }
        catch (System.Exception e)
        {
            EditorUtility.ClearProgressBar();
            EditorUtility.DisplayDialog("初始化失败", $"发生错误:\n{e.Message}", "确定");
            Debug.LogError($"初始化失败: {e}");
        }
    }
    
    private List<string> ApplyProjectSettings()
    {
        List<string> results = new List<string>();
        string projectSettingsPath = "ProjectSettings/ProjectSettings.asset";
        
        if (!File.Exists(projectSettingsPath))
        {
            results.Add("⚠️ 未找到 ProjectSettings.asset");
            return results;
        }
        
        string content = File.ReadAllText(projectSettingsPath);
        bool modified = false;
        
        // 颜色空间 → Gamma (m_ActiveColorSpace: 0)
        if (setColorSpaceGamma)
        {
            string oldPattern = "m_ActiveColorSpace: 1";
            string newValue = "m_ActiveColorSpace: 0";
            if (content.Contains(oldPattern))
            {
                content = content.Replace(oldPattern, newValue);
                results.Add("✓ 颜色空间 → Gamma");
                modified = true;
            }
        }
        
        // 关闭异常支持 (webGLExceptionSupport: 0)
        if (disableExceptionSupport)
        {
            content = ReplaceSettingValue(content, "webGLExceptionSupport", "0", ref modified, results, "异常支持 → 关闭");
        }
        
        // 关闭调试符号 (webGLDebugSymbols: 0)
        if (disableDebugSymbols)
        {
            content = ReplaceSettingValue(content, "webGLDebugSymbols", "0", ref modified, results, "调试符号 → 关闭");
        }
        
        // 代码剥离 → High (managedStrippingLevel: 4 for WebGL key 20)
        if (enableHighStripping)
        {
            // 这个设置比较复杂，需要找到 WebGL 的 stripping level
            // managedStrippingLevel:
            //   20: 4   (20 是 WebGL 平台)
            if (content.Contains("managedStrippingLevel:"))
            {
                // 简单处理：检查是否已设置
                results.Add("✓ 代码剥离等级请手动检查 (Player Settings → Other → Managed Stripping Level → High)");
            }
        }
        
        // 开启 Brotli 压缩 (webGLCompressionFormat: 1)
        if (enableBrotliCompression)
        {
            content = ReplaceSettingValue(content, "webGLCompressionFormat", "1", ref modified, results, "压缩格式 → Brotli");
        }
        
        // WebGL 模板
        if (useDefaultWebGLTemplate)
        {
            // webGLTemplate: APPLICATION:Default
            if (content.Contains("WXTemplate"))
            {
                results.Add("⚠️ WebGL模板需手动修改 (Player Settings → Resolution → WebGL Template → Default)");
            }
            else
            {
                results.Add("✓ WebGL模板已是 Default");
            }
        }
        
        if (modified)
        {
            File.WriteAllText(projectSettingsPath, content);
            results.Add("→ ProjectSettings.asset 已更新");
        }
        
        return results;
    }
    
    private string ReplaceSettingValue(string content, string key, string value, ref bool modified, List<string> results, string message)
    {
        // 匹配 key: 任意数字
        string pattern = $"{key}: \\d+";
        string replacement = $"{key}: {value}";
        
        if (System.Text.RegularExpressions.Regex.IsMatch(content, pattern))
        {
            string newContent = System.Text.RegularExpressions.Regex.Replace(content, pattern, replacement);
            if (newContent != content)
            {
                modified = true;
                results.Add($"✓ {message}");
                return newContent;
            }
        }
        return content;
    }
    
    private List<string> ApplyMiniGameConfig()
    {
        List<string> results = new List<string>();
        
        // 查找 MiniGameConfig.asset
        string[] guids = AssetDatabase.FindAssets("t:ScriptableObject MiniGameConfig");
        string configPath = null;
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains("MiniGameConfig"))
            {
                configPath = path;
                break;
            }
        }
        
        // 也尝试直接查找
        if (configPath == null)
        {
            string[] possiblePaths = new string[]
            {
                "Assets/WX-WASM-SDK-V2/Editor/MiniGameConfig.asset",
                "Assets/WX-WASM-SDK/Editor/MiniGameConfig.asset"
            };
            
            foreach (string path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    configPath = path;
                    break;
                }
            }
        }
        
        if (configPath == null)
        {
            results.Add("⚠️ 未找到 MiniGameConfig.asset（请确保已导入微信小游戏 SDK）");
            return results;
        }
        
        // 读取并修改配置文件
        string content = File.ReadAllText(configPath);
        bool modified = false;
        
        // IL2CPP 大小优化 (Il2CppOptimizeSize: 1)
        if (enableIl2CppOptimizeSize)
        {
            content = ReplaceSettingValue(content, "Il2CppOptimizeSize", "1", ref modified, results, "IL2CPP大小优化 → 开启");
        }
        
        // 关闭 Profiling (profilingFuncs: 0)
        if (disableProfilingFuncs)
        {
            content = ReplaceSettingValue(content, "profilingFuncs", "0", ref modified, results, "Profiling → 关闭");
        }
        
        // 开启 WebGL 2.0 (Webgl2: 1)
        if (enableWebGL2)
        {
            content = ReplaceSettingValue(content, "Webgl2", "1", ref modified, results, "WebGL 2.0 → 开启");
        }
        
        // 开启首包资源优化 (fbslim: 1)
        if (enableFbSlim)
        {
            content = ReplaceSettingValue(content, "fbslim", "1", ref modified, results, "首包资源优化 → 开启");
        }
        
        // 关闭多线程 Brotli (brotliMT: 0)
        if (disableBrotliMultiThread)
        {
            content = ReplaceSettingValue(content, "brotliMT", "0", ref modified, results, "多线程Brotli → 关闭");
        }
        
        // 纹理压缩设置
        if (enableTextureCompression)
        {
            // 设置纹理压缩类型为 ASTC (CompressTexture: 1, CompressTextureType: 1)
            content = ReplaceSettingValue(content, "CompressTexture", "1", ref modified, results, "纹理压缩 → 开启");
        }
        
        if (modified)
        {
            File.WriteAllText(configPath, content);
            results.Add("→ MiniGameConfig.asset 已更新");
        }
        
        return results;
    }
    
    private List<string> CreateRequiredFiles()
    {
        List<string> results = new List<string>();
        
        // 创建 link.xml
        if (createLinkXml)
        {
            string linkXmlPath = "Assets/link.xml";
            if (!File.Exists(linkXmlPath))
            {
                string linkXmlContent = @"<linker>
    <!-- 保留常用程序集，防止代码被剥离 -->
    <assembly fullname=""UnityEngine"">
        <type fullname=""UnityEngine.Networking.*"" preserve=""all""/>
        <type fullname=""UnityEngine.UI.*"" preserve=""all""/>
    </assembly>
    
    <assembly fullname=""System.Core"">
        <type fullname=""System.Linq.*"" preserve=""all""/>
    </assembly>
    
    <!-- 如果使用 Json 序列化，取消下面的注释 -->
    <!--
    <assembly fullname=""Newtonsoft.Json"" preserve=""all""/>
    -->
    
    <!-- 如果有其他被剥离的代码，在这里添加 -->
</linker>";
                File.WriteAllText(linkXmlPath, linkXmlContent);
                results.Add("✓ 创建 link.xml");
                AssetDatabase.Refresh();
            }
            else
            {
                results.Add("✓ link.xml 已存在");
            }
        }
        
        // 创建 BundleConfig
        if (createBundleConfig)
        {
            string configDir = "Assets/Resources";
            string configPath = "Assets/Resources/BundleConfig.asset";
            
            if (!Directory.Exists(configDir))
            {
                Directory.CreateDirectory(configDir);
            }
            
            if (!File.Exists(configPath))
            {
                // 检查 BundleConfig 类是否存在
                var configType = System.Type.GetType("BundleConfig, Assembly-CSharp");
                if (configType == null)
                {
                    results.Add("⚠️ BundleConfig 类不存在，请先创建 BundleConfig.cs");
                }
                else
                {
                    var config = ScriptableObject.CreateInstance(configType);
                    AssetDatabase.CreateAsset(config, configPath);
                    AssetDatabase.SaveAssets();
                    results.Add("✓ 创建 BundleConfig.asset");
                }
            }
            else
            {
                results.Add("✓ BundleConfig.asset 已存在");
            }
        }
        
        // 创建 Bundles 目录结构
        if (createBundlesFolders)
        {
            string bundlesRoot = "Assets/Bundles";
            string[] folders = { "UI", "Audio", "Prefabs", "Config", "First" };
            
            foreach (string folder in folders)
            {
                string folderPath = Path.Combine(bundlesRoot, folder);
                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath);
                }
            }
            
            // 创建 README
            string readmePath = Path.Combine(bundlesRoot, "README.md");
            if (!File.Exists(readmePath))
            {
                string readmeContent = @"# AssetBundle 资源目录

## 目录约定
- **First/** - 优先加载的资源（命名带数字前缀可排序，如 01_Common）
- **UI/** - UI 图片、图集
- **Audio/** - 音效、音乐
- **Prefabs/** - 预制体
- **Config/** - 配置文件

## 使用方法
1. 将资源放入对应文件夹
2. 菜单 → 微信小游戏 → 资源打包 → 一键打包
3. 使用 SimpleAssetLoader 加载资源

## 命名规范
- 子文件夹按字母顺序排列
- 使用数字前缀控制加载顺序（如 01_Common、02_UI）
";
                File.WriteAllText(readmePath, readmeContent);
            }
            
            results.Add("✓ 创建 Bundles 目录结构");
            AssetDatabase.Refresh();
        }
        
        return results;
    }
}
