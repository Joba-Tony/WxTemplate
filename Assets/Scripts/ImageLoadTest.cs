using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Image Load Test
/// Test 3 loading methods: Direct Reference, Resources, AssetBundle
/// </summary>
public class ImageLoadTest : MonoBehaviour
{
    [Header("=== UI Components ===")]
    public Image displayImage;
    public TextMeshProUGUI statusText;

    [Header("=== Method 1: Direct Reference (in package) ===")]
    [Tooltip("Sprite assigned in Inspector, will be in main package")]
    public Sprite directSprite;

    [Header("=== Method 2: Resources Load ===")]
    [Tooltip("Image name (must be in Resources folder)")]
    public string resourcesImageName = "test_image";

    [Header("=== Method 3: AssetBundle Load ===")]
    [Tooltip("Bundle name")]
    public string bundleName = "ui";
    [Tooltip("Asset name")]
    public string assetName = "test_image";

    private int testMode = 0;
    private string[] modeNames = { "Direct Reference", "Resources", "AssetBundle" };

    void Start()
    {
        // Auto create SimpleAssetLoader if not exists
        EnsureAssetLoader();
        
        // Show preload status
        if (SimpleAssetLoader.Instance.IsPreloading)
        {
            Log("Preloading bundles...\nTap screen to switch load mode");
            SimpleAssetLoader.Instance.OnPreloadComplete += OnPreloadComplete;
        }
        else
        {
            Log("Tap screen to switch load mode\nCurrent: Direct Reference");
        }
        
        TestDirectReference();
    }

    void OnPreloadComplete()
    {
        Log("Preload complete!\nTap screen to switch load mode");
    }

    void EnsureAssetLoader()
    {
        if (SimpleAssetLoader.Instance == null)
        {
            var go = new GameObject("SimpleAssetLoader");
            go.AddComponent<SimpleAssetLoader>();
            Debug.Log("[ImageLoadTest] Auto created SimpleAssetLoader");
        }
    }


    void Update()
    {
        if (Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began))
        {
            testMode = (testMode + 1) % 3;
            
            switch (testMode)
            {
                case 0:
                    TestDirectReference();
                    break;
                case 1:
                    TestResourcesLoad();
                    break;
                case 2:
                    TestAssetBundleLoad();
                    break;
            }
        }
    }

    /// <summary>
    /// 方式1: 直接引用
    /// 缺点：图片会打进主包，增加首包大小
    /// </summary>
    void TestDirectReference()
    {
        Log($"[{modeNames[0]}]\n" +
            "Sprite assigned in Inspector\n" +
            "[WARN] Increases package size!");

        if (directSprite != null)
        {
            SetImage(directSprite);
            Log($"[{modeNames[0]}] OK\n" +
                "[WARN] This increases package size!");
        }
        else
        {
            Log($"[{modeNames[0]}] FAIL\n" +
                "directSprite not assigned");
        }
    }

    /// <summary>
    /// 方式2: Resources.Load
    /// 缺点：Resources 文件夹也会打进主包
    /// </summary>
    void TestResourcesLoad()
    {
        Log($"[{modeNames[1]}]\n" +
            $"Loading: Resources/{resourcesImageName}\n" +
            "[WARN] Resources also increases package size!");

        var sprite = Resources.Load<Sprite>(resourcesImageName);
        
        if (sprite != null)
        {
            SetImage(sprite);
            Log($"[{modeNames[1]}] OK\n" +
                "[WARN] Resources also increases package size!");
        }
        else
        {
            Log($"[{modeNames[1]}] FAIL\n" +
                $"Not found: Assets/Resources/{resourcesImageName}.png");
        }
    }

    /// <summary>
    /// 方式3: AssetBundle 加载
    /// 优点：资源不打进主包，按需从 CDN 下载
    /// </summary>
    void TestAssetBundleLoad()
    {
        Log($"[{modeNames[2]}]\n" +
            $"Bundle: {bundleName}\n" +
            $"Asset: {assetName}\n" +
            "Downloading from CDN...");

        if (SimpleAssetLoader.Instance == null)
        {
            Log($"[{modeNames[2]}] ERROR\n" +
                "SimpleAssetLoader not initialized\n" +
                "Add SimpleAssetLoader to scene");
            return;
        }

        // 显示 CDN 地址
        string cdnRoot = SimpleAssetLoader.Instance.cdnRoot;
        Log($"[{modeNames[2]}]\n" +
            $"CDN: {cdnRoot}\n" +
            $"URL: {cdnRoot}/{bundleName}.bundle\n" +
            "Loading...");

        SimpleAssetLoader.Instance.LoadAsset<Sprite>(
            bundleName,
            assetName,
            (sprite) =>
            {
                SetImage(sprite);
                Log($"[{modeNames[2]}] OK\n" +
                    "Downloaded from CDN\n" +
                    "[GOOD] No package size increase!");
            },
            (error) =>
            {
                Log($"[{modeNames[2]}] FAIL\n" +
                    $"Error: {error}\n\n" +
                    "Checklist:\n" +
                    "1. CDN URL correct?\n" +
                    "2. Bundle uploaded?\n" +
                    "3. CORS configured?");
            }
        );
    }

    void SetImage(Sprite sprite)
    {
        if (displayImage != null)
        {
            displayImage.sprite = sprite;
        }
    }

    void Log(string message)
    {
        Debug.Log($"[ImageLoadTest] {message}");
        if (statusText != null)
        {
            statusText.text = message;
        }
    }
}
