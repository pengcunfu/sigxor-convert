namespace SigxorConvert.Core;

/// <summary>一批转换使用的选项（已通过校验）。</summary>
public sealed record ConversionOptions
{
    public string Format { get; init; } = ImageFormatCatalog.DefaultFormat;
    public string? OutputDirectory { get; init; }
    public int Quality { get; init; } = ImageFormatCatalog.DefaultQuality;
    public bool OverwriteExisting { get; init; }
    /// <summary>最大宽度（像素），0 表示不限制。</summary>
    public int MaxWidth { get; init; }
    /// <summary>最大高度（像素），0 表示不限制。</summary>
    public int MaxHeight { get; init; }
}

/// <summary>单个文件的转换结果（界面与 bridge 返回使用）。</summary>
public sealed record ConversionItemResult(string Input, string? Output, bool Success, string? Error);

/// <summary>进度回调载荷。</summary>
public sealed record ConversionProgress(int ProcessedFiles, int TotalFiles, string CurrentFile);

/// <summary>一批转换的汇总结果。</summary>
public sealed record ConversionBatchResult(IReadOnlyList<ConversionItemResult> Results)
{
    public int SuccessCount => Results.Count(item => item.Success);
    public int TotalCount => Results.Count;
}
