using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;

namespace Portfolio.Shared.Tests.Models;

public class PaginatedResultTests
{
    [Theory]
    [InlineData(0, 9, 0)]
    [InlineData(1, 9, 1)]
    [InlineData(9, 9, 1)]
    [InlineData(10, 9, 2)]
    [InlineData(27, 9, 3)]
    public void TotalPages_RoundsUp(int totalRecords, int pageSize, int expected)
    {
        var result = new PaginatedResult<int> { TotalRecords = totalRecords, PageSize = pageSize };

        Assert.Equal(expected, result.TotalPages);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void HasPrevious_IsTrueAfterFirstPage(int pageNumber, bool expected)
    {
        Assert.Equal(expected, new PaginatedResult<int> { PageNumber = pageNumber, PageSize = 9, TotalRecords = 30 }.HasPrevious);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    public void HasNext_IsTrueBeforeLastPage(int pageNumber, bool expected)
    {
        // 30 records / 9 per page = 4 pages
        Assert.Equal(expected, new PaginatedResult<int> { PageNumber = pageNumber, PageSize = 9, TotalRecords = 30 }.HasNext);
    }

    [Fact]
    public void Data_DefaultsToEmpty()
    {
        Assert.Empty(new PaginatedResult<string>().Data);
    }
}

public class PaginationRequestTests
{
    [Fact]
    public void Defaults_AreFirstPageOfTen()
    {
        var request = new PaginationRequest();

        Assert.Equal(1, request.PageNumber);
        Assert.Equal(10, request.PageSize);
    }

    [Theory]
    [InlineData(25, 25)]
    [InlineData(50, 50)]
    [InlineData(51, 50)]
    [InlineData(1000, 50)]
    public void PageSize_IsCappedAt50(int requested, int expected)
    {
        Assert.Equal(expected, new PaginationRequest { PageSize = requested }.PageSize);
    }
}

public class SearchCriteriaTests
{
    [Fact]
    public void DefaultConstructor_UsesDefaults()
    {
        var criteria = new SearchCriteria();

        Assert.Equal(1, criteria.PageNumber);
        Assert.Equal(10, criteria.PageSize);
        Assert.Equal(CoinDenomination.All, criteria.Denomination);
        Assert.Equal(string.Empty, criteria.SearchTerm);
    }

    [Fact]
    public void Constructor_SetsAllValues()
    {
        var criteria = new SearchCriteria(3, 9, CoinDenomination.Dime, "mercury");

        Assert.Equal(3, criteria.PageNumber);
        Assert.Equal(9, criteria.PageSize);
        Assert.Equal(CoinDenomination.Dime, criteria.Denomination);
        Assert.Equal("mercury", criteria.SearchTerm);
    }
}

public class MapModelTests
{
    [Theory]
    [InlineData("June", "1956", "June 1956")]
    [InlineData(null, "1956", "1956")]
    [InlineData("  ", "1956", "1956")]
    public void GetMapDate_IncludesMonthWhenPresent(string? month, string year, string expected)
    {
        Assert.Equal(expected, MapModel.GetMapDate(new MapModel { Month = month, Year = year }));
    }

    [Theory]
    [InlineData("June", "1956", "Highway Map", "June 1956 Highway Map")]
    [InlineData(null, "1956", "Highway Map", "1956 Highway Map")]
    [InlineData(null, "1970", "Casa Grande and vicinity map", "1970 Casa Grande And Vicinity Map")]
    [InlineData(" june ", " 1956 ", " official highway map ", "June 1956 Official Highway Map")]
    [InlineData(null, "1985", null, "1985")]
    public void GetMapTitle_CombinesDateAndDescription_InTitleCase(string? month, string year, string? description, string expected)
    {
        Assert.Equal(expected, MapModel.GetMapTitle(new MapModel { Month = month, Year = year, Description = description }));
    }

    [Theory]
    [InlineData("AZ", "Arizona")]
    [InlineData("az", "Arizona")]
    [InlineData(" AZ ", "Arizona")]
    [InlineData("NM", "New Mexico")]
    [InlineData("Arizona", "Arizona")]
    [InlineData("Sonora", "Sonora")]
    [InlineData(null, "")]
    [InlineData("  ", "")]
    public void GetStateName_SpellsOutPostalAbbreviations(string? state, string expected)
    {
        Assert.Equal(expected, MapModel.GetStateName(state));
    }

    [Theory]
    [InlineData("AZ", true)]
    [InlineData("Arizona", true)]
    [InlineData("arizona", true)]
    [InlineData("NM", false)]
    [InlineData(null, false)]
    public void IsArizona_AcceptsAbbreviationOrName(string? state, bool expected)
    {
        Assert.Equal(expected, MapModel.IsArizona(state));
    }

    [Fact]
    public void GetMapLink_BuildsMapRoute()
    {
        Assert.Equal("/map/12", MapModel.GetMapLink(12));
    }

    [Theory]
    [InlineData("Official Highway Map", "Explore the Arizona highway system")]
    [InlineData("FEDERAL-AID system", "federal-aid highway designations")]
    [InlineData("Interstate progress", "interstate highway system")]
    [InlineData("Milepost locations", "milepost location map")]
    [InlineData("Engineering districts", "engineering districts")]
    [InlineData("Phoenix vicinity", "major metropolitan areas")]
    public void GetMapDescription_MatchesKeywordCaseInsensitively(string description, string expectedFragment)
    {
        var text = MapModel.GetMapDescription(new MapModel { Description = description });

        Assert.Contains(expectedFragment, text, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("Road conditions")]
    [InlineData(null)]
    public void GetMapDescription_FallsBackToGenericText(string? description)
    {
        var text = MapModel.GetMapDescription(new MapModel { Description = description });

        Assert.StartsWith("Discover Arizona's historical highway network", text);
    }
}
