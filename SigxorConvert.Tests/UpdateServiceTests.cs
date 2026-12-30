using SigxorConvert.Services;

namespace SigxorConvert.Tests;

public sealed class UpdateServiceTests
{
    [Fact]
    public void ParseManifest_ReturnsNewerVersion()
    {
        const string json = """{"version":"0.2.0","url":"https://example.com/SigxorConvert.exe","sha256":"abc"}""";

        UpdateInfo? info = UpdateService.ParseManifest(json, "0.1.0");

        Assert.NotNull(info);
        Assert.Equal("0.2.0", info!.Version);
        Assert.Equal("https://example.com/SigxorConvert.exe", info.DownloadUrl);
        Assert.Equal("abc", info.Sha256);
    }

    [Theory]
    [InlineData("0.1.0", "0.1.0")]
    [InlineData("0.0.9", "0.1.0")]
    public void ParseManifest_ReturnsNullWhenNotNewer(string manifestVersion, string current)
    {
        string json = $$"""{"version":"{{manifestVersion}}","url":"https://example.com/SigxorConvert.exe"}""";

        Assert.Null(UpdateService.ParseManifest(json, current));
    }

    [Fact]
    public void ParseManifest_RejectsInvalidJson()
    {
        Assert.Throws<InvalidOperationException>(() => UpdateService.ParseManifest("not json", "0.1.0"));
    }

    [Fact]
    public void ParseManifest_RejectsMissingVersion()
    {
        Assert.Throws<InvalidOperationException>(() =>
            UpdateService.ParseManifest("""{"url":"https://example.com/a.exe"}""", "0.1.0"));
    }

    [Fact]
    public void ParseManifest_RejectsMissingUrlWhenNewer()
    {
        Assert.Throws<InvalidOperationException>(() =>
            UpdateService.ParseManifest("""{"version":"0.2.0"}""", "0.1.0"));
    }

    [Theory]
    [InlineData("1.2.3", 1, 2, 3)]
    [InlineData("v1.2", 1, 2, 0)]
    public void TryParseVersion_ParsesNumbers(string text, int major, int minor, int build)
    {
        Assert.True(UpdateService.TryParseVersion(text, out Version version));
        Assert.Equal(new Version(major, minor, build), version);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("1.2.3.4")]
    [InlineData("1.x.3")]
    public void TryParseVersion_RejectsInvalid(string text)
    {
        Assert.False(UpdateService.TryParseVersion(text, out _));
    }
}
