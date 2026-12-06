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
        /// Gets everything the owner can edit about a coin. Returns null if it doesn't exist or can't be read.
        /// </summary>
        public async Task<UpdateCollectibleRequest?> GetForEditAsync(int collectibleId)
        {
            try
            {
                using SqlConnection connection = new(_configuration.ConnectionString);
                var row = await connection.QuerySingleOrDefaultAsync<CoinEditRow>("dbo.GetCoinForEdit", new { Id = collectibleId }, null, _configuration.CommandTimeout, _configuration.CommandType);
                return row == null ? null : ToUpdateRequest(row);
            }
            catch (Exception ex)
            {
                _configuration.Logger.LogError(ex, "Error retrieving collectible {CollectibleId} for editing", collectibleId);
                return null;
            }
        }

        /// <summary>
        /// Saves the owner's changes to a coin and its purchase detail. Returns false if nothing was updated,
        /// for example because the coin doesn't exist or the database could not be reached.
        /// </summary>
        public async Task<bool> UpdateCollectibleAsync(UpdateCollectibleRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            try
            {
                using SqlConnection connection = new(_configuration.ConnectionString);
                var updated = await connection.ExecuteScalarAsync<int>("dbo.UpdateCoin", ToUpdateCoinParameters(request), null, _configuration.CommandTimeout, _configuration.CommandType);
                return updated > 0;
            }
            catch (Exception ex)
            {
                _configuration.Logger.LogError(ex, "Error updating collectible {CollectibleId}", request.Id);
                return false;
            }
        }

        /// <summary>One row of dbo.GetCoinForEdit.</summary>
        public sealed class CoinEditRow
        {
            public int Id { get; set; }
            public string? Year { get; set; }
            public decimal? ListPrice { get; set; }
            public string Description { get; set; } = string.Empty;
            public string? LongDescription { get; set; }
            public int Quantity { get; set; }
            public int? MintId { get; set; }
            public int? DenominationId { get; set; }
            public int? GradingCompanyId { get; set; }
            public string? Grade { get; set; }
            public bool IsForSale { get; set; }
            public decimal? Subtotal { get; set; }
            public decimal? Shipping { get; set; }
            public decimal? Tax { get; set; }
            public decimal? Total { get; set; }
            public DateTime? Date { get; set; }
            public string? SellerName { get; set; }
            public string? SellerAddress { get; set; }
        }

        /// <summary>Turns a dbo.GetCoinForEdit row into the edit form's model. Dates use the yyyy-MM-dd form a date input expects.</summary>
        public static UpdateCollectibleRequest ToUpdateRequest(CoinEditRow row)
        {
            var request = new UpdateCollectibleRequest
            {
                Id = row.Id,
                Year = row.Year,
                ListPrice = row.ListPrice ?? 0M,
                Description = row.Description,
                LongDescription = row.LongDescription,
                MintId = row.MintId,
                DenominationId = row.DenominationId,
                GradingCompanyId = row.GradingCompanyId,
                Grade = row.Grade,
                IsForSale = row.IsForSale,
            };

            var purchase = request.PurchaseDetail;
            purchase.Quantity = row.Quantity;
            purchase.Subtotal = row.Subtotal ?? 0M;
            purchase.Shipping = row.Shipping ?? 0M;
            purchase.Tax = row.Tax ?? 0M;
            purchase.Total = row.Total ?? 0M;
            purchase.Date = row.Date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;
            purchase.SellerName = row.SellerName;
            purchase.SellerAddress = row.SellerAddress;
            return request;
        }

        /// <summary>
        /// Maps an edited coin onto the parameters of dbo.UpdateCoin: the same values dbo.SaveCoin takes, plus the id and long description.
        /// </summary>
        public static object ToUpdateCoinParameters(UpdateCollectibleRequest request)
        {
            var purchase = request.PurchaseDetail ?? new PurchaseDetail();

            return new
            {
                request.Id,
                Year = request.Year ?? string.Empty, // dbo.Coin.Year is NOT NULL
                request.ListPrice,
                request.Description,
                LongDescription = string.IsNullOrWhiteSpace(request.LongDescription) ? null : request.LongDescription,
                purchase.Quantity,
                Subtotal = purchase.Subtotal ?? 0M,
                purchase.Shipping,
                purchase.Tax,
                purchase.Total,
                Date = ParseDate(purchase.Date),
                purchase.SellerName,
                purchase.SellerAddress,
                request.MintId,
                request.DenominationId,
                request.GradingCompanyId,
                request.Grade,
                request.IsForSale,
            };
        }

        /// <summary>Reads a purchase date typed in the form (yyyy-MM-dd) or the current culture; blank or unreadable is null.</summary>
        private static DateTime? ParseDate(string? value) =>
            DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var exact) ? exact
            : DateTime.TryParse(value, CultureInfo.CurrentCulture, DateTimeStyles.None, out var date) ? date
            : null;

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
