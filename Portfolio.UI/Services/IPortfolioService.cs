using Microsoft.AspNetCore.Components;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.Shared.Requests.Collectibles;

namespace Portfolio.UI.Services
{
    public interface IPortfolioService
    {
        Task<int> AddCollectibleAsync(AddCollectibleRequest request);
        Task<MarkupString> ConvertDocumentToHtmlAsync(string key);
        Task<IEnumerable<CollectibleModel>?> GetAllCollectiblesAsync();
        Task<CollectibleModel?> GetCollectibleByIdAsync(int id, CollectibleType collectibleType);
        Task<PaginatedResult<CollectibleModel>?> GetCollectiblesAsync(SearchCriteria searchCriteria);
        Task<DenominationModel?> GetDenominationByIdAsync(int id);
        Task<IEnumerable<DenominationModel>?> GetDenominationsAsync();
        IEnumerable<MapModel>? GetFilteredMaps(IEnumerable<MapModel>? maps, string? searchText);
        Task<GradingCompanyModel?> GetGradingCompanyByIdAsync(int id);
        Task<MapModel?> GetMapByIdAsync(int id);
        Task<IEnumerable<MapModel>?> GetMapsAsync();
        Task<MintModel?> GetMintByIdAsync(int id);
        Task<IEnumerable<MintModel>?> GetMintsAsync();
    }
}
