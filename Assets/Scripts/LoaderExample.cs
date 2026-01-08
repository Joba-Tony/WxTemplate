using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 资源加载使用示例
/// </summary>
public class LoaderExample : MonoBehaviour
{
    public Image targetImage;
    public Text statusText;

    /// <summary>
    /// 加载单个图片（绑定按钮）
    /// </summary>
    public void LoadSprite()
    {
        SetStatus("加载中...");

        // 从 ui.bundle 加载名为 "icon_test" 的 Sprite
        SimpleAssetLoader.Instance.LoadAsset<Sprite>("ui", "icon_test",
            (sprite) =>
            {
                targetImage.sprite = sprite;
                SetStatus("加载成功!");
            },
            (error) =>
            {
                SetStatus($"加载失败: {error}");
            }
        );
    }

    /// <summary>
    /// 预加载多个 Bundle（绑定按钮）
    /// </summary>
    public void PreloadAll()
    {
        SetStatus("预加载中...");

        SimpleAssetLoader.Instance.PreloadBundles(
            new string[] { "ui", "audio", "config" },
            () => SetStatus("预加载完成!"),
            (progress) => SetStatus($"预加载中... {progress * 100:F0}%")
        );
    }

    /// <summary>
    /// 卸载所有 Bundle（绑定按钮）
    /// </summary>
    public void UnloadAll()
    {
        SimpleAssetLoader.Instance.UnloadAllBundles(true);
        targetImage.sprite = null;
        SetStatus("已卸载所有资源");
    }

    private void SetStatus(string msg)
    {
        Debug.Log($"[LoaderExample] {msg}");
        if (statusText != null)
        {
            statusText.text = msg;
        }
    }
}
