using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Portfolio.Shared.Configuration;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Models;

namespace Portfolio.Shared.DataAccess
{
    /// <summary>
    /// Reads the historical Arizona highway maps from the database (dbo.Map, dbo.MapType, dbo.MapSource).
    /// </summary>
    public class MapDataAccess : IMapDataAccess
    {
        private readonly DataAccessConfiguration _configuration;

        public MapDataAccess(ILogger<IMapDataAccess> logger, IConfiguration configuration)
        {
            _configuration = new(logger, configuration);
        }

        /// <summary>
        /// Gets all maps, oldest first.
        /// </summary>
        /// <returns>The maps, or null if the database call fails.</returns>
        public async Task<IEnumerable<MapModel>?> GetMapsAsync()
        {
            IEnumerable<MapModel>? maps = null;

            try
            {
                using SqlConnection connection = new(_configuration.ConnectionString);
                maps = await connection.QueryAsync<MapModel>("dbo.GetMaps", null, null, _configuration.CommandTimeout, _configuration.CommandType);
            }
            catch (Exception ex)
            {
                _configuration.Logger.LogError(ex, "Error retrieving maps");
            }

            return maps;
        }

        /// <summary>
        /// Gets a map by id.
        /// </summary>
        /// <param name="id">The map id.</param>
        /// <returns>The map, or null if it does not exist or the database call fails.</returns>
        public async Task<MapModel?> GetMapByIdAsync(int id)
        {
            MapModel? map = null;

            try
            {
                using SqlConnection connection = new(_configuration.ConnectionString);
                var parameters = new { Id = id };
                map = await connection.QueryFirstOrDefaultAsync<MapModel>("dbo.GetMapById", parameters, null, _configuration.CommandTimeout, _configuration.CommandType);
            }
            catch (Exception ex)
            {
                _configuration.Logger.LogError(ex, "Error retrieving map {Id}", id);
            }

            return map;
        }

        /// <summary>
        /// Searches maps by year, month name or map type, case-insensitively.
        /// </summary>
        /// <param name="searchText">The text to look for, e.g. "195" for 1950s maps.</param>
        /// <returns>The matching maps (none for blank text), or null if the database call fails.</returns>
        public async Task<IEnumerable<MapModel>?> SearchMapsAsync(string searchText)
        {
            if (string.IsNullOrWhiteSpace(searchText))
            {
                return [];
            }

            IEnumerable<MapModel>? maps = null;

            try
            {
                using SqlConnection connection = new(_configuration.ConnectionString);
                var parameters = new { SearchText = searchText.Trim() };
                maps = await connection.QueryAsync<MapModel>("dbo.SearchMaps", parameters, null, _configuration.CommandTimeout, _configuration.CommandType);
            }
            catch (Exception ex)
            {
                _configuration.Logger.LogError(ex, "Error searching maps for {SearchText}", searchText);
            }

            return maps;
        }
    }
}
