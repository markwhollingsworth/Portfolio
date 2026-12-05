using Portfolio.UI.Services.Photos;

namespace Portfolio.UI.Services;

public interface IPhotoService
{
    /// <summary>The published photos, read from the photo store and cached briefly.</summary>
    Task<PhotoGallery> GetGalleryAsync();

    /// <summary>Drops the cached gallery, so the next request sees the owner's latest changes.</summary>
    void Invalidate();
}

/// <summary>
/// Serves the gallery from the photo store's catalog. The parsed, indexed gallery is shared by every visitor
/// for <see cref="CacheDuration"/>, so browsing never waits on storage, and is dropped at once when the owner
/// changes a photo. If storage can't be read the gallery is empty, and reading is retried after
/// <see cref="RetryAfterFailure"/> rather than on every request.
/// </summary>
public sealed class PhotoService : IPhotoService
{
    public static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan RetryAfterFailure = TimeSpan.FromSeconds(30);

    private readonly IPhotoStore _store;
    private readonly ILogger<PhotoService> _logger;
    private readonly TimeProvider _time;
    private readonly object _lock = new();
    private CacheEntry? _cache;

    public PhotoService(IPhotoStore store, ILogger<PhotoService> logger, TimeProvider time)
    {
        _store = store;
        _logger = logger;
        _time = time;
    }

    public Task<PhotoGallery> GetGalleryAsync()
    {
        lock (_lock)
        {
            if (_cache == null || _time.GetUtcNow() >= _cache.Expires)
            {
                var entry = new CacheEntry { Expires = _time.GetUtcNow() + CacheDuration };
                entry.Gallery = LoadAsync(entry);
                _cache = entry;
            }

            return _cache.Gallery;
        }
    }

    public void Invalidate()
    {
        lock (_lock)
        {
            _cache = null;
        }
    }

    private async Task<PhotoGallery> LoadAsync(CacheEntry entry)
    {
        try
        {
            var catalog = await _store.LoadCatalogAsync();
            return new PhotoGallery(catalog.Photos.Where(p => p.Published));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "The photo catalog could not be read; the gallery is empty for now.");
            lock (_lock)
            {
                entry.Expires = _time.GetUtcNow() + RetryAfterFailure;
            }

            return PhotoGallery.Empty;
        }
    }

    private sealed class CacheEntry
    {
        public Task<PhotoGallery> Gallery { get; set; } = default!;

        public DateTimeOffset Expires { get; set; }
    }
}
