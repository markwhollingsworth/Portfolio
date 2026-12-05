namespace Portfolio.UI.Services.Images
{
    public interface ICollectibleDeleter
    {
        /// <summary>Deletes a coin and its photos. Returns false if the coin was not deleted.</summary>
        Task<bool> DeleteAsync(int collectibleId, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Deletes a coin from the database, then removes its photos from the image store. The database is
    /// changed first so a failure never leaves a coin whose photos are gone; a photo that can't be removed
    /// afterwards is logged and left behind, since nothing links to it any more.
    /// </summary>
    public class CollectibleDeleter : ICollectibleDeleter
    {
        private readonly ICollectibleImageStore _store;
        private readonly IPortfolioService _portfolio;
        private readonly ILogger<CollectibleDeleter> _logger;

        public CollectibleDeleter(ICollectibleImageStore store, IPortfolioService portfolio, ILogger<CollectibleDeleter> logger)
        {
            _store = store;
            _portfolio = portfolio;
            _logger = logger;
        }

        public async Task<bool> DeleteAsync(int collectibleId, CancellationToken cancellationToken = default)
        {
            if (collectibleId <= 0)
                return false;

            var images = await _portfolio.GetCollectibleImagesAsync(collectibleId) ?? [];

            if (!await _portfolio.DeleteCollectibleAsync(collectibleId))
                return false;

            foreach (var url in images)
            {
                try
                {
                    await _store.DeleteAsync(url, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Could not remove photo {Url} of deleted collectible {CollectibleId}", url, collectibleId);
                }
            }

            return true;
        }
    }
}
