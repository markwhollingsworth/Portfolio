using Portfolio.UI.Models;
using Portfolio.UI.Services.Images;

namespace Portfolio.UI.Services.Photos;

/// <summary>The outcome of uploading one photo: the new draft, or why it wasn't added.</summary>
public sealed record PhotoUploadResult(string FileName, PhotoModel? Photo, string? Error)
{
    public bool Succeeded => Error == null;
}

/// <summary>The details of a photo the owner can change.</summary>
public sealed record PhotoDetails(
    string Title,
    string? Location,
    DateOnly? DateTaken,
    IReadOnlyList<string> Tags,
    string? Description,
    bool Published);

public interface IPhotoAdminService
{
    /// <summary>Every photo, drafts included, newest upload first.</summary>
    Task<IReadOnlyList<PhotoModel>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>One photo, draft or published, or null if there is no photo with that id.</summary>
    Task<PhotoModel?> GetAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Checks, processes and stores a photo, and adds it to the catalog as an unpublished draft.</summary>
    Task<PhotoUploadResult> AddAsync(string fileName, string contentType, long size, Stream content, CancellationToken cancellationToken = default);

    /// <summary>Changes a photo's details. Returns the updated photo, or null if it no longer exists.</summary>
    Task<PhotoModel?> UpdateAsync(string id, PhotoDetails details, CancellationToken cancellationToken = default);

    /// <summary>Removes a photo and its images. Returns false if it no longer exists.</summary>
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
}

/// <summary>
/// The owner's changes to the photo catalog. Each change reads the catalog, applies itself and saves it back
/// only if nobody else saved in between, retrying a few times if they did, so concurrent edits never overwrite
/// each other. The public gallery is refreshed after every change.
/// </summary>
public sealed class PhotoAdminService : IPhotoAdminService
{
    public const int MaxAttempts = 3;

    private readonly IPhotoStore _store;
    private readonly IPhotoService _gallery;
    private readonly ILogger<PhotoAdminService> _logger;
    private readonly TimeProvider _time;

    public PhotoAdminService(IPhotoStore store, IPhotoService gallery, ILogger<PhotoAdminService> logger, TimeProvider time)
    {
        _store = store;
        _gallery = gallery;
        _logger = logger;
        _time = time;
    }

    public async Task<IReadOnlyList<PhotoModel>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var catalog = await _store.LoadCatalogAsync(cancellationToken);
        return catalog.Photos.OrderByDescending(p => p.Uploaded).ToList();
    }

    public async Task<PhotoModel?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        var catalog = await _store.LoadCatalogAsync(cancellationToken);
        return catalog.Photos.FirstOrDefault(p => p.Id == id);
    }

    public async Task<PhotoUploadResult> AddAsync(string fileName, string contentType, long size, Stream content, CancellationToken cancellationToken = default)
    {
        var error = CollectibleImageRules.CheckFile(contentType, size);
        if (error != null)
            return new(fileName, null, error);

        using var buffer = new MemoryStream();
        try
        {
            await content.CopyToAsync(buffer, cancellationToken);
        }
        catch (IOException ex)
        {
            _logger.LogWarning(ex, "Could not read uploaded photo {FileName}", fileName);
            return new(fileName, null, "The photo could not be read. It may be too large.");
        }

        if (!CollectibleImageRules.ContentMatches(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)), contentType))
            return new(fileName, null, "The file's contents don't match its type.");

        ProcessedPhoto processed;
        try
        {
            buffer.Position = 0;
            processed = await PhotoImageProcessor.ProcessAsync(buffer, cancellationToken);
        }
        catch (PhotoProcessingException ex)
        {
            return new(fileName, null, ex.Message);
        }

        var id = Guid.NewGuid().ToString("N");
        var saved = new List<string>();
        try
        {
            var full = await _store.SaveImageAsync($"photos/{id}.jpg", processed.Full, cancellationToken);
            saved.Add(full);
            var thumbnail = await _store.SaveImageAsync($"thumbs/{id}.jpg", processed.Thumbnail, cancellationToken);
            saved.Add(thumbnail);

            var photo = new PhotoModel
            {
                Id = id,
                File = full,
                Thumbnail = thumbnail,
                DateTaken = processed.DateTaken,
                Published = false,
                Uploaded = _time.GetUtcNow(),
            };

            await ChangeCatalogAsync(photos => [.. photos, photo], cancellationToken);
            return new(fileName, photo, null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Could not store photo {FileName}", fileName);
            await DeleteImagesAsync(saved);
            return new(fileName, null, "The photo could not be saved to storage.");
        }
    }

    public async Task<PhotoModel?> UpdateAsync(string id, PhotoDetails details, CancellationToken cancellationToken = default)
    {
        PhotoModel? updated = null;
        await ChangeCatalogAsync(photos =>
        {
            updated = null;
            var index = IndexOf(photos, id);
            if (index < 0)
                return null;

            updated = photos[index] with
            {
                Title = details.Title.Trim(),
                Location = Clean(details.Location),
                DateTaken = details.DateTaken,
                Tags = CleanTags(details.Tags),
                Description = Clean(details.Description),
                Published = details.Published,
            };

            return [.. photos.Take(index), updated, .. photos.Skip(index + 1)];
        }, cancellationToken);

        return updated;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        PhotoModel? removed = null;
        await ChangeCatalogAsync(photos =>
        {
            var index = IndexOf(photos, id);
            removed = index < 0 ? null : photos[index];
            return removed == null ? null : [.. photos.Where((_, i) => i != index)];
        }, cancellationToken);

        if (removed == null)
            return false;

        // The catalog no longer lists the photo, so it is gone from the site even if an image can't be removed.
        await DeleteImagesAsync([removed.File, .. string.IsNullOrEmpty(removed.Thumbnail) ? Array.Empty<string>() : [removed.Thumbnail]]);
        return true;
    }

    /// <summary>
    /// Applies <paramref name="change"/> to the latest catalog and saves it, retrying if someone else saved first.
    /// A change that returns null has nothing to save.
    /// </summary>
    private async Task ChangeCatalogAsync(Func<IReadOnlyList<PhotoModel>, IReadOnlyList<PhotoModel>?> change, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            var catalog = await _store.LoadCatalogAsync(cancellationToken);
            var changed = change(catalog.Photos);
            if (changed == null)
                return;

            try
            {
                await _store.SaveCatalogAsync(changed, catalog.Version, cancellationToken);
                _gallery.Invalidate();
                return;
            }
            catch (PhotoCatalogConflictException) when (attempt < MaxAttempts)
            {
                // Someone else saved in between: read their version and apply the change again.
            }
        }
    }

    private async Task DeleteImagesAsync(IEnumerable<string> urls)
    {
        foreach (var url in urls)
        {
            try
            {
                await _store.DeleteImageAsync(url, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not remove photo image {Url}", url);
            }
        }
    }

    private static int IndexOf(IReadOnlyList<PhotoModel> photos, string id)
    {
        for (var i = 0; i < photos.Count; i++)
        {
            if (photos[i].Id == id)
                return i;
        }

        return -1;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Trims tags and drops blanks and repeats (ignoring case), keeping the first spelling.</summary>
    internal static IReadOnlyList<string> CleanTags(IEnumerable<string>? tags)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return (tags ?? [])
            .Select(t => t?.Trim())
            .Where(t => !string.IsNullOrEmpty(t) && seen.Add(t))
            .Select(t => t!)
            .ToList();
    }
}
