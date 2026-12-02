using AwesomeAssertions;
using Tff.Blog.Api.Shell;

namespace Tff.Blog.Api.Unit.Tests.Shell;

public class StaticFileExtensionsTests
{
    [Theory]
    [InlineData("cover.png")]
    [InlineData("cover.PNG")]
    [InlineData("photo.jpeg")]
    [InlineData("icon.svg")]
    [InlineData("app.css")]
    [InlineData("app.js")]
    [InlineData("blazor.boot.json")]
    [InlineData("sitemap.xml")]
    [InlineData("robots.txt")]
    [InlineData("font.woff2")]
    [InlineData("dotnet.wasm")]
    [InlineData("article.pdf")]
    [InlineData("styles.less")]
    [InlineData("feed.rss")]
    [InlineData("setup.exe")]
    [InlineData("report.doc")]
    [InlineData("deck.ppt")]
    [InlineData("sheet.xls")]
    [InlineData("backup.rar")]
    [InlineData("image.iso")]
    [InlineData("clip.m4v")]
    [InlineData("design.psd")]
    [InlineData("vector.ai")]
    [InlineData("movie.mov")]
    [InlineData("sound.wav")]
    [InlineData("payload.torrent")]
    public void IsMatch_ForAnAssetExtension_ReturnsTrue(string slug)
    {
        StaticFileExtensions.IsMatch(slug).Should().BeTrue();
    }

    [Theory]
    [InlineData("moving-my-blazor-webassembly-blog-to-hashnode-headless-cms")]
    [InlineData("dotnet-8.0")]
    [InlineData("asp.net-core")]
    [InlineData("whats-new-in-csharp-12")]
    [InlineData("v1.2.3")]
    [InlineData("post-with-a-trailing-dot.")]
    [InlineData("")]
    [InlineData(null)]
    public void IsMatch_ForASlug_ReturnsFalse(string? slug)
    {
        StaticFileExtensions.IsMatch(slug).Should().BeFalse();
    }
}
