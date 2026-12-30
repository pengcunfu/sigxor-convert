namespace SigxorConvert.Core;

/// <summary>一种输出图片格式的定义。</summary>
/// <param name="Id">对外使用的格式 id（小写，既是 UI 选项也是 bridge 参数）。</param>
/// <param name="Label">界面显示名。</param>
/// <param name="Extension">输出文件扩展名（带点）。</param>
/// <param name="IsOpaque">不支持透明通道，带 alpha 的图片转换时铺白底。</param>
/// <param name="SupportsQuality">是否接受有损质量参数（1–100）。</param>
public sealed record ImageFormatSpec(
    string Id,
    string Label,
    string Extension,
    bool IsOpaque,
    bool SupportsQuality);

/// <summary>支持的输入扩展名与可选的输出格式，以及格式名归一化。</summary>
public static class ImageFormatCatalog
{
    public const string DefaultFormat = "png";
    public const int DefaultQuality = 95;

    /// <summary>支持的输入扩展名（按文件扩展名判定）。</summary>
    public static readonly IReadOnlyList<string> SupportedInputExtensions =
    [
        ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tiff", ".tif", ".webp", ".ico",
    ];

    /// <summary>可选的输出格式，顺序即界面下拉框顺序。</summary>
    public static readonly IReadOnlyList<ImageFormatSpec> Formats =
    [
        new("png", "PNG", ".png", IsOpaque: false, SupportsQuality: true),
        new("jpg", "JPG", ".jpg", IsOpaque: true, SupportsQuality: true),
        new("webp", "WebP", ".webp", IsOpaque: false, SupportsQuality: true),
        new("bmp", "BMP", ".bmp", IsOpaque: true, SupportsQuality: false),
        new("gif", "GIF", ".gif", IsOpaque: false, SupportsQuality: false),
        new("tiff", "TIFF", ".tiff", IsOpaque: false, SupportsQuality: true),
        new("ico", "ICO", ".ico", IsOpaque: false, SupportsQuality: false),
    ];

    /// <summary>把用户 / 桥接传入的格式名归一化为格式定义；兼容 .png、jpeg、tif 等写法。</summary>
    public static ImageFormatSpec? Find(string? format)
    {
        if (string.IsNullOrWhiteSpace(format))
            return null;

        string normalized = format.Trim().TrimStart('.').ToLowerInvariant();
        normalized = normalized switch
        {
            "jpeg" => "jpg",
            "tif" => "tiff",
            _ => normalized,
        };
        return Formats.FirstOrDefault(item => string.Equals(item.Id, normalized, StringComparison.Ordinal));
    }

    /// <summary>是否支持作为输入图片格式。</summary>
    public static bool IsSupportedInput(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;
        string extension = Path.GetExtension(path);
        return SupportedInputExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase);
    }
}
