using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace Portfolio.UI.Services.Images
{
    /// <summary>Where collectible photos are kept.</summary>
    public interface ICollectibleImageStore
    {
        /// <summary>Saves a photo under a new, unguessable name and returns its public URL.</summary>
        Task<string> SaveAsync(int collectibleId, Stream content, string contentType, CancellationToken cancellationToken = default);

        /// <summary>Removes a photo saved by <see cref="SaveAsync"/>. Does nothing if it's already gone.</summary>
        Task DeleteAsync(string url, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Keeps photos in the Azure Blob container at "CollectibleImages:ContainerUrl", signing in as the app's
    /// managed identity on Azure (or the developer's Azure CLI login locally). No storage keys are used.
    /// </summary>
    public class BlobCollectibleImageStore : ICollectibleImageStore
    {
        private readonly Lazy<BlobContainerClient> _container;

        public BlobCollectibleImageStore(IConfiguration configuration)
        {
            _container = new(() =>
            {
                var url = configuration["CollectibleImages:ContainerUrl"];
                if (string.IsNullOrWhiteSpace(url))
                    throw new InvalidOperationException("CollectibleImages:ContainerUrl is not configured.");

                return new BlobContainerClient(new Uri(url), new DefaultAzureCredential());
            });
        }

        public async Task<string> SaveAsync(int collectibleId, Stream content, string contentType, CancellationToken cancellationToken = default)
        {
            var name = $"coins/{collectibleId}/{Guid.NewGuid():N}{CollectibleImageRules.ExtensionFor(contentType)}";
            var blob = _container.Value.GetBlobClient(name);

            await blob.UploadAsync(content, new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = contentType,
                    // Names are never reused, so browsers and CDNs may cache a photo for good.
                    CacheControl = "public, max-age=31536000, immutable",
                },
                Conditions = new BlobRequestConditions { IfNoneMatch = Azure.ETag.All },
            }, cancellationToken);

            return blob.Uri.ToString();
        }

        public async Task DeleteAsync(string url, CancellationToken cancellationToken = default)
        {
            var container = _container.Value;
            var prefix = container.Uri.ToString().TrimEnd('/') + "/";
            if (!url.StartsWith(prefix, StringComparison.Ordinal))
                return;

            var name = Uri.UnescapeDataString(url[prefix.Length..]);
            await container.GetBlobClient(name).DeleteIfExistsAsync(cancellationToken: cancellationToken);
        }
    }
}
