using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

#if UNITY_WEBGL && !UNITY_EDITOR
using WeChatWASM;
#endif

/// <summary>
/// Simple Asset Loader
/// Load AssetBundles from CDN with preload support
/// </summary>
public class SimpleAssetLoader : MonoBehaviour
{
    public static SimpleAssetLoader Instance { get; private set; }

    [Header("CDN Settings")]
    [Tooltip("CDN root URL, no trailing /\nLeave empty to read from BundleConfig")]
    public string cdnRoot = "";

    [Tooltip("Use settings from BundleConfig asset")]
    public bool useConfigAsset = true;

    [Header("Preload Settings")]
    [Tooltip("Auto preload bundles on start (based on BundleConfig)")]
    public bool autoPreload = true;

    // Loaded bundle cache
    private Dictionary<string, AssetBundle> loadedBundles = new Dictionary<string, AssetBundle>();

    // Loading callbacks (prevent duplicate loading)
    private Dictionary<string, List<Action<AssetBundle>>> loadingCallbacks = new Dictionary<string, List<Action<AssetBundle>>>();

    // Preload state
    private bool isPreloading = false;
    private float preloadProgress = 0f;

    public bool IsPreloading => isPreloading;
    public float PreloadProgress => preloadProgress;

    // Events
    public event Action OnPreloadComplete;
    public event Action<float> OnPreloadProgress;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Initialize();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Initialize()
    {
        var config = BundleConfig.Instance;
        
        // Load CDN from config
        if (string.IsNullOrEmpty(cdnRoot) && useConfigAsset && config != null)
        {
            cdnRoot = config.cdnRoot;
            Debug.Log($"[SimpleAssetLoader] CDN from config: {cdnRoot}");
        }

        if (string.IsNullOrEmpty(cdnRoot))
        {
            Debug.LogWarning("[SimpleAssetLoader] CDN 未配置!");
        }

        // Auto preload: 先加载 version.json 获取 Bundle 清单，再开始预加载
        if (autoPreload && useConfigAsset && config != null && config.enablePreload)
        {
            PreloadVersionThenStart();
        }
    }

    /// <summary>
    /// 根据 BundleConfig 开始预加载
    /// </summary>
    public void StartPreload()
    {
        var config = BundleConfig.Instance;
        if (config == null)
        {
            Debug.LogWarning("[SimpleAssetLoader] BundleConfig 未找到, 跳过预加载");
            return;
        }

        // 获取预加载的 Bundle 列表（支持子文件夹拆分）
        var preloadBundles = GetPreloadBundleList(config);
        if (preloadBundles.Count == 0)
        {
            Debug.Log("[SimpleAssetLoader] 没有需要预加载的 Bundle");
            return;
        }

        if (config.logPreloadProgress)
        {
            Debug.Log($"[SimpleAssetLoader] 开始预加载 ({preloadBundles.Count} 个): {string.Join(", ", preloadBundles)}");
        }

        isPreloading = true;
        preloadProgress = 0f;

        StartCoroutine(DoPreloadWithConcurrency(preloadBundles.ToArray(), config.maxConcurrentDownloads, config.logPreloadProgress));
    }

    /// <summary>
    /// 获取预加载的 Bundle 列表（处理子文件夹拆分）
    /// </summary>
    private List<string> GetPreloadBundleList(BundleConfig config)
    {
        var result = new List<string>();
        var preloadFolders = config.GetPreloadFolders();

        foreach (var folder in preloadFolders)
        {
            if (folder.splitSubFolders)
            {
                // 拆分模式：需要从 version.json 或文件系统获取子 Bundle 列表
                // 先尝试从缓存的 Bundle 清单获取
                var subBundles = GetSubBundlesForFolder(folder.folderName);
                if (subBundles.Count > 0)
                {
                    result.AddRange(subBundles);
                }
                else
                {
                    // 如果没有清单，使用父文件夹名（兼容未拆分的情况）
                    result.Add(folder.folderName.ToLower());
                }
            }
            else
            {
                // 非拆分模式：直接使用文件夹名
                result.Add(folder.folderName.ToLower());
            }
        }

        return result;
    }

    /// <summary>
    /// 获取某个父文件夹下的所有子 Bundle（从 version.json 缓存）
    /// </summary>
    private List<string> GetSubBundlesForFolder(string folderName)
    {
        var result = new List<string>();
        string prefix = folderName.ToLower() + "_";

        // 从已缓存的 version.json 中查找
        if (cachedBundleList != null)
        {
            foreach (var bundleName in cachedBundleList)
            {
                if (bundleName.StartsWith(prefix))
                {
                    result.Add(bundleName);
                }
            }
            // 按名称排序（支持 01_common, 02_login 这样的命名）
            result.Sort();
        }

        return result;
    }

    // 缓存的 Bundle 列表（从 version.json 加载）
    private List<string> cachedBundleList;

    /// <summary>
    /// 预加载前先获取 version.json（获取所有 Bundle 列表）
    /// </summary>
    public void PreloadVersionThenStart(Action onReady = null)
    {
        StartCoroutine(DoLoadVersionJson(() =>
        {
            onReady?.Invoke();
            StartPreload();
        }));
    }

    private IEnumerator DoLoadVersionJson(Action onComplete)
    {
        string url = $"{cdnRoot.TrimEnd('/')}/version.json";
        
        using (var request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    var versionInfo = JsonUtility.FromJson<VersionInfo>(request.downloadHandler.text);
                    cachedBundleList = new List<string>();
                    foreach (var bundle in versionInfo.bundles)
                    {
                        // 去掉 .bundle 后缀存储
                        string name = bundle.name.Replace(".bundle", "");
                        cachedBundleList.Add(name);
                    }
                    Debug.Log($"[SimpleAssetLoader] 已加载 version.json, 共 {cachedBundleList.Count} 个 Bundle");
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[SimpleAssetLoader] 解析 version.json 失败: {e.Message}");
                }
            }
            else
            {
                Debug.LogWarning($"[SimpleAssetLoader] 加载 version.json 失败: {request.error}");
            }
        }

        onComplete?.Invoke();
    }

    // version.json 数据结构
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

    /// <summary>
    /// 支持并发的预加载
    /// </summary>
    private IEnumerator DoPreloadWithConcurrency(string[] bundleNames, int maxConcurrent, bool logProgress)
    {
        float startTime = Time.realtimeSinceStartup;
        int total = bundleNames.Length;
        int completed = 0;
        int started = 0;
        int running = 0;

        // 跟踪每个 Bundle 的状态
        var results = new Dictionary<string, string>(); // bundleName -> error (null = success)

        while (completed < total)
        {
            // 启动新的下载（不超过并发限制）
            while (running < maxConcurrent && started < total)
            {
                string bundleName = bundleNames[started];
                started++;
                running++;

                LoadBundle(bundleName,
                    (bundle) =>
                    {
                        results[bundleName] = null; // success
                        running--;
                        completed++;
                        preloadProgress = (float)completed / total;
                        OnPreloadProgress?.Invoke(preloadProgress);

                        if (logProgress)
                        {
                            Debug.Log($"[SimpleAssetLoader] 预加载 [{completed}/{total}] {bundleName} OK");
                        }
                    },
                    (error) =>
                    {
                        results[bundleName] = error;
                        running--;
                        completed++;
                        preloadProgress = (float)completed / total;
                        OnPreloadProgress?.Invoke(preloadProgress);

                        if (logProgress)
                        {
                            Debug.LogWarning($"[SimpleAssetLoader] 预加载 [{completed}/{total}] {bundleName} 失败: {error}");
                        }
                    }
                );
            }

            yield return null;
        }

        float elapsed = Time.realtimeSinceStartup - startTime;
        isPreloading = false;

        if (logProgress)
        {
            int successCount = 0;
            foreach (var v in results.Values)
            {
                if (v == null) successCount++;
            }
            Debug.Log($"[SimpleAssetLoader] 预加载完成! 成功 {successCount}/{total}, 耗时 {elapsed:F2}s");
        }

        OnPreloadComplete?.Invoke();
    }

    #region Public API

    /// <summary>
    /// 从 AssetBundle 加载资源
    /// </summary>
    public void LoadAsset<T>(string bundleName, string assetName, Action<T> onComplete, Action<string> onError = null) where T : UnityEngine.Object
    {
        bundleName = NormalizeBundleName(bundleName);

        // 先加载 Bundle
        LoadBundle(bundleName,
            (bundle) =>
            {
                // 从 Bundle 加载资源
                StartCoroutine(LoadAssetFromBundle(bundle, assetName, onComplete, onError));
            },
            onError
        );
    }

    /// <summary>
    /// 加载 AssetBundle
    /// </summary>
    public void LoadBundle(string bundleName, Action<AssetBundle> onComplete, Action<string> onError = null)
    {
        bundleName = NormalizeBundleName(bundleName);

        // 已加载，直接返回
        if (loadedBundles.TryGetValue(bundleName, out var cached))
        {
            onComplete?.Invoke(cached);
            return;
        }

        // 正在加载，加入回调队列
        if (loadingCallbacks.TryGetValue(bundleName, out var callbacks))
        {
            callbacks.Add(onComplete);
            return;
        }

        // 开始加载
        loadingCallbacks[bundleName] = new List<Action<AssetBundle>> { onComplete };
        StartCoroutine(DoLoadBundle(bundleName, onError));
    }

    /// <summary>
    /// 预加载多个 Bundle（不加载具体资源）
    /// </summary>
    public void PreloadBundles(string[] bundleNames, Action onAllComplete, Action<float> onProgress = null)
    {
        if (bundleNames == null || bundleNames.Length == 0)
        {
            onAllComplete?.Invoke();
            return;
        }

        int total = bundleNames.Length;
        int completed = 0;

        foreach (var name in bundleNames)
        {
            LoadBundle(name,
                (bundle) =>
                {
                    completed++;
                    onProgress?.Invoke((float)completed / total);
                    if (completed >= total) onAllComplete?.Invoke();
                },
                (error) =>
                {
                    completed++;
                    Debug.LogWarning($"预加载失败: {name}, {error}");
                    onProgress?.Invoke((float)completed / total);
                    if (completed >= total) onAllComplete?.Invoke();
                }
            );
        }
    }

    /// <summary>
    /// 卸载 Bundle
    /// </summary>
    public void UnloadBundle(string bundleName, bool unloadAllLoadedObjects = false)
    {
        bundleName = NormalizeBundleName(bundleName);

        if (loadedBundles.TryGetValue(bundleName, out var bundle))
        {
            bundle.Unload(unloadAllLoadedObjects);
            loadedBundles.Remove(bundleName);
            Debug.Log($"[SimpleAssetLoader] 已卸载: {bundleName}");
        }
    }

    /// <summary>
    /// 卸载所有 Bundle
    /// </summary>
    public void UnloadAllBundles(bool unloadAllLoadedObjects = false)
    {
        foreach (var bundle in loadedBundles.Values)
        {
            bundle.Unload(unloadAllLoadedObjects);
        }
        loadedBundles.Clear();
        Debug.Log("[SimpleAssetLoader] 已卸载所有 Bundle");
    }

    #endregion

    #region 内部实现

    private IEnumerator DoLoadBundle(string bundleName, Action<string> onError)
    {
        string url = $"{cdnRoot.TrimEnd('/')}/{bundleName}";
        Debug.Log($"[SimpleAssetLoader] 加载 Bundle: {url}");

        using (var request = UnityWebRequestAssetBundle.GetAssetBundle(url))
        {
            yield return request.SendWebRequest();

            AssetBundle bundle = null;
            string error = null;

            if (request.result == UnityWebRequest.Result.Success)
            {
                bundle = DownloadHandlerAssetBundle.GetContent(request);
                if (bundle != null)
                {
                    loadedBundles[bundleName] = bundle;
                    Debug.Log($"[SimpleAssetLoader] 加载成功: {bundleName}");
                }
                else
                {
                    error = "Bundle 内容为空";
                }
            }
            else
            {
                error = request.error;
                Debug.LogError($"[SimpleAssetLoader] 加载失败: {bundleName}, {error}");
            }

            // 执行所有回调
            if (loadingCallbacks.TryGetValue(bundleName, out var callbacks))
            {
                foreach (var callback in callbacks)
                {
                    if (bundle != null)
                    {
                        callback?.Invoke(bundle);
                    }
                }
                loadingCallbacks.Remove(bundleName);
            }

            // 错误回调
            if (error != null)
            {
                onError?.Invoke(error);
            }
        }
    }

    private IEnumerator LoadAssetFromBundle<T>(AssetBundle bundle, string assetName, Action<T> onComplete, Action<string> onError) where T : UnityEngine.Object
    {
        var request = bundle.LoadAssetAsync<T>(assetName);
        yield return request;

        if (request.asset != null)
        {
            onComplete?.Invoke(request.asset as T);
        }
        else
        {
            string error = $"资源 '{assetName}' 不存在于 Bundle 中";
            Debug.LogWarning($"[SimpleAssetLoader] {error}");
            onError?.Invoke(error);
        }
    }

    private string NormalizeBundleName(string name)
    {
        if (!name.EndsWith(".bundle"))
        {
            name += ".bundle";
        }
        return name.ToLower();
    }

    #endregion
}
