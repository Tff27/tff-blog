using AwesomeAssertions;
using Tff.Blog.Api.Shell;
using Tff.Blog.Shared.Models;

namespace Tff.Blog.Api.Unit.Tests.Shell;

public class PostShellBuilderTests
{
    private const string SiteUrl = "https://www.tiagofonseca.dev";
    private const string Shell = "<!DOCTYPE html><html lang=\"en\"><head><title>Tiago Fonseca - Blog</title></head><body><app /></body></html>";

    [Fact]
    public void Build_InjectsThePostMetadataBeforeTheHeadCloses()
    {
        var result = PostShellBuilder.Build(Shell, CreatePost(), SiteUrl);

        result.Should().Contain("<meta property=\"og:title\" content=\"Test post\" />");
        result.Should().Contain("<meta property=\"og:description\" content=\"A short description\" />");
        result.Should().Contain("<meta name=\"description\" content=\"A short description\" />");
        result.Should().Contain("<meta name=\"twitter:title\" content=\"Test post\" />");
        result.Should().Contain("<meta name=\"twitter:description\" content=\"A short description\" />");
        result.Should().Contain("<meta name=\"twitter:card\" content=\"summary_large_image\" />");
        result.Should().Contain("<link rel=\"canonical\" href=\"https://www.tiagofonseca.dev/post/test-post\" />");

        result.IndexOf("og:title", StringComparison.Ordinal)
            .Should().BeLessThan(result.IndexOf("</head>", StringComparison.Ordinal));
    }

    [Fact]
    public void Build_ReplacesTheDocumentTitle()
    {
        var result = PostShellBuilder.Build(Shell, CreatePost(), SiteUrl);

        result.Should().Contain("<title>Test post - Tiago Fonseca</title>");
        result.Should().NotContain("<title>Tiago Fonseca - Blog</title>");
        result.Should().Contain("</head>");
    }

    [Fact]
    public void Build_UsesTheAbsoluteCoverImage()
    {
        var result = PostShellBuilder.Build(Shell, CreatePost(image: "https://cdn.example.com/cover.png"), SiteUrl);

        result.Should().Contain("<meta property=\"og:image\" content=\"https://cdn.example.com/cover.png\" />");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Build_WithoutACoverImage_FallsBackToTheBrandedCard(string image)
    {
        var result = PostShellBuilder.Build(Shell, CreatePost(image: image), SiteUrl);

        result.Should().Contain($"{SiteUrl}/images/social-card.png");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Build_WithoutADescription_UsesTheTitle(string? description)
    {
        var result = PostShellBuilder.Build(Shell, CreatePost(description: description), SiteUrl);

        result.Should().Contain("<meta property=\"og:description\" content=\"Test post\" />");
    }

    [Fact]
    public void Build_TruncatesTheSocialDescriptionAndKeepsTheFullMetaDescription()
    {
        var description = new string('a', 190) + " supercalifragilistic tail";

        var result = PostShellBuilder.Build(Shell, CreatePost(description: description), SiteUrl);

        result.Should().Contain($"<meta name=\"description\" content=\"{description}\" />");
        result.Should().Contain($"<meta property=\"og:description\" content=\"{new string('a', 190)}…\" />");
        result.Should().Contain($"<meta name=\"twitter:description\" content=\"{new string('a', 190)}…\" />");
    }

    [Fact]
    public void Build_HtmlEncodesTheValues()
    {
        var post = CreatePost(title: "Tom & Jerry", description: "A \"quoted\" <summary>");

        var result = PostShellBuilder.Build(Shell, post, SiteUrl);

        result.Should().Contain("content=\"Tom &amp; Jerry\"");
        result.Should().Contain("content=\"A &quot;quoted&quot; &lt;summary&gt;\"");
        result.Should().NotContain("content=\"Tom & Jerry\"");
    }

    [Fact]
    public void Build_TrimsTrailingSlashesFromTheSiteUrl()
    {
        var result = PostShellBuilder.Build(Shell, CreatePost(), $"{SiteUrl}/");

        result.Should().Contain("href=\"https://www.tiagofonseca.dev/post/test-post\"");
    }

    [Fact]
    public void Build_EscapesTheSlug()
    {
        var result = PostShellBuilder.Build(Shell, CreatePost(slug: "hello world/next"), SiteUrl);

        result.Should().Contain("https://www.tiagofonseca.dev/post/hello%20world%2Fnext");
    }

    [Fact]
    public void Build_WithoutAHeadElement_ReturnsTheShellUnchanged()
    {
        const string shell = "<!DOCTYPE html><html><body><app /></body></html>";

        PostShellBuilder.Build(shell, CreatePost(), SiteUrl).Should().Be(shell);
    }

    [Fact]
    public void Build_WithoutATitle_StillInjectsTheMetadata()
    {
        const string shell = "<!DOCTYPE html><html><head></head><body></body></html>";

        var result = PostShellBuilder.Build(shell, CreatePost(), SiteUrl);

        result.Should().Contain("<meta property=\"og:title\" content=\"Test post\" />");
        result.Should().Contain("</head>");
    }

    [Fact]
    public void Build_WithAnEmptyShell_ReturnsItUnchanged()
    {
        PostShellBuilder.Build(string.Empty, CreatePost(), SiteUrl).Should().BeEmpty();
    }

    [Fact]
    public void Build_WithTheClientShell_EmitsExactlyOneOfEachSocialTag()
    {
        var result = PostShellBuilder.Build(
            AppShell.Html,
            CreatePost(date: new DateTime(2024, 5, 6, 8, 30, 0, DateTimeKind.Utc)),
            SiteUrl);

        CountOf(result, "property=\"og:title\"").Should().Be(1);
        CountOf(result, "property=\"og:description\"").Should().Be(1);
        CountOf(result, "property=\"og:image\"").Should().Be(1);
        CountOf(result, "property=\"og:type\"").Should().Be(1);
        CountOf(result, "property=\"article:author\"").Should().Be(1);
        CountOf(result, "property=\"article:published_time\"").Should().Be(1);
        CountOf(result, "name=\"author\"").Should().Be(1);
        CountOf(result, "name=\"twitter:title\"").Should().Be(1);
        CountOf(result, "name=\"twitter:description\"").Should().Be(1);
        CountOf(result, "name=\"twitter:image\"").Should().Be(1);
        CountOf(result, "name=\"twitter:card\"").Should().Be(1);
        CountOf(result, "name=\"description\"").Should().Be(1);
        CountOf(result, "rel=\"canonical\"").Should().Be(1);
    }

    [Fact]
    public void Build_EmitsTheAuthorAndPublishedDateLinkedInReads()
    {
        var post = CreatePost(date: new DateTime(2024, 5, 6, 8, 30, 0, DateTimeKind.Utc));

        var result = PostShellBuilder.Build(Shell, post, SiteUrl);

        result.Should().Contain("<meta name=\"author\" content=\"Tiago Fonseca\" />");
        result.Should().Contain(
            "<meta property=\"article:author\" content=\"https://www.tiagofonseca.dev/about\" />");
        result.Should().Contain(
            "<meta property=\"article:published_time\" content=\"2024-05-06T08:30:00Z\" />");
    }

    [Fact]
    public void Build_WithoutAPublishedDate_OmitsThePublishedTime()
    {
        var result = PostShellBuilder.Build(Shell, CreatePost(date: default), SiteUrl);

        result.Should().Contain("property=\"article:author\"");
        result.Should().NotContain("article:published_time");
    }

    [Fact]
    public void Build_WithTheClientShell_ReplacesTheStaticBlockInsteadOfAppendingToIt()
    {
        var result = PostShellBuilder.Build(AppShell.Html, CreatePost(), SiteUrl);

        result.Should().Contain("<meta property=\"og:title\" content=\"Test post\" />");
        result.Should().NotContain("property=\"og:title\" content=\"Tiago Fonseca - Blog\"");
        result.Should().NotContain("Articles about software engineering by Tiago Fonseca.");
        result.Should().NotContain("/images/social-card.png");
        result.Should().NotContain("property=\"og:image:width\"");
        result.Should().NotContain("property=\"og:image:height\"");
    }

    private static int CountOf(string haystack, string needle)
    {
        return haystack.Split(needle, StringSplitOptions.None).Length - 1;
    }

    private static PostModel CreatePost(
        string slug = "test-post",
        string title = "Test post",
        string? description = "A short description",
        string image = "https://example.com/cover.png",
        DateTime date = default)
    {
        return new PostModel
        {
            Slug = slug,
            Title = title,
            Description = description!,
            Image = image,
            Date = date,
        };
    }
}
