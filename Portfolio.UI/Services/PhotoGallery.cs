using Portfolio.UI.Models;

namespace Portfolio.UI.Services;

/// <summary>A tag and how many of the current results carry it.</summary>
public sealed record TagCount(string Name, int Count, bool Selected);

/// <summary>The photos matching a filter, and the tags available to narrow them further.</summary>
public sealed record PhotoFilterResult(IReadOnlyList<PhotoModel> Photos, IReadOnlyList<TagCount> Tags)
{
    public static PhotoFilterResult Empty { get; } = new([], []);
}

/// <summary>
/// An immutable, pre-indexed set of photographs. Tags and search text are normalized once when the
/// gallery is built, so filtering is a single in-memory pass with no allocation per photo.
/// </summary>
public sealed class PhotoGallery
{
    private readonly Entry[] _entries;
    private readonly Dictionary<string, string> _tagNames = new(StringComparer.OrdinalIgnoreCase);

    public static PhotoGallery Empty { get; } = new([]);

    public PhotoGallery(IEnumerable<PhotoModel> photos)
    {
        var entries = new List<Entry>();

        foreach (var photo in photos)
        {
            if (string.IsNullOrWhiteSpace(photo.File))
            {
                continue;
            }

            var tags = new List<string>();
            var tagSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var raw in photo.Tags ?? [])
            {
                var tag = raw?.Trim();
                if (string.IsNullOrEmpty(tag))
                {
                    continue;
                }

                // The first spelling seen becomes the display name, so "Sunset" and "sunset" are one tag.
                if (!_tagNames.TryGetValue(tag, out var name))
                {
                    _tagNames[tag] = name = tag;
                }

                if (tagSet.Add(name))
                {
                    tags.Add(name);
                }
            }

            var clean = photo with { Tags = tags };
            var searchText = string.Join('\n', new[] { clean.Title, clean.Description, clean.Location }
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Concat(tags));

            entries.Add(new Entry(clean, tagSet, searchText));
        }

        // Newest first; undated photos last. OrderBy is stable, so ties keep the manifest's order.
        _entries = entries
            .OrderByDescending(e => e.Photo.DateTaken.HasValue)
            .ThenByDescending(e => e.Photo.DateTaken)
            .ToArray();

        Photos = Array.ConvertAll(_entries, e => e.Photo);
    }

    /// <summary>Every photograph, newest first.</summary>
    public IReadOnlyList<PhotoModel> Photos { get; }

    public int Count => _entries.Length;

    /// <summary>
    /// Returns the photos that carry every selected tag and contain every word of the search, and the
    /// tags found among them. Selected tags come first; the rest are ordered by count, then name.
    /// </summary>
    public PhotoFilterResult Filter(IEnumerable<string>? selectedTags, string? search)
    {
        var selected = NormalizeTags(selectedTags);
        var terms = string.IsNullOrWhiteSpace(search)
            ? []
            : search.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var photos = new List<PhotoModel>();
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in _entries)
        {
            if (!Matches(entry, selected, terms))
            {
                continue;
            }

            photos.Add(entry.Photo);
            foreach (var tag in entry.Photo.Tags)
            {
                counts[tag] = counts.GetValueOrDefault(tag) + 1;
            }
        }

        var tags = selected
            .Select(t => new TagCount(t, photos.Count, true))
            .Concat(counts
                .Where(c => !selected.Contains(c.Key, StringComparer.OrdinalIgnoreCase))
                .OrderByDescending(c => c.Value)
                .ThenBy(c => c.Key, StringComparer.OrdinalIgnoreCase)
                .Select(c => new TagCount(c.Key, c.Value, false)))
            .ToList();

        return new PhotoFilterResult(photos, tags);
    }

    private static bool Matches(Entry entry, List<string> selected, string[] terms)
    {
        foreach (var tag in selected)
        {
            if (!entry.Tags.Contains(tag))
            {
                return false;
            }
        }

        foreach (var term in terms)
        {
            if (!entry.SearchText.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Trims, de-duplicates and maps tags to their display names; unknown tags are kept so they can be removed.</summary>
    private List<string> NormalizeTags(IEnumerable<string>? tags)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var raw in tags ?? [])
        {
            var tag = raw?.Trim();
            if (string.IsNullOrEmpty(tag))
            {
                continue;
            }

            var name = _tagNames.GetValueOrDefault(tag, tag);
            if (seen.Add(name))
            {
                result.Add(name);
            }
        }

        return result;
    }

    private sealed record Entry(PhotoModel Photo, HashSet<string> Tags, string SearchText);
}
