using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Portfolio.Shared.Configuration;
using Portfolio.Shared.Interfaces.Collectibles;
using Portfolio.Shared.Models.Collectibles;

namespace Portfolio.Shared.DataAccess
{
    public class GradingCompanyDataAccess : IGradingCompanyDataAccess
    {
        private DataAccessConfiguration _config;

        public GradingCompanyDataAccess(ILogger<IGradingCompanyDataAccess> logger, IConfiguration configuration)
        {
            _config = new(logger, configuration);
        }

        public async Task<GradingCompanyModel?> GetGradingCompanyByIdAsync(int id)
        {
            GradingCompanyModel? gradingCompany = null;

            try
            {
                var parameters = new { Id = id };
                using SqlConnection connection = new(_config.ConnectionString);
                gradingCompany = (await connection.QueryAsync<GradingCompanyModel?>("dbo.GetGradingCompanyById", parameters, null, _config.CommandTimeout, _config.CommandType)).First();
            }
            catch (Exception ex)
            {
                _config.Logger.LogError(ex.Message);
            }

            return gradingCompany;
        }

        public async Task<IEnumerable<GradingCompanyModel>?> GetGradingCompaniesAsync()
        {
            IEnumerable<GradingCompanyModel>? gradingCompanies = null;

            try
            {
                using SqlConnection connection = new(_config.ConnectionString);
                gradingCompanies = await connection.QueryAsync<GradingCompanyModel>("dbo.GetGradingCompanies", null, null, _config.CommandTimeout, _config.CommandType);
            }
            catch (Exception ex)
            {
                _config.Logger.LogError(ex.Message);
            }

            return gradingCompanies;
        }
    }
}
