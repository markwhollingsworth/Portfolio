using Portfolio.Shared.Models;

namespace Portfolio.Shared.Interfaces
{
    public interface IDenominationDataAccess
    {
        Task<DenominationModel?> GetDenominationByIdAsync(int id);
        Task<IEnumerable<DenominationModel>?> GetDenominationsAsync();
    }
}
