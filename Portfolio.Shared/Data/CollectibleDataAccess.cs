using System.Globalization;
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
        /// <returns>Returns the new collectible's id, or 0 if it was not saved.</returns>
        public async Task<int> SaveCollectibleAsync(AddCollectibleRequest request)
        {
            var newId = 0;

            if (request == null)
            {
                throw new ArgumentNullException("Request can not be null.");
            }
            else
            {
                try
                {
                    using SqlConnection connection = new(_configuration.ConnectionString);
                    newId = await connection.ExecuteScalarAsync<int>("dbo.SaveCoin", ToSaveCoinParameters(request), null, _configuration.CommandTimeout, _configuration.CommandType);
                }
                catch (Exception ex)
                {
                    _configuration.Logger.LogError(ex.Message);
                }
            }

            return newId;
        }

        /// <summary>
        /// Records a photo of a coin. Returns false if it was not saved, for example because the coin doesn't exist.
        /// </summary>
        public async Task<bool> AddImageAsync(int collectibleId, string url)
        {
            try
            {
                using SqlConnection connection = new(_configuration.ConnectionString);
                var imageId = await connection.ExecuteScalarAsync<int>("dbo.AddCoinImage", new { CoinId = collectibleId, Url = url }, null, _configuration.CommandTimeout, _configuration.CommandType);
                return imageId > 0;
            }
            catch (Exception ex)
            {
                _configuration.Logger.LogError(ex, "Error saving image for collectible {CollectibleId}", collectibleId);
                return false;
            }
        }

        /// <summary>
        /// Gets the photo URLs of a coin, in the order they were added. Returns an empty list on failure.
        /// </summary>
        public async Task<IReadOnlyList<string>> GetImagesAsync(int collectibleId)
        {
            try
            {
                using SqlConnection connection = new(_configuration.ConnectionString);
                return (await connection.QueryAsync<string>("dbo.GetCoinImages", new { CoinId = collectibleId }, null, _configuration.CommandTimeout, _configuration.CommandType)).ToList();
            }
            catch (Exception ex)
            {
                _configuration.Logger.LogError(ex, "Error retrieving images for collectible {CollectibleId}", collectibleId);
                return [];
            }
        }

        /// <summary>
        /// Deletes a coin with its photo records and purchase detail. Returns false if nothing was deleted,
        /// for example because the coin doesn't exist or the database could not be reached.
        /// </summary>
        public async Task<bool> DeleteAsync(int collectibleId)
        {
            try
            {
                using SqlConnection connection = new(_configuration.ConnectionString);
                var deleted = await connection.ExecuteScalarAsync<int>("dbo.DeleteCoin", new { CoinId = collectibleId }, null, _configuration.CommandTimeout, _configuration.CommandType);
                return deleted > 0;
            }
            catch (Exception ex)
            {
                _configuration.Logger.LogError(ex, "Error deleting collectible {CollectibleId}", collectibleId);
                return false;
            }
        }

        /// <summary>
        /// Maps a request onto the parameters of dbo.SaveCoin, which inserts the coin and its purchase detail.
        /// </summary>
        public static object ToSaveCoinParameters(AddCollectibleRequest request)
        {
            var purchase = request.PurchaseDetail ?? new PurchaseDetail();

            return new
            {
                Year = request.Year ?? string.Empty, // dbo.Coin.Year is NOT NULL
                request.ListPrice,
                request.Description,
                purchase.Quantity,
                Subtotal = purchase.Subtotal ?? 0M,
                purchase.Shipping,
                purchase.Tax,
                purchase.Total,
                Date = DateTime.TryParse(purchase.Date, CultureInfo.CurrentCulture, DateTimeStyles.None, out var date) ? date : (DateTime?)null,
                purchase.SellerName,
                purchase.SellerAddress,
                request.MintId,
                request.DenominationId,
                request.GradingCompanyId,
                request.Grade,
                request.IsForSale,
            };
        }
    }
}
