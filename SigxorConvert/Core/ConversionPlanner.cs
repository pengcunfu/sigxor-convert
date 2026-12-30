namespace SigxorConvert.Core;

/// <summary>单个文件的转换计划：已解析的输入 / 输出路径与格式参数。</summary>
/// <param name="InputFile">源文件完整路径。</param>
/// <param name="OutputFile">目标文件完整路径。</param>
/// <param name="Format">目标格式。</param>
/// <param name="Quality">有损质量 1–100。</param>
/// <param name="MaxWidth">最大宽度，0 为不限制。</param>
/// <param name="MaxHeight">最大高度，0 为不限制。</param>
public sealed record ConversionPlan(
    string InputFile,
    string OutputFile,
    ImageFormatSpec Format,
    int Quality,
    int MaxWidth,
    int MaxHeight);

/// <summary>把一个输入文件 + 选项解析成可执行的转换计划；不合法时返回中文错误信息。</summary>
public static class ConversionPlanner
{
    /// <summary>校验并生成转换计划（纯函数，不访问磁盘）。</summary>
    public static (ConversionPlan? Plan, string? Error) Plan(
        string inputFile,
        string format,
        string? outputDirectory,
        int quality,
        int maxWidth,
        int maxHeight,
        bool overwriteExisting)
    {
        if (string.IsNullOrWhiteSpace(inputFile))
            return (null, "输入文件路径为空");

        if (!ImageFormatCatalog.IsSupportedInput(inputFile))
            return (null, $"不支持的文件格式: {Path.GetExtension(inputFile)}");

        ImageFormatSpec? spec = ImageFormatCatalog.Find(format);
        if (spec is null)
            return (null, $"不支持的输出格式: {format}");

        if (quality < 1 || quality > 100)
            return (null, "质量需在 1–100 之间");

        if (maxWidth < 0 || maxHeight < 0)
            return (null, "最大宽度 / 高度不能为负数");

        string outputFile = BuildOutputPath(inputFile, outputDirectory, spec);

        if (!overwriteExisting)
        {
            if (IsSamePath(inputFile, outputFile))
                return (null, "输出文件会覆盖源文件，请更换输出格式或输出目录");
            if (File.Exists(outputFile))
                return (null, "输出文件已存在且未选择覆盖");
        }

        return (new ConversionPlan(inputFile, outputFile, spec, quality, maxWidth, maxHeight), null);
    }

    /// <summary>
    /// 计算输出文件路径：输出目录留空时与源文件同目录；文件名沿用源文件主名，扩展名换为目标格式。
    /// </summary>
    public static string BuildOutputPath(string inputFile, string? outputDirectory, ImageFormatSpec spec)
    {
        string directory = string.IsNullOrWhiteSpace(outputDirectory)
            ? Path.GetDirectoryName(inputFile) ?? Directory.GetCurrentDirectory()
            : outputDirectory;
        string name = Path.GetFileNameWithoutExtension(inputFile) + spec.Extension;
        return Path.Combine(directory, name);
    }

    /// <summary>规范化后比较两个路径是否指向同一文件（Windows 不区分大小写）。</summary>
    public static bool IsSamePath(string left, string right)
    {
        try
        {
            return string.Equals(
                Path.GetFullPath(left),
                Path.GetFullPath(right),
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }
    }
}
