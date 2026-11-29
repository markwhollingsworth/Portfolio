using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Portfolio.Shared.Configuration;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Helpers;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Models;
using Portfolio.Shared.Requests.Collectibles;
using Portfolio.Shared.Requests.Queries;

namespace Portfolio.Shared.DataAccess
{
    /// <summary>
    /// Provides methods for interacting with collectibles
    /// </summary>
    public class CollectibleDataAccess : ICollectibleDataAccess
    {
        /// <summary>
        /// 
        /// </summary>
        private DataAccessConfiguration _configuration;

        /// <summary>
        /// Constructor used for injecting dependencies.
        /// </summary>
        /// <param name="logger">The logger dependency.</param>
        /// <param name="configuration">The configuration dependency.</param>
        public CollectibleDataAccess(ILogger<CollectibleDataAccess> logger, IConfiguration configuration)
        {
            _configuration = new(logger, configuration);
        }

        /// <summary>
        /// Gets a collectible
        /// </summary>
        /// <param name="id">The id, of type int, of the collectible</param>
        /// <param name="collectibleType">The type of the collectible</param>
        /// <returns>Returns details about the collectible.</returns>
        public async Task<CollectibleModel?> GetByIdAsync(int id, CollectibleType collectibleType)
        {
            _configuration.Logger.LogInformation($"Calling method {nameof(GetByIdAsync)} with {nameof(id)} of {id}, {nameof(collectibleType)} of {collectibleType}");
            CollectibleModel? collectible = null;

            try
            {
                using SqlConnection connection = new(_configuration.ConnectionString);
                var parameters = new { Id = id, CollectibleType = (int)collectibleType };
                collectible = (await connection.QueryAsync<CollectibleModel>("dbo.GetCollectible", parameters, null, _configuration.CommandTimeout, _configuration.CommandType)).First();
            }
            catch (Exception ex)
            {
                _configuration.Logger.LogError(ex.Message);
            }

            return collectible;
        }

        public async Task<IEnumerable<CollectibleModel>> GetAllCollectiblesAsync()
        {
            _configuration.Logger.LogInformation($"Calling method {nameof(GetAllCollectiblesAsync)}");
            IEnumerable<CollectibleModel> collectibles = Enumerable.Empty<CollectibleModel>();

            try
            {
                using SqlConnection connection = new(_configuration.ConnectionString);

                collectibles = await connection.QueryAsync<CollectibleModel>(
                    "dbo.GetAllCollectibles",
                    null,
                    null,
                    _configuration.CommandTimeout,
                    _configuration.CommandType
                );
            }
            catch (Exception ex)
            {
                _configuration.Logger.LogError(ex, "Error retrieving all collectibles");
            }

            return collectibles;
        }

        public async Task<PaginatedResult<CollectibleModel>> GetCollectiblesAsync(GetCollectibleQuery query)
        {
            PaginatedResult<CollectibleModel> result = new();
            try
            {
                using SqlConnection connection = new(_configuration.ConnectionString);

                // Sanitize and validate search term
                var sanitizedSearchTerm = StringHelpers.SanitizeSearchTerm(query?.SearchTerm ?? string.Empty);

                var parameters = new
                {
                    PageNumber = query?.PageNumber ?? 1,
                    PageSize = query?.PageSize ?? 9,
                    Denomination = (int)(query?.Denomination ?? Enums.CoinDenomination.All),
                    SearchTerm = sanitizedSearchTerm
                };

                using var multi = await connection.QueryMultipleAsync(
                    "dbo.GetInventory",
                    parameters,
                    commandTimeout: _configuration.CommandTimeout,
                    commandType: _configuration.CommandType);

                var totalRecords = await multi.ReadSingleAsync<int>();
                var items = await multi.ReadAsync<CollectibleModel>();

                result = new PaginatedResult<CollectibleModel>
                {
                    Data = items,
                    PageNumber = query?.PageNumber ?? 1,
                    PageSize = query?.PageSize ?? 9,
                    TotalRecords = totalRecords
                };
            }
            catch (Exception ex)
            {
                _configuration.Logger.LogError(ex, "Error retrieving paginated inventory");
            }

            return result;
        }

        /// <summary>
        /// Saves a collectible to the database.
        /// </summary>
        /// <param name="request">The request containing details about the collectible to save.</param>
        /// <returns>Returns the number of rows affected.</returns>
        public async Task<int> SaveCollectibleAsync(AddCollectibleRequest request)
        {
            var rowsAffected = 0;

            if (request == null)
            {
                throw new ArgumentNullException("Request can not be null.");
            }
            else
            {
                try
                {
                    using SqlConnection connection = new(_configuration.ConnectionString);
                    var parameters = new
                    {
                       // request.
                        //request.Year,
                        //request.MintId,
                        //request.DenominationId,
                        //request.ListPrice,
                        //request.Quantity
                    };

                    rowsAffected = await connection.ExecuteAsync("dbo.SaveCollectible", parameters, null, _configuration.CommandTimeout, _configuration.CommandType);
                }
                catch (Exception ex)
                {
                    _configuration.Logger.LogError(ex.Message);
                }
            }

            return rowsAffected;
        }

        //public async Task<int> UpdateCoinAsync(UpdateCoinRequest request)
        //{
        //    var rowsAffected = 0;

        //    try
        //    {
        //        using SqlConnection connection = new(_configuration.ConnectionString);
        //        //var parameters = new
        //        //{
        //        //    Year = request.Year.ToInt32(),
        //        //    MintId = request.MintId.ToInt32(),
        //        //    DenominationId = request.DenominationId.ToInt32(),
        //        //    ListPrice = 1.99,
        //        //    Quantity = request.Quantity.ToInt32()
        //        //};

        //        rowsAffected = await connection.ExecuteAsync("dbo.UpdateCoin", null, null, _configuration.CommandTimeout, _configuration.CommandType);
        //    }
        //    catch (Exception ex)
        //    {
        //        _configuration.Logger.LogError(ex.Message);
        //    }

        //    return rowsAffected;
        //}
    }
}
