using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// AssetBundle 打包配置
/// 支持子文件夹拆分、预加载顺序、并发下载
/// </summary>
[CreateAssetMenu(fileName = "BundleConfig", menuName = "WeChat MiniGame/Bundle Config")]
public class BundleConfig : ScriptableObject
{
    [Header("========== Bundle 文件夹 ==========")]
    [Tooltip("每个文件夹打成一个 Bundle\n文件夹名 = Bundle 名")]
    public List<BundleFolder> bundleFolders = new List<BundleFolder>
    {
        new BundleFolder { folderName = "First", description = "优先资源", splitSubFolders = false, preloadOrder = 1 },
        new BundleFolder { folderName = "UI", description = "UI 图片", splitSubFolders = true, preloadOrder = 2 },
        new BundleFolder { folderName = "Audio", description = "音效音乐", splitSubFolders = true, preloadOrder = -1 },
        new BundleFolder { folderName = "Prefabs", description = "预制体", splitSubFolders = false, preloadOrder = -1 },
        new BundleFolder { folderName = "Config", description = "配置文件", splitSubFolders = false, preloadOrder = -1 }
    };

    [Header("========== CDN 配置 ==========")]
    [Tooltip("CDN 根地址，末尾不要加 /")]
    public string cdnRoot = "https://your-cdn.com/minigame/bundles";

    [Header("========== 预加载配置 ==========")]
    [Tooltip("启用自动预加载")]
    public bool enablePreload = true;

    [Tooltip("在控制台显示进度")]
    public bool logPreloadProgress = true;

    [Header("========== 下载配置 ==========")]
    [Tooltip("最大并发下载数（微信小游戏建议 3-6）")]
    [Range(1, 10)]
    public int maxConcurrentDownloads = 5;

    [Header("========== 输出配置 ==========")]
    [Tooltip("打包输出目录名")]
    public string outputFolderName = "AssetBundlesOutput";

    [System.Serializable]
    public class BundleFolder
    {
        [Tooltip("文件夹名称")]
        public string folderName;
        
        [Tooltip("说明")]
        public string description;
        
        [Tooltip("按子文件夹拆分 Bundle\n开启: UI/Common/ → ui_common.bundle\n关闭: UI/ → ui.bundle")]
        public bool splitSubFolders = false;

        [Tooltip("预加载顺序: -1=不预加载, 1=最先, 2=其次...\n拆分模式下，子文件夹按名称排序加载\n可用数字前缀控制顺序: 01_Common, 02_Login")]
        public int preloadOrder = -1;
    }

    /// <summary>
    /// 获取需要预加载的文件夹配置（按顺序排列）
    /// </summary>
    public List<BundleFolder> GetPreloadFolders()
    {
        return bundleFolders
            .Where(f => f.preloadOrder >= 0)
            .OrderBy(f => f.preloadOrder)
            .ToList();
    }

    /// <summary>
    /// 检查文件夹是否启用子文件夹拆分
    /// </summary>
    public bool IsSplitSubFolders(string folderName)
    {
        var folder = bundleFolders.FirstOrDefault(f => 
            f.folderName.Equals(folderName, System.StringComparison.OrdinalIgnoreCase));
        return folder?.splitSubFolders ?? false;
    }

    // 单例缓存
    private static BundleConfig _instance;

    public static BundleConfig Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = Resources.Load<BundleConfig>("BundleConfig");
                if (_instance == null)
                {
                    _instance = Resources.Load<BundleConfig>("Bundles/BundleConfig");
                }
            }
            return _instance;
        }
    }

    public static BundleConfig GetOrCreateConfig()
    {
#if UNITY_EDITOR
        string resourcesPath = "Assets/Resources/BundleConfig.asset";
        string bundlesPath = "Assets/Bundles/BundleConfig.asset";
        
        var config = UnityEditor.AssetDatabase.LoadAssetAtPath<BundleConfig>(resourcesPath);
        
        if (config == null)
            config = UnityEditor.AssetDatabase.LoadAssetAtPath<BundleConfig>(bundlesPath);
        
        if (config == null)
        {
            config = CreateInstance<BundleConfig>();
            
            if (!System.IO.Directory.Exists("Assets/Resources"))
                System.IO.Directory.CreateDirectory("Assets/Resources");
            
            UnityEditor.AssetDatabase.CreateAsset(config, resourcesPath);
            UnityEditor.AssetDatabase.SaveAssets();
            Debug.Log($"[BundleConfig] 已创建配置: {resourcesPath}");
        }
        
        return config;
#else
        return Instance;
#endif
    }
}

