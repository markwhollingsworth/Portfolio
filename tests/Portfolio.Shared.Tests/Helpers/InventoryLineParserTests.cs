using Portfolio.Shared.Enums;
using Portfolio.Shared.Helpers;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;

namespace Portfolio.Shared.Tests.Helpers;

public class InventoryLineParserTests
{
    private static readonly MintModel[] Mints =
    [
        new() { Id = 1, Abbreviation = "P" }, new() { Id = 2, Abbreviation = "D" }, new() { Id = 3, Abbreviation = "S" },
        new() { Id = 4, Abbreviation = "W" }, new() { Id = 5, Abbreviation = "O" }, new() { Id = 6, Abbreviation = "CC" },
    ];

    private static readonly DenominationModel[] Denominations =
        Enum.GetValues<CoinDenomination>().Where(d => d != CoinDenomination.All).Select(d => new DenominationModel { Id = (int)d }).ToArray();

    private static readonly GradingCompanyModel[] Graders =
    [
        new() { Id = 10, Abbreviation = "PCGS" }, new() { Id = 11, Abbreviation = "NGC" },
        new() { Id = 12, Abbreviation = "ANACS" }, new() { Id = 13, Abbreviation = "CAC" },
    ];

    private static ParsedInventoryLine One(string line) =>
        Assert.Single(InventoryLineParser.Parse(line, Mints, Denominations, Graders));

    [Fact]
    public void ReadsQuantityYearMintAndDescription()
    {
        var p = One("2 - 2024-S Morgan Dollar w/packaging/coa");

        Assert.True(p.IsValid);
        Assert.Equal(2, p.Quantity);
        Assert.Equal("2024-S Morgan Dollar w/packaging/coa", p.Description);
        Assert.Equal("2024", p.Year);
        Assert.Equal(3, p.MintId);
        Assert.Equal((int)CoinDenomination.Dollar, p.DenominationId);
        Assert.Null(p.GradingCompanyId);
        Assert.Null(p.Grade);
    }

    [Theory]
    [InlineData("1 - 2021-CC Morgan Dollar w/packaging/coa", "2021", 6)]
    [InlineData("1 - 2014(S) Silver Eagel MS70 NGC", "2014", 3)]
    [InlineData("1 - 2021-O Morgan Dollar w/packaging/coa", "2021", 5)]
    [InlineData("1 - 2010-P+D Presidential Dollars w/packaging/coa", "2010", null)]
    [InlineData("1 - 2022 P+D Kennedy Rolls (22KB) w/packaging/coa", "2022", null)]
    [InlineData("1 - 1985Mo Mexican Onza Silver MS67 NGC", "1985", null)]
    [InlineData("1 - 2004-2006 Nickel Set", "2004-2006", null)]
    [InlineData("1 - 1985 Proof Set", "1985", null)]
    [InlineData("1 - 2016 Platinum Proof Eagle", "2016", null)]
    [InlineData("1 - Kennedy 50th Anniversary Set w/packaging/coa", "", null)]
    public void ReadsYearAndMintMark(string line, string year, int? mintId)
    {
        var p = One(line);

        Assert.Equal(year, p.Year);
        Assert.Equal(mintId, p.MintId);
    }

    [Theory]
    [InlineData("1 - 1960-D Penny Lg Date MS65 RD PCGS", CoinDenomination.Cent)]
    [InlineData("1 - 1864-P Copper Nickel AU50 NGC", CoinDenomination.Cent)]
    [InlineData("1 - 1881-P 3 Cent Nickel XF", CoinDenomination.ThreeCent)]
    [InlineData("1 - 1912-P Nickel PCGS MS64", CoinDenomination.Nickel)]
    [InlineData("2 - 2016 Mercury Dime Gold w/packaging/coa", CoinDenomination.Dime)]
    [InlineData("1 - 2014 Shenandoah ATB 5 oz Silver Quarter w/packaging/coa", CoinDenomination.Quarter)]
    [InlineData("1 - 2016-P Walking Liberty Gold Half Dollar w/packaging/coa", CoinDenomination.HalfDollar)]
    [InlineData("1 - 1973-S Ike Blue Pack w/packaging/coa", CoinDenomination.Dollar)]
    [InlineData("1 - 2025-W Proof Silver Eage w/packaging/coa", CoinDenomination.Dollar)]
    [InlineData("1 - 1981-D SBA Dollar NGC MS66", CoinDenomination.Dollar)]
    public void ReadsDenomination(string line, CoinDenomination denomination)
    {
        Assert.Equal((int)denomination, One(line).DenominationId);
    }

    [Theory]
    [InlineData("1 - 2015-W $5 Gold Eagle MS70 PCGS")]
    [InlineData("1 - 1877 William Barber Pattern Half Union NGC Gem Proof ANA Show Releases")]
    [InlineData("1 - 2012 Silver Proof Set w/packaging/coa")]
    [InlineData("1 - Colossal Cave Silver Medallion")]
    [InlineData("1 - 1 Pound Copper Bar")]
    [InlineData("4 - Frontier Bucks Prescott, AZ")]
    [InlineData("1 - 2025-P American Liberty Medal w/packaging/coa")]
    public void LeavesDenominationBlank_ForSetsGoldAndNonCoins(string line)
    {
        Assert.Null(One(line).DenominationId);
    }

    [Theory]
    [InlineData("1 - 1922-P Peace Dollar NGC MS64", 11, "MS64")]
    [InlineData("1 - 1960-D Penny Sm Date MS65 RD PCGS", 10, "MS65 RD")]
    [InlineData("1 - 1956-P Half Dollar MS64FBL ANACS", 12, "MS64FBL")]
    [InlineData("1 - 1881-S Morgan Dollar MS64+ PCGS", 10, "MS64+")]
    [InlineData("1 - 2006 Silver Eagle MS 69 NGC", 11, "MS69")]
    [InlineData("1 - 1923-S Half Dollar G04 PCGS", 10, "G04")]
    [InlineData("1 - 2018-W PR70 DCAM PCGS Silver Eagle First Strike", 10, "PR70 DCAM")]
    [InlineData("1 - 1950-D Nickel MS66 5FS NGC", 11, "MS66 5FS")]
    [InlineData("1 - 1956-P Dime PF69 Star NGC", 11, "PF69 Star")]
    [InlineData("1 - 1937-P Mercury Dime MS66FB Witterbrick CAC", 13, "MS66FB")]
    [InlineData("1 - 1881-S Morgan Dollar XF", null, "XF")]
    public void ReadsGradingCompanyAndGrade(string line, int? graderId, string grade)
    {
        var p = One(line);

        Assert.Equal(graderId, p.GradingCompanyId);
        Assert.Equal(grade, p.Grade);
    }

    [Fact]
    public void PrefersTheGradingServiceOverACacSticker()
    {
        Assert.Equal(10, One("1 - 1880-S Morgan dollar MS63 PCGS CAC").GradingCompanyId);
    }

    [Fact]
    public void IgnoresGradersThatAreNotInTheDatabase()
    {
        Assert.Null(One("1 - 1900-P Morgan Dollar MS63 ICG").GradingCompanyId);
    }

    [Fact]
    public void SkipsBlankLines_AndNumbersLinesFromTheInput()
    {
        var lines = InventoryLineParser.Parse("1 - 2021-P Peace Dollar\r\n\r\n  \n3 - 2021-P Morgan Dollar\n", Mints, Denominations, Graders);

        Assert.Equal([1, 4], lines.Select(l => l.LineNumber));
        Assert.Equal([1, 3], lines.Select(l => l.Quantity));
    }

    [Theory]
    [InlineData("2024-S Morgan Dollar")]
    [InlineData("0 - 2024-S Morgan Dollar")]
    [InlineData("99999999999 - 2024-S Morgan Dollar")]
    public void FlagsLinesItCannotRead(string line)
    {
        var p = One(line);

        Assert.False(p.IsValid);
        Assert.NotNull(p.Error);
    }

    [Fact]
    public void LeavesLookupsBlank_WhenTheDatabaseListsAreMissing()
    {
        var p = Assert.Single(InventoryLineParser.Parse("1 - 1922-P Peace Dollar NGC MS64", null, null, null));

        Assert.Null(p.MintId);
        Assert.Null(p.DenominationId);
        Assert.Null(p.GradingCompanyId);
        Assert.Equal("MS64", p.Grade);
    }
}
