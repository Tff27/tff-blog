using AwesomeAssertions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Tff.Blog.Client.Services;
using Tff.Blog.Client.Shared.Organisms;
using Tff.Blog.Shared.Models;

namespace Tff.Blog.Client.Unit.Tests.Shared.Organisms;

public class RelatedPostsComponentTests : BunitContext
{
    private readonly IBlogContentService _contentService = Substitute.For<IBlogContentService>();

    public RelatedPostsComponentTests()
    {
        Services.AddSingleton(_contentService);
        Services.AddLogging();
    }

    [Fact]
    public void RelatedPosts_RendersACardPerPost()
    {
        _contentService.GetRelatedPostsAsync("current", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(BlogContentResult<IReadOnlyList<PostModel>>.Success(
                [CreatePost("First post", "first-post"), CreatePost("Second post", "second-post")])));

        var cut = Render<RelatedPostsComponent>(parameters => parameters.Add(component => component.Slug, "current"));

        cut.FindAll(".post-card").Should().HaveCount(2);
        cut.Find(".related-posts__heading").TextContent.Should().Contain("Keep reading");
        cut.Markup.Should().Contain("First post").And.Contain("Second post");
    }

    [Fact]
    public void RelatedPosts_WhenThereAreNoRelatedPosts_HidesTheSection()
    {
        _contentService.GetRelatedPostsAsync("current", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(BlogContentResult<IReadOnlyList<PostModel>>.Success([])));

        var cut = Render<RelatedPostsComponent>(parameters => parameters.Add(component => component.Slug, "current"));

        cut.FindAll(".related-posts").Should().BeEmpty();
    }

    [Fact]
    public void RelatedPosts_WhenLoadingFails_HidesTheSectionWithoutAnError()
    {
        _contentService.GetRelatedPostsAsync("current", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(BlogContentResult<IReadOnlyList<PostModel>>.Failure("Content unavailable")));

        var cut = Render<RelatedPostsComponent>(parameters => parameters.Add(component => component.Slug, "current"));

        cut.FindAll(".related-posts").Should().BeEmpty();
        cut.FindAll(".content-error").Should().BeEmpty();
    }

    [Fact]
    public void RelatedPosts_WhenLoadingThrows_HidesTheSectionWithoutAnError()
    {
        _contentService.GetRelatedPostsAsync("current", Arg.Any<CancellationToken>())
            .Returns(Task.FromException<BlogContentResult<IReadOnlyList<PostModel>>>(
                new InvalidOperationException("boom")));

        var cut = Render<RelatedPostsComponent>(parameters => parameters.Add(component => component.Slug, "current"));

        cut.FindAll(".related-posts").Should().BeEmpty();
        cut.FindAll(".content-error").Should().BeEmpty();
    }

    [Fact]
    public void RelatedPosts_RequestsTheGivenSlug()
    {
        _contentService.GetRelatedPostsAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(BlogContentResult<IReadOnlyList<PostModel>>.Success([])));

        Render<RelatedPostsComponent>(parameters => parameters.Add(component => component.Slug, "current"));

        _contentService.Received(1).GetRelatedPostsAsync("current", Arg.Any<CancellationToken>());
    }

    private static PostModel CreatePost(string title, string slug) => new()
    {
        Title = title,
        Slug = slug,
        Description = "A description",
        Image = "https://example.com/cover.png",
        Date = new DateTime(2024, 1, 1),
        Tags = ["dotnet"],
        Text = "Body",
    };
}
