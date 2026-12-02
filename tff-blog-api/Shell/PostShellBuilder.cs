#nullable enable annotations

using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Tff.Blog.Api.Feeds;
using Tff.Blog.Shared.Formatting;
using Tff.Blog.Shared.Models;

namespace Tff.Blog.Api.Shell;

/// <summary>
/// Rewrites the SPA shell so link unfurlers — which never execute Blazor — receive the post's
/// title, summary and cover image inside the served HTML instead of the generic site metadata.
/// Pure and side-effect free: the shell goes in, the shell with metadata comes out.
/// </summary>
public static class PostShellBuilder
{
    internal const string SiteName = "Tiago Fonseca - Blog";
    internal const string SiteNameSuffix = " - Tiago Fonseca";
    internal const string FallbackImagePath = "/images/social-card.png";
    internal const string AuthorPath = "/about";

    private const string HeadClose = "</head>";
    private const string TitleOpen = "<title";
    private const string TitleClose = "</title>";

    /// <summary>
    /// Matches a social meta tag together with the whitespace and line break around it, so removing
    /// the shell's static block leaves no blank lines behind. <c>article:*</c> and <c>author</c> are
    /// included because the post shell emits its own: LinkedIn reads them for the author and
    /// published-date fields, and a leftover static copy would be the first match it finds.
    /// </summary>
    private static readonly Regex SocialMetaTag = new(
        """[ \t]*<meta\b[^>]*\b(?:property|name)\s*=\s*"(?:(?:og|twitter|article):[^"]*|author)"[^>]*>[ \t]*\r?\n?""",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Returns <paramref name="shell"/> with the document title replaced and the description,
    /// canonical, Open Graph and Twitter tags injected before <c>&lt;/head&gt;</c>. A shell with
    /// no <c>&lt;/head&gt;</c> is returned untouched rather than corrupted.
    /// </summary>
    /// <remarks>
    /// The shell is the client's real <c>index.html</c>, which carries a static <c>og:*</c> /
    /// <c>twitter:*</c> block so that every shared URL has a branded card. That block is removed
    /// first: unfurlers take the first matching tag they find, so appending the post's tags would
    /// leave the site-wide title and card winning over the post's own.
    /// </remarks>
    public static string Build(string shell, PostModel post, string siteUrl)
    {
        if (string.IsNullOrEmpty(shell))
        {
            return shell;
        }

        var headCloseIndex = shell.IndexOf(HeadClose, StringComparison.OrdinalIgnoreCase);

        if (headCloseIndex < 0)
        {
            return shell;
        }

        var root = siteUrl.TrimEnd('/');
        var title = post.Title ?? string.Empty;
        var description = string.IsNullOrWhiteSpace(post.Description) ? title : post.Description;
        var shareDescription = PostSummary.ForSocialShare(description);
        var image = string.IsNullOrWhiteSpace(post.Image)
            ? $"{root}{FallbackImagePath}"
            : post.Image;
        var url = $"{root}/post/{Uri.EscapeDataString(post.Slug ?? string.Empty)}";
        var publishedAt = post.Date == default ? null : FeedFormatting.Rfc3339(post.Date);

        var withTitle = ReplaceTitle(SocialMetaTag.Replace(shell, string.Empty), title);
        var headCloseAfterTitle = withTitle.IndexOf(HeadClose, StringComparison.OrdinalIgnoreCase);

        if (headCloseAfterTitle < 0)
        {
            return withTitle;
        }

        var metadata = BuildMetadata(
            description,
            shareDescription,
            url,
            title,
            image,
            $"{root}{AuthorPath}",
            publishedAt);

        return withTitle[..headCloseAfterTitle] + metadata + withTitle[headCloseAfterTitle..];
    }

    private static string ReplaceTitle(string shell, string title)
    {
        var closeIndex = shell.IndexOf(TitleClose, StringComparison.OrdinalIgnoreCase);

        if (closeIndex < 0)
        {
            return shell;
        }

        var openIndex = shell.LastIndexOf(TitleOpen, closeIndex, StringComparison.OrdinalIgnoreCase);

        if (openIndex < 0)
        {
            return shell;
        }

        var element = $"<title>{Encode(title + SiteNameSuffix)}</title>";

        return shell[..openIndex] + element + shell[(closeIndex + TitleClose.Length)..];
    }

    private static string BuildMetadata(
        string description,
        string shareDescription,
        string url,
        string title,
        string image,
        string authorUrl,
        string? publishedAt)
    {
        var encodedTitle = Encode(title);
        var encodedDescription = Encode(description);
        var encodedShareDescription = Encode(shareDescription);
        var encodedUrl = Encode(url);
        var encodedImage = Encode(image);

        var builder = new StringBuilder();

        AppendTag(builder, "link", "rel=\"canonical\"", $"href=\"{encodedUrl}\"");
        AppendTag(builder, "meta", $"name=\"description\"", $"content=\"{encodedDescription}\"");
        AppendTag(builder, "meta", "name=\"author\"", $"content=\"{Encode(FeedConstants.Author)}\"");

        AppendTag(builder, "meta", "property=\"og:type\"", "content=\"article\"");
        AppendTag(builder, "meta", "property=\"og:site_name\"", $"content=\"{Encode(SiteName)}\"");
        AppendTag(builder, "meta", "property=\"og:locale\"", "content=\"en_US\"");
        AppendTag(builder, "meta", "property=\"og:url\"", $"content=\"{encodedUrl}\"");
        AppendTag(builder, "meta", "property=\"og:title\"", $"content=\"{encodedTitle}\"");
        AppendTag(builder, "meta", "property=\"og:description\"", $"content=\"{encodedShareDescription}\"");
        AppendTag(builder, "meta", "property=\"og:image\"", $"content=\"{encodedImage}\"");
        AppendTag(builder, "meta", "property=\"og:image:alt\"", $"content=\"{encodedTitle}\"");

        // LinkedIn's Post Inspector reads the article author and publish date from these; without
        // them a shared post previews with an empty author line and no date.
        AppendTag(builder, "meta", "property=\"article:author\"", $"content=\"{Encode(authorUrl)}\"");

        if (publishedAt is not null)
        {
            AppendTag(builder, "meta", "property=\"article:published_time\"", $"content=\"{publishedAt}\"");
        }

        AppendTag(builder, "meta", "name=\"twitter:card\"", "content=\"summary_large_image\"");
        AppendTag(builder, "meta", "name=\"twitter:creator\"", "content=\"@tff_27\"");
        AppendTag(builder, "meta", "name=\"twitter:url\"", $"content=\"{encodedUrl}\"");
        AppendTag(builder, "meta", "name=\"twitter:title\"", $"content=\"{encodedTitle}\"");
        AppendTag(builder, "meta", "name=\"twitter:description\"", $"content=\"{encodedShareDescription}\"");
        AppendTag(builder, "meta", "name=\"twitter:image\"", $"content=\"{encodedImage}\"");
        AppendTag(builder, "meta", "name=\"twitter:image:alt\"", $"content=\"{encodedTitle}\"");

        return builder.Append('\n').ToString();
    }

    private static void AppendTag(StringBuilder builder, string element, string attribute, string value)
    {
        builder.Append('\n').Append("    <").Append(element).Append(' ').Append(attribute).Append(' ').Append(value).Append(" />");
    }

    private static string Encode(string? value)
    {
        return WebUtility.HtmlEncode(value ?? string.Empty);
    }
}
