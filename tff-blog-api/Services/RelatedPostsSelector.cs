#nullable enable annotations

using Tff.Blog.Shared.Models;

namespace Tff.Blog.Api.Services;

/// <summary>
/// Picks the posts most related to a given slug: candidates are ranked by how many tags they
/// share with the current post, then by newest date. When fewer than <c>limit</c> posts share a
/// tag, the remaining slots are filled with the newest other posts, so a tag-less post still
/// surfaces something useful.
/// </summary>
internal static class RelatedPostsSelector
{
    internal const int DefaultLimit = 3;

    internal static List<PostModel> Select(IReadOnlyList<PostModel> posts, string slug, int limit = DefaultLimit)
    {
        ArgumentNullException.ThrowIfNull(posts);
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);

        if (limit <= 0)
        {
            return [];
        }

        var current = posts.FirstOrDefault(post => IsSameSlug(post, slug));

        if (current is null)
        {
            return [];
        }

        var currentTags = NormalizeTags(current.Tags);

        return posts
            .Where(post => !IsSameSlug(post, slug) && !string.IsNullOrWhiteSpace(post.Slug))
            .Select(post => new { Post = post, SharedTags = CountSharedTags(post.Tags, currentTags) })
            .OrderByDescending(candidate => candidate.SharedTags)
            .ThenByDescending(candidate => candidate.Post.Date)
            .ThenBy(candidate => candidate.Post.Title, StringComparer.Ordinal)
            .ThenBy(candidate => candidate.Post.Slug, StringComparer.Ordinal)
            .Take(limit)
            .Select(candidate => candidate.Post)
            .ToList();
    }

    private static bool IsSameSlug(PostModel post, string slug)
    {
        return string.Equals(post.Slug, slug, StringComparison.OrdinalIgnoreCase);
    }

    private static HashSet<string> NormalizeTags(IEnumerable<string>? tags)
    {
        return tags is null
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : tags
                .Where(tag => !string.IsNullOrWhiteSpace(tag))
                .Select(tag => tag.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static int CountSharedTags(IEnumerable<string>? tags, HashSet<string> currentTags)
    {
        if (tags is null || currentTags.Count == 0)
        {
            return 0;
        }

        return tags
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(tag => tag.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count(currentTags.Contains);
    }
}
