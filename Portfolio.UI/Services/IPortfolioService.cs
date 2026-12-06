using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.Shared.Requests.Collectibles;

namespace Portfolio.UI.Services
{
    public interface IPortfolioService
    {
        /// <summary>Saves a collectible. Returns its new id, or 0 if it was not saved.</summary>
        Task<int> AddCollectibleAsync(AddCollectibleRequest request);
        Task<bool> AddCollectibleImageAsync(int collectibleId, string url);
        Task<IReadOnlyList<string>> GetCollectibleImagesAsync(int collectibleId);
        /// <summary>Deletes a coin with its photo records and purchase detail. Returns false if nothing was deleted.</summary>
        Task<bool> DeleteCollectibleAsync(int collectibleId);
        Task<UpdateCollectibleRequest?> GetCollectibleForEditAsync(int collectibleId);
        Task<bool> UpdateCollectibleAsync(UpdateCollectibleRequest request);
        Task<IEnumerable<CollectibleModel>?> GetAllCollectiblesAsync();
        Task<CollectibleModel?> GetCollectibleByIdAsync(int id, CollectibleType collectibleType);
        Task<PaginatedResult<CollectibleModel>?> GetCollectiblesAsync(SearchCriteria searchCriteria);
        Task<DenominationModel?> GetDenominationByIdAsync(int id);
        Task<IEnumerable<DenominationModel>?> GetDenominationsAsync();
        Task<IEnumerable<MapModel>?> SearchMapsAsync(string? searchText);
        Task<GradingCompanyModel?> GetGradingCompanyByIdAsync(int id);
        Task<IEnumerable<GradingCompanyModel>?> GetGradingCompaniesAsync();
        Task<MapModel?> GetMapByIdAsync(int id);
        Task<IEnumerable<MapModel>?> GetMapsAsync();
        Task<MintModel?> GetMintByIdAsync(int id);
        Task<IEnumerable<MintModel>?> GetMintsAsync();
    }
}
