using SigxorConvert.Core;

namespace SigxorConvert.Tests;

public sealed class ConversionPlannerTests
{
    [Fact]
    public void BuildOutputPath_SameDirectoryWhenOutputEmpty()
    {
        ImageFormatSpec spec = ImageFormatCatalog.Find("jpg")!;

        string output = ConversionPlanner.BuildOutputPath(@"C:\Pictures\photo.png", null, spec);

        Assert.Equal(@"C:\Pictures\photo.jpg", output);
    }

    [Fact]
    public void BuildOutputPath_UsesOutputDirectoryWhenGiven()
    {
        ImageFormatSpec spec = ImageFormatCatalog.Find("webp")!;

        string output = ConversionPlanner.BuildOutputPath(@"C:\Pictures\photo.png", @"D:\Out", spec);

        Assert.Equal(@"D:\Out\photo.webp", output);
    }

    [Theory]
    [InlineData("", "png", @"C:\a\", 1, 0, 0, true)]
    [InlineData(@"C:\a\pic.png", "xyz", "", 95, 0, 0, true)]
    [InlineData(@"C:\a\pic.txt", "png", "", 95, 0, 0, true)]
    [InlineData(@"C:\a\pic.png", "png", "", 0, 0, 0, true)]
    [InlineData(@"C:\a\pic.png", "png", "", 101, 0, 0, true)]
    [InlineData(@"C:\a\pic.png", "png", "", 95, -1, 0, true)]
    [InlineData(@"C:\a\pic.png", "png", "", 95, 0, -5, true)]
    public void Plan_RejectsInvalidInput(
        string input,
        string format,
        string outputDir,
        int quality,
        int maxWidth,
        int maxHeight,
        bool overwrite)
    {
        (ConversionPlan? plan, string? error) = ConversionPlanner.Plan(
            input, format, outputDir, quality, maxWidth, maxHeight, overwrite);

        Assert.Null(plan);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void Plan_SamePathWithoutOverwrite_IsRejected()
    {
        (ConversionPlan? plan, string? error) = ConversionPlanner.Plan(
            @"C:\a\pic.png", "png", null, 95, 0, 0, overwriteExisting: false);

        Assert.Null(plan);
        Assert.Contains("覆盖源文件", error);
    }

    [Fact]
    public void Plan_SamePathWithOverwrite_IsAllowed()
    {
        (ConversionPlan? plan, string? error) = ConversionPlanner.Plan(
            @"C:\a\pic.png", "png", null, 95, 0, 0, overwriteExisting: true);

        Assert.Null(error);
        Assert.NotNull(plan);
        Assert.Equal(@"C:\a\pic.png", plan!.OutputFile);
        Assert.Equal("png", plan.Format.Id);
    }

    [Fact]
    public void Plan_ExistingOutputWithoutOverwrite_IsRejected()
    {
        string dir = Path.Combine(Path.GetTempPath(), "SigxorConvert-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string source = Path.Combine(dir, "a.png");
            string existing = Path.Combine(dir, "a.jpg");
            File.WriteAllBytes(source, []);
            File.WriteAllBytes(existing, []);

            (ConversionPlan? plan, string? error) = ConversionPlanner.Plan(
                source, "jpg", null, 95, 0, 0, overwriteExisting: false);

            Assert.Null(plan);
            Assert.Contains("已存在", error);

            (ConversionPlan? overwritePlan, string? overwriteError) = ConversionPlanner.Plan(
                source, "jpg", null, 95, 0, 0, overwriteExisting: true);
            Assert.Null(overwriteError);
            Assert.NotNull(overwritePlan);
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { /* 忽略清理失败 */ }
        }
    }
}
