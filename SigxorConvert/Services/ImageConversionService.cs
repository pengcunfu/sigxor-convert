using SigxorConvert.Core;
using ImageMagick;

namespace SigxorConvert.Services;

/// <summary>
/// 批量图片格式转换：按 ConversionPlanner 生成的计划逐个用 Magick.NET 解码并写出。
/// 支持质量、最大尺寸限制、透明通道在非透明格式上铺白底，以及取消。
/// </summary>
public sealed class ImageConversionService
{
    /// <summary>
    /// 转换一批文件：单个文件失败不会中断整批，失败原因写入对应结果行。
    /// </summary>
    public Task<ConversionBatchResult> ConvertAsync(
        IReadOnlyList<string> inputFiles,
        ConversionOptions options,
        IProgress<ConversionProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            var results = new List<ConversionItemResult>(inputFiles.Count);

            for (int i = 0; i < inputFiles.Count; i++)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                string inputFile = inputFiles[i];
                try
                {
                    if (!File.Exists(inputFile))
                    {
                        results.Add(new ConversionItemResult(inputFile, null, false, "文件不存在"));
                    }
                    else
                    {
                        (ConversionPlan? plan, string? error) = ConversionPlanner.Plan(
                            inputFile,
                            options.Format,
                            options.OutputDirectory,
                            options.Quality,
                            options.MaxWidth,
                            options.MaxHeight,
                            options.OverwriteExisting);

                        if (plan is null)
                        {
                            results.Add(new ConversionItemResult(inputFile, null, false, error));
                        }
                        else
                        {
                            ConvertOne(plan);
                            results.Add(new ConversionItemResult(inputFile, plan.OutputFile, true, null));
                        }
                    }
                }
                catch (Exception ex)
                {
                    results.Add(new ConversionItemResult(inputFile, null, false, ex.Message));
                }

                progress?.Report(new ConversionProgress(i + 1, inputFiles.Count, inputFile));
            }

            return new ConversionBatchResult(results);
        }, cancellationToken);
    }

    private static void ConvertOne(ConversionPlan plan)
    {
        string? directory = Path.GetDirectoryName(plan.OutputFile);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            Directory.CreateDirectory(directory);

        // MagickImage 构造时整幅解码，随后写回同一路径也是安全的。
        using var image = new MagickImage(plan.InputFile);

        if (plan.Format.IsOpaque && image.HasAlpha)
        {
            image.BackgroundColor = MagickColors.White;
            image.Alpha(AlphaOption.Remove);
        }

        if (plan.MaxWidth > 0 || plan.MaxHeight > 0)
        {
            string geometryText =
                $"{(plan.MaxWidth > 0 ? plan.MaxWidth.ToString() : "0")}x{(plan.MaxHeight > 0 ? plan.MaxHeight.ToString() : "0")}>";
            var geometry = new MagickGeometry(geometryText) { IgnoreAspectRatio = false };
            image.Resize(geometry);
        }

        if (plan.Format.SupportsQuality)
            image.Quality = (uint)Math.Clamp(plan.Quality, 1, 100);

        image.Format = ToMagickFormat(plan.Format);
        image.Write(plan.OutputFile);
    }

    private static MagickFormat ToMagickFormat(ImageFormatSpec format) => format.Id switch
    {
        "png" => MagickFormat.Png,
        "jpg" => MagickFormat.Jpeg,
        "webp" => MagickFormat.WebP,
        "bmp" => MagickFormat.Bmp,
        "gif" => MagickFormat.Gif,
        "tiff" => MagickFormat.Tiff,
        "ico" => MagickFormat.Ico,
        _ => throw new NotSupportedException($"不支持的输出格式: {format.Id}"),
    };
}
