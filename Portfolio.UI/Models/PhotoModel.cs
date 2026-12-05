using System.Text.Json.Serialization;

namespace Portfolio.UI.Models;

/// <summary>
/// One photograph in the photo catalog, which the owner manages at /photography/manage.
/// </summary>
public sealed record PhotoModel
{
    /// <summary>The web folder that relative <see cref="File"/> and <see cref="Thumbnail"/> paths live in.</summary>
    public const string ImageFolder = "img/photography/";

    /// <summary>A stable, unique id, also used in the stored images' names.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>The full-size image: an http(s) URL, a site-rooted path or a path under <see cref="ImageFolder"/>.</summary>
    public string File { get; init; } = string.Empty;

    /// <summary>A smaller image for the grid. When left out, the full image is used.</summary>
    public string? Thumbnail { get; init; }

    /// <summary>Whether visitors can see the photo. New uploads start as drafts until the owner publishes them.</summary>
    public bool Published { get; init; } = true;

    /// <summary>When the photo was uploaded, so the manage page can list the newest first.</summary>
    public DateTimeOffset? Uploaded { get; init; }

    public string Title { get; init; } = string.Empty;

    public string? Description { get; init; }

    public string? Location { get; init; }

    public DateOnly? DateTaken { get; init; }

    public IReadOnlyList<string> Tags { get; init; } = [];

    [JsonIgnore]
    public string ImageUrl => ToUrl(File);

    [JsonIgnore]
    public string ThumbnailUrl => ToUrl(string.IsNullOrWhiteSpace(Thumbnail) ? File : Thumbnail);

    [JsonIgnore]
    public string AltText => string.IsNullOrWhiteSpace(Title) ? "Photograph" : Title;

    /// <summary>
    /// Turns a manifest path into a URL: absolute and site-rooted paths are kept as they are, and
    /// anything else is placed under <see cref="ImageFolder"/> with each segment escaped, so names
    /// with spaces or other special characters still load.
    /// </summary>
    public static string ToUrl(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        path = path.Trim();

        if (path.StartsWith('/') ||
            path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        var segments = path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        return ImageFolder + string.Join('/', segments.Select(Uri.EscapeDataString));
    }
}
