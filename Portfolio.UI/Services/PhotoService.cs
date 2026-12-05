using System.Text.Json;
using Microsoft.Extensions.FileProviders;
using Portfolio.UI.Models;

namespace Portfolio.UI.Services;

public interface IPhotoService
{
    /// <summary>The photo gallery, read once from the manifest and cached until the manifest changes.</summary>
    Task<PhotoGallery> GetGalleryAsync();
}

/// <summary>
/// Reads the photo manifest (wwwroot/data/photos.json) from the web root. The parsed gallery is cached
/// for the life of the app and dropped when the manifest file changes, so adding a photo needs no restart.
/// </summary>
public sealed class PhotoService : IPhotoService
{
    public const string ManifestPath = "data/photos.json";
    public const string ThumbnailFolder = "thumbs/";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private readonly IFileProvider _files;
    private readonly ILogger<PhotoService> _logger;
    private readonly object _lock = new();
    private Task<PhotoGallery>? _gallery;

    public PhotoService(IFileProvider webRoot, ILogger<PhotoService> logger)
    {
        _files = webRoot;
        _logger = logger;
    }

    public Task<PhotoGallery> GetGalleryAsync()
    {
        var gallery = Volatile.Read(ref _gallery);
        if (gallery != null)
        {
            return gallery;
        }

        lock (_lock)
        {
            return _gallery ??= LoadAsync();
        }
    }

    private async Task<PhotoGallery> LoadAsync()
    {
        // Watch before reading, so a change made while the file is being read still clears the cache.
        _files.Watch(ManifestPath).RegisterChangeCallback(static state => ((PhotoService)state!).Reset(), this);

        var manifest = _files.GetFileInfo(ManifestPath);
        if (!manifest.Exists)
        {
            _logger.LogWarning("Photo manifest {Path} was not found; the gallery is empty.", ManifestPath);
            return PhotoGallery.Empty;
        }

        try
        {
            await using var stream = manifest.CreateReadStream();
            var photos = await JsonSerializer.DeserializeAsync<List<PhotoModel>>(stream, JsonOptions) ?? [];
            return new PhotoGallery(photos.Select(WithDetectedThumbnail));
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            _logger.LogError(ex, "Photo manifest {Path} could not be read; the gallery is empty.", ManifestPath);
            return PhotoGallery.Empty;
        }
    }

    private void Reset()
    {
        lock (_lock)
        {
            _gallery = null;
        }
    }

    /// <summary>Uses thumbs/&lt;name&gt;.jpg as the thumbnail when the manifest names none and that file exists.</summary>
    private PhotoModel WithDetectedThumbnail(PhotoModel photo)
    {
        if (!string.IsNullOrWhiteSpace(photo.Thumbnail) || !IsLocal(photo.File))
        {
            return photo;
        }

        var file = photo.File.Trim().Replace('\\', '/');
        var folder = file.Contains('/') ? file[..(file.LastIndexOf('/') + 1)] : string.Empty;
        var thumbnail = folder + ThumbnailFolder + Path.GetFileNameWithoutExtension(file) + ".jpg";

        return _files.GetFileInfo(PhotoModel.ImageFolder + thumbnail).Exists
            ? photo with { Thumbnail = thumbnail }
            : photo;
    }

    private static bool IsLocal(string? path) =>
        !string.IsNullOrWhiteSpace(path) && PhotoModel.ToUrl(path).StartsWith(PhotoModel.ImageFolder, StringComparison.Ordinal);
}
