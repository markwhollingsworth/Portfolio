namespace Portfolio.UI.Models;

/// <summary>
/// One photograph, as listed in wwwroot/data/photos.json.
/// </summary>
public sealed record PhotoModel
{
    /// <summary>The web folder that relative <see cref="File"/> and <see cref="Thumbnail"/> paths live in.</summary>
    public const string ImageFolder = "img/photography/";

    /// <summary>The full-size image: a path under <see cref="ImageFolder"/>, a site-rooted path or an http(s) URL.</summary>
    public string File { get; init; } = string.Empty;

    /// <summary>An optional smaller image for the grid. When left out, thumbs/&lt;name&gt;.jpg is used if it exists.</summary>
    public string? Thumbnail { get; init; }

    public string Title { get; init; } = string.Empty;

    public string? Description { get; init; }

    public string? Location { get; init; }

    public DateOnly? DateTaken { get; init; }

    public IReadOnlyList<string> Tags { get; init; } = [];

    public string ImageUrl => ToUrl(File);

    public string ThumbnailUrl => ToUrl(string.IsNullOrWhiteSpace(Thumbnail) ? File : Thumbnail);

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
