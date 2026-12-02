#nullable enable annotations

namespace Tff.Blog.Api.Shell;

/// <summary>
/// Extensions that identify a static asset rather than a post. <c>staticwebapp.config.json</c>
/// rewrites every <c>/post/*</c> request to the shell endpoint, so a request for
/// <c>/post/cover.png</c> arrives here too — it is a missing file, not a page, and must not have
/// post metadata spliced into it.
/// </summary>
public static class StaticFileExtensions
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png",
        ".jpg",
        ".jpeg",
        ".gif",
        ".webp",
        ".avif",
        ".svg",
        ".ico",
        ".bmp",
        ".tiff",
        ".css",
        ".js",
        ".mjs",
        ".map",
        ".json",
        ".xml",
        ".txt",
        ".webmanifest",
        ".woff",
        ".woff2",
        ".ttf",
        ".otf",
        ".eot",
        ".pdf",
        ".zip",
        ".gz",
        ".wasm",
        ".mp3",
        ".mp4",
        ".webm",
    };

    /// <summary>
    /// True when <paramref name="slug"/> ends in a known asset extension. Slugs that merely contain
    /// a dot are not affected: <c>dotnet-8.0</c> ends in <c>.0</c> and <c>asp.net-core</c> in
    /// <c>.net-core</c>, neither of which is in the list.
    /// </summary>
    public static bool IsMatch(string? slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return false;
        }

        var extension = Path.GetExtension(slug);

        return !string.IsNullOrEmpty(extension) && Extensions.Contains(extension);
    }
}
