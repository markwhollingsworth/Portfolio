using System.Configuration;
using Portfolio.Shared.Extensions;
using Portfolio.Shared.Repository;
using Portfolio.Shared.Tests.TestHelpers;

namespace Portfolio.Shared.Tests.Extensions;

public class ConfigurationExtensionsTests
{
    [Fact]
    public void GetDefaultConnectionString_ReturnsConfiguredValue()
    {
        var config = TestConfiguration.Create(connectionString: "Server=tcp:example;Database=db");

        Assert.Equal("Server=tcp:example;Database=db", config.GetDefaultConnectionString());
    }

    [Fact]
    public void GetDefaultConnectionString_Throws_WhenMissing()
    {
        var config = TestConfiguration.Create(connectionString: null);

        var ex = Assert.Throws<ConfigurationErrorsException>(() => config.GetDefaultConnectionString());
        Assert.Contains(Strings.DefaultConnection, ex.Message);
    }

    [Theory]
    [InlineData("60", 60)]
    [InlineData("0", 0)]
    public void GetCommandTimeout_ParsesConfiguredValue(string value, int expected)
    {
        Assert.Equal(expected, TestConfiguration.Create(commandTimeout: value).GetCommandTimeout());
    }

    [Fact]
    public void GetCommandTimeout_Throws_WhenMissing()
    {
        // Note: the method has a "default to 30" branch, but it is unreachable because a missing value throws first.
        var config = TestConfiguration.Create(commandTimeout: null);

        var ex = Assert.Throws<ConfigurationErrorsException>(() => config.GetCommandTimeout());
        Assert.Contains(Strings.CommandTimeout, ex.Message);
    }

    [Fact]
    public void GetCommandTimeout_Throws_WhenNotANumber()
    {
        var config = TestConfiguration.Create(commandTimeout: "soon");

        Assert.Throws<FormatException>(() => config.GetCommandTimeout());
    }

    [Fact]
    public void GetMapDataLocation_ReturnsConfiguredValue()
    {
        Assert.Equal("data/maps.json", TestConfiguration.Create(mapDataLocation: "data/maps.json").GetMapDataLocation());
    }

    [Fact]
    public void GetMapDataLocation_Throws_WhenMissing()
    {
        var config = TestConfiguration.Create(mapDataLocation: null);

        var ex = Assert.Throws<ConfigurationErrorsException>(() => config.GetMapDataLocation());
        Assert.Contains(Strings.MapDataLocation, ex.Message);
    }

    public static TheoryData<string, Func<Microsoft.Extensions.Configuration.IConfiguration, string>, string> UrlGetters => new()
    {
        { Strings.AzureUrlKey, c => c.GetAzureUrl(), Strings.AzureFallbackUrl },
        { Strings.BlazorUrlKey, c => c.GetBlazorUrl(), Strings.BlazorFallbackUrl },
        { Strings.BootstrapUrlKey, c => c.GetBootstrapUrl(), Strings.BootstrapFallbackUrl },
        { Strings.CSharpUrlKey, c => c.GetCSharpUrl(), Strings.CSharpFallbackUrl },
        { Strings.DotNetUrlKey, c => c.GetDotNetUrl(), Strings.DotNetFallbackUrl },
        { Strings.GithubUrlKey, c => c.GetGithubUrl(), Strings.GithubFallbackUrl },
        { Strings.JavascriptUrlKey, c => c.GetJavascriptUrl(), Strings.JavascriptFallbackUrl },
    };

    [Theory]
    [MemberData(nameof(UrlGetters))]
    public void UrlGetters_ReturnConfiguredValue(string key, Func<Microsoft.Extensions.Configuration.IConfiguration, string> getter, string _)
    {
        var config = TestConfiguration.Create(extra: new Dictionary<string, string?> { [key] = "https://configured.example/" });

        Assert.Equal("https://configured.example/", getter(config));
    }

    [Theory]
    [MemberData(nameof(UrlGetters))]
    public void UrlGetters_FallBack_WhenNotConfigured(string _, Func<Microsoft.Extensions.Configuration.IConfiguration, string> getter, string fallback)
    {
        Assert.Equal(fallback, getter(TestConfiguration.Create()));
    }
}
