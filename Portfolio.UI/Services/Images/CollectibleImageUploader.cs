using Microsoft.AspNetCore.Components.Forms;

namespace Portfolio.UI.Services.Images
{
    /// <summary>The outcome of uploading one photo: its URL, or why it wasn't saved.</summary>
    public record ImageUploadResult(string FileName, string? Url, string? Error)
    {
        public bool Succeeded => Error == null;
    }

    public interface ICollectibleImageUploader
    {
        Task<ImageUploadResult> UploadAsync(int collectibleId, IBrowserFile file, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Checks a photo from the browser, saves it to the image store, then records it against the collectible.
    /// If recording fails, the stored photo is removed so no orphaned files are left behind.
    /// </summary>
    public class CollectibleImageUploader : ICollectibleImageUploader
    {
        private readonly ICollectibleImageStore _store;
        private readonly IPortfolioService _portfolio;
        private readonly ILogger<CollectibleImageUploader> _logger;

        public CollectibleImageUploader(ICollectibleImageStore store, IPortfolioService portfolio, ILogger<CollectibleImageUploader> logger)
        {
            _store = store;
            _portfolio = portfolio;
            _logger = logger;
        }

        public async Task<ImageUploadResult> UploadAsync(int collectibleId, IBrowserFile file, CancellationToken cancellationToken = default)
        {
            var error = CollectibleImageRules.CheckFile(file.ContentType, file.Size);
            if (error != null)
                return new(file.Name, null, error);

            using var content = new MemoryStream();
            try
            {
                await using var stream = file.OpenReadStream(CollectibleImageRules.MaxBytes, cancellationToken);
                await stream.CopyToAsync(content, cancellationToken);
            }
            catch (IOException ex)
            {
                _logger.LogWarning(ex, "Could not read uploaded photo {FileName}", file.Name);
                return new(file.Name, null, "The photo could not be read. It may be too large.");
            }

            if (!CollectibleImageRules.ContentMatches(content.GetBuffer().AsSpan(0, (int)Math.Min(content.Length, 16)), file.ContentType))
                return new(file.Name, null, "The file's contents don't match its type.");

            content.Position = 0;
            string url;
            try
            {
                url = await _store.SaveAsync(collectibleId, content, file.ContentType, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not store photo {FileName} for collectible {CollectibleId}", file.Name, collectibleId);
                return new(file.Name, null, "The photo could not be saved to storage.");
            }

            if (await _portfolio.AddCollectibleImageAsync(collectibleId, url))
                return new(file.Name, url, null);

            try
            {
                await _store.DeleteAsync(url, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not remove orphaned photo {Url}", url);
            }

            return new(file.Name, null, "The photo was stored but could not be linked to the collectible.");
        }
    }
}
