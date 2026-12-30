using SigxorConvert.Core;

namespace SigxorConvert.Tests;

public sealed class ImageFormatCatalogTests
{
    [Theory]
    [InlineData("png", "png")]
    [InlineData(".PNG", "png")]
    [InlineData("jpeg", "jpg")]
    [InlineData(".JPG", "jpg")]
    [InlineData("tif", "tiff")]
    [InlineData("WebP", "webp")]
    public void Find_NormalizesKnownFormats(string input, string expectedId)
    {
        ImageFormatSpec? spec = ImageFormatCatalog.Find(input);

        Assert.NotNull(spec);
        Assert.Equal(expectedId, spec!.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("xyz")]
    public void Find_ReturnsNullForUnknownFormats(string? input)
    {
        Assert.Null(ImageFormatCatalog.Find(input));
    }

    [Theory]
    [InlineData("a.png", true)]
    [InlineData("C:\\dir\\b.JPEG", true)]
    [InlineData("c.tif", true)]
    [InlineData("d.webp", true)]
    [InlineData("e.txt", false)]
    [InlineData("noext", false)]
    public void IsSupportedInput_ChecksExtension(string path, bool expected)
    {
        Assert.Equal(expected, ImageFormatCatalog.IsSupportedInput(path));
    }

    [Fact]
    public void Formats_AllHaveDistinctIdsAndExtensions()
    {
        Assert.Equal(
            ImageFormatCatalog.Formats.Count,
            ImageFormatCatalog.Formats.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(
            ImageFormatCatalog.Formats.Count,
            ImageFormatCatalog.Formats.Select(item => item.Extension).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }
}
