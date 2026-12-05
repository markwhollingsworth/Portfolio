using System.Text.Json;
using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Portfolio.UI.Models;

namespace Portfolio.UI.Services.Photos;

/// <summary>The photo catalog as stored, with the version it was read at.</summary>
public sealed record PhotoCatalog(IReadOnlyList<PhotoModel> Photos, string? Version)
{
    public static PhotoCatalog Empty { get; } = new([], null);
}

/// <summary>The catalog changed since it was read; read it again and retry.</summary>
public sealed class PhotoCatalogConflictException() : Exception("The photo catalog was changed by someone else.");

/// <summary>Where photographs and their catalog are kept.</summary>
public interface IPhotoStore
{
    /// <summary>Reads the catalog. A catalog that doesn't exist yet is empty, with a null version.</summary>
    Task<PhotoCatalog> LoadCatalogAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the catalog, provided it is still at <paramref name="expectedVersion"/> (null: provided it doesn't exist yet).
    /// Returns the new version, or throws <see cref="PhotoCatalogConflictException"/>.
    /// </summary>
    Task<string> SaveCatalogAsync(IReadOnlyList<PhotoModel> photos, string? expectedVersion, CancellationToken cancellationToken = default);

    /// <summary>Saves a JPEG under <paramref name="name"/> and returns its public URL.</summary>
    Task<string> SaveImageAsync(string name, byte[] jpeg, CancellationToken cancellationToken = default);

    /// <summary>Removes an image saved by <see cref="SaveImageAsync"/>. Does nothing if it's already gone, or isn't one of ours.</summary>
    Task DeleteImageAsync(string url, CancellationToken cancellationToken = default);
}

/// <summary>
/// Keeps photos in Azure Blob Storage, signing in as the app's managed identity on Azure (or the developer's
/// Azure CLI login locally); no storage keys are used. Images go in the public container at
/// "Photography:ContainerUrl", under random names. The catalog, which also lists unpublished drafts, is a
/// JSON blob at "Photography:CatalogUrl" in a private container.
/// </summary>
public sealed class BlobPhotoStore : IPhotoStore
{
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private readonly Lazy<BlobContainerClient> _images;
    private readonly Lazy<BlobClient> _catalog;

    public BlobPhotoStore(IConfiguration configuration)
    {
        var credential = new Lazy<DefaultAzureCredential>(() => new DefaultAzureCredential());
        _images = new(() => new BlobContainerClient(RequiredUri(configuration, "Photography:ContainerUrl"), credential.Value));
        _catalog = new(() => new BlobClient(RequiredUri(configuration, "Photography:CatalogUrl"), credential.Value));
    }

    public async Task<PhotoCatalog> LoadCatalogAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var download = await _catalog.Value.DownloadContentAsync(cancellationToken);
            var photos = download.Value.Content.ToObjectFromJson<List<PhotoModel>>(JsonOptions) ?? [];
            return new PhotoCatalog(photos, download.Value.Details.ETag.ToString());
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return PhotoCatalog.Empty;
        }
    }

    public async Task<string> SaveCatalogAsync(IReadOnlyList<PhotoModel> photos, string? expectedVersion, CancellationToken cancellationToken = default)
    {
        var conditions = expectedVersion == null
            ? new BlobRequestConditions { IfNoneMatch = ETag.All }
            : new BlobRequestConditions { IfMatch = new ETag(expectedVersion) };

        try
        {
            var response = await _catalog.Value.UploadAsync(BinaryData.FromObjectAsJson(photos, JsonOptions), new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders { ContentType = "application/json", CacheControl = "no-cache" },
                Conditions = conditions,
            }, cancellationToken);

            return response.Value.ETag.ToString();
        }
        catch (RequestFailedException ex) when (ex.Status is 409 or 412)
        {
            throw new PhotoCatalogConflictException();
        }
    }

    public async Task<string> SaveImageAsync(string name, byte[] jpeg, CancellationToken cancellationToken = default)
    {
        var blob = _images.Value.GetBlobClient(name);
        await blob.UploadAsync(new BinaryData(jpeg), new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders
            {
                ContentType = "image/jpeg",
                // Names are never reused, so browsers may keep a photo for good.
                CacheControl = "public, max-age=31536000, immutable",
            },
            Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All },
        }, cancellationToken);

        return blob.Uri.ToString();
    }

    public async Task DeleteImageAsync(string url, CancellationToken cancellationToken = default)
    {
        var container = _images.Value;
        var prefix = container.Uri.ToString().TrimEnd('/') + "/";
        if (!url.StartsWith(prefix, StringComparison.Ordinal))
            return;

        var name = Uri.UnescapeDataString(url[prefix.Length..]);
        await container.GetBlobClient(name).DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }

    private static Uri RequiredUri(IConfiguration configuration, string key)
    {
        var value = configuration[key];
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"{key} is not configured.");

        return new Uri(value);
    }
}
