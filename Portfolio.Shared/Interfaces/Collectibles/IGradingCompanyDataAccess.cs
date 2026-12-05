using Portfolio.Shared.Models.Collectibles;

namespace Portfolio.Shared.Interfaces.Collectibles
{
    public interface IGradingCompanyDataAccess
    {
        Task<GradingCompanyModel?> GetGradingCompanyByIdAsync(int id);
        Task<IEnumerable<GradingCompanyModel>?> GetGradingCompaniesAsync();
    }
}
