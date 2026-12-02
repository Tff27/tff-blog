using AwesomeAssertions;
using Tff.Blog.Api.Services;
using Tff.Blog.Shared.Models;

namespace Tff.Blog.Api.Unit.Tests.Services;

public class RelatedPostsSelectorTests
{
    [Fact]
    public void Select_RanksPostsBySharedTagCountBeforeDate()
    {
        var posts = new List<PostModel>
        {
            Post("current", new DateTime(2024, 1, 1), "dotnet", "blazor"),
            Post("two-shared", new DateTime(2020, 1, 1), "dotnet", "blazor"),
            Post("one-shared-newer", new DateTime(2025, 1, 1), "dotnet"),
            Post("no-shared-newest", new DateTime(2026, 1, 1), "css"),
        };

        var related = RelatedPostsSelector.Select(posts, "current");

        related.Select(post => post.Slug).Should().ContainInOrder(
            "two-shared",
            "one-shared-newer",
            "no-shared-newest");
    }

    [Fact]
    public void Select_BreaksTagTiesByNewestDate()
    {
        var posts = new List<PostModel>
        {
            Post("current", new DateTime(2024, 1, 1), "dotnet"),
            Post("older", new DateTime(2023, 1, 1), "dotnet"),
            Post("newer", new DateTime(2025, 1, 1), "dotnet"),
        };

        var related = RelatedPostsSelector.Select(posts, "current", limit: 2);

        related.Select(post => post.Slug).Should().ContainInOrder("newer", "older");
    }

    [Fact]
    public void Select_FillsRemainingSlotsWithNewestOtherPosts()
    {
        var posts = new List<PostModel>
        {
            Post("current", new DateTime(2024, 1, 1), "dotnet"),
            Post("shared", new DateTime(2020, 1, 1), "dotnet"),
            Post("newest", new DateTime(2026, 1, 1), "css"),
            Post("middle", new DateTime(2025, 1, 1), "html"),
        };

        var related = RelatedPostsSelector.Select(posts, "current", limit: 3);

        related.Select(post => post.Slug).Should().ContainInOrder("shared", "newest", "middle");
    }

    [Fact]
    public void Select_MatchesTagsAndSlugCaseInsensitively()
    {
        var posts = new List<PostModel>
        {
            Post("Current", new DateTime(2024, 1, 1), "DotNet"),
            Post("related", new DateTime(2023, 1, 1), " dotnet "),
        };

        var related = RelatedPostsSelector.Select(posts, "current");

        related.Should().ContainSingle().Which.Slug.Should().Be("related");
    }

    [Fact]
    public void Select_ExcludesTheCurrentPost()
    {
        var posts = new List<PostModel>
        {
            Post("current", new DateTime(2024, 1, 1), "dotnet"),
            Post("related", new DateTime(2023, 1, 1), "dotnet"),
        };

        var related = RelatedPostsSelector.Select(posts, "current");

        related.Should().ContainSingle().Which.Slug.Should().Be("related");
    }

    [Fact]
    public void Select_WhenSlugIsUnknown_ReturnsEmpty()
    {
        var posts = new List<PostModel> { Post("current", new DateTime(2024, 1, 1), "dotnet") };

        var related = RelatedPostsSelector.Select(posts, "missing");

        related.Should().BeEmpty();
    }

    [Fact]
    public void Select_WithNonPositiveLimit_ReturnsEmpty()
    {
        var posts = new List<PostModel>
        {
            Post("current", new DateTime(2024, 1, 1), "dotnet"),
            Post("related", new DateTime(2023, 1, 1), "dotnet"),
        };

        RelatedPostsSelector.Select(posts, "current", limit: 0).Should().BeEmpty();
    }

    [Fact]
    public void Select_SkipsPostsWithoutASlug()
    {
        var posts = new List<PostModel>
        {
            Post("current", new DateTime(2024, 1, 1), "dotnet"),
            Post(string.Empty, new DateTime(2026, 1, 1), "dotnet"),
            Post("related", new DateTime(2023, 1, 1), "dotnet"),
        };

        var related = RelatedPostsSelector.Select(posts, "current");

        related.Should().ContainSingle().Which.Slug.Should().Be("related");
    }

    [Fact]
    public void Select_WithNullTags_DoesNotThrow()
    {
        var current = Post("current", new DateTime(2024, 1, 1));
        current.Tags = null!;
        var candidate = Post("related", new DateTime(2023, 1, 1));
        candidate.Tags = null!;

        var related = RelatedPostsSelector.Select([current, candidate], "current");

        related.Should().ContainSingle().Which.Slug.Should().Be("related");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Select_WithBlankSlug_ThrowsArgumentException(string? slug)
    {
        var posts = new List<PostModel> { Post("current", new DateTime(2024, 1, 1), "dotnet") };

        var act = () => RelatedPostsSelector.Select(posts, slug!);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Select_WithNullPosts_ThrowsArgumentNullException()
    {
        var act = () => RelatedPostsSelector.Select(null!, "current");

        act.Should().Throw<ArgumentNullException>();
    }

    private static PostModel Post(string slug, DateTime date, params string[] tags) => new()
    {
        Title = slug,
        Slug = slug,
        Date = date,
        Tags = tags,
    };
}
