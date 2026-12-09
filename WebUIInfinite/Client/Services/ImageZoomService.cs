namespace WebUIInfinite.Client.Services;

/// <summary>
/// 图片放大遮罩的全局状态。遮罩由根布局统一渲染，避免被嵌套容器的
/// transform / overflow / z-index 影响（否则会出现「不铺开」「不在最上层」）。
/// </summary>
public class ImageZoomService
{
    public string? CurrentSrc { get; private set; }

    public event Action? OnChange;

    public void Open(string src)
    {
        CurrentSrc = src;
        OnChange?.Invoke();
    }

    public void Close()
    {
        CurrentSrc = null;
        OnChange?.Invoke();
    }
}
