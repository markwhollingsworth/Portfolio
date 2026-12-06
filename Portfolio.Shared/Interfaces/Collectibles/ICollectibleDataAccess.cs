using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;
using Portfolio.Shared.Requests.Collectibles;
using Portfolio.Shared.Requests.Queries;

namespace Portfolio.Shared.Interfaces
{
    public interface ICollectibleDataAccess
    {
        Task<CollectibleModel?> GetByIdAsync(int id, CollectibleType collectibleType);
        Task<PaginatedResult<CollectibleModel>> GetCollectiblesAsync(GetCollectibleQuery query);
        Task<IEnumerable<CollectibleModel>> GetAllCollectiblesAsync();
        Task<int> SaveCollectibleAsync(AddCollectibleRequest request);
        Task<bool> AddImageAsync(int collectibleId, string url);
        Task<IReadOnlyList<string>> GetImagesAsync(int collectibleId);
        Task<bool> DeleteAsync(int collectibleId);
        Task<UpdateCollectibleRequest?> GetForEditAsync(int collectibleId);
        Task<bool> UpdateCollectibleAsync(UpdateCollectibleRequest request);
    }
}
