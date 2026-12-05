using Microsoft.Extensions.Configuration;

namespace Portfolio.Shared.Tests.TestHelpers;

public static class TestConfiguration
{
    /// <summary>
    /// Builds an in-memory configuration with the settings the data access classes require.
    /// An empty connection string makes any database call fail immediately, without network access.
    /// </summary>
    public static IConfiguration Create(
        string? connectionString = "",
        string? commandTimeout = "30",
        string? mapDataLocation = "resources/maps.json",
        IDictionary<string, string?>? extra = null)
    {
        var values = new Dictionary<string, string?>();
        if (connectionString != null) values["ConnectionStrings:DefaultConnection"] = connectionString;
        if (commandTimeout != null) values["CommandTimeout"] = commandTimeout;
        if (mapDataLocation != null) values["MapDataLocation"] = mapDataLocation;
        if (extra != null)
        {
            foreach (var (key, value) in extra) values[key] = value;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
