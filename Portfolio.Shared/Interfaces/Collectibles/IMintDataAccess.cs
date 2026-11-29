using Portfolio.Shared.Models;

namespace Portfolio.Shared.Interfaces
{
    public interface IMintDataAccess
    {
        Task<MintModel?> GetMintByIdAsync(int id);
        Task<IEnumerable<MintModel>?> GetMintsAsync();
    }
}
