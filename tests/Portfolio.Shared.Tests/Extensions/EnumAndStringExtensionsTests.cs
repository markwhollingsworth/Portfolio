using Portfolio.Shared.Enums;
using Portfolio.Shared.Extensions;

namespace Portfolio.Shared.Tests.Extensions;

public class EnumExtensionsTests
{
    [Theory]
    [InlineData(Mint.Unknown, "")]
    [InlineData(Mint.Philadelphia, "P")]
    [InlineData(Mint.Denver, "D")]
    [InlineData(Mint.SanFrancisco, "S")]
    [InlineData(Mint.WestPoint, "W")]
    [InlineData(Mint.CarsonCity, "CC")]
    [InlineData(Mint.Dahlonega, "D")]
    [InlineData(Mint.Charlotte, "C")]
    [InlineData(Mint.NewOrleans, "O")]
    public void ToMintMark_ReturnsMarkForEachMint(Mint mint, string expected)
    {
        Assert.Equal(expected, mint.ToMintMark());
    }

    [Fact]
    public void ToMintMark_ReturnsEmpty_ForUndefinedValue()
    {
        Assert.Equal(string.Empty, ((Mint)999).ToMintMark());
    }
}

public class StringExtensionsTests
{
    [Theory]
    [InlineData("42", 42)]
    [InlineData("-7", -7)]
    [InlineData("0", 0)]
    public void ToInt32_ParsesValidNumbers(string input, int expected)
    {
        Assert.Equal(expected, input.ToInt32());
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1.5")]
    [InlineData("99999999999")]
    [InlineData("")]
    public void ToInt32_ReturnsZero_ForInvalidInput(string input)
    {
        Assert.Equal(0, input.ToInt32());
    }

    [Fact]
    public void ToInt32_ReturnsZero_ForNull()
    {
        string input = null!;

        Assert.Equal(0, input.ToInt32());
    }

    [Theory]
    [InlineData("1970 Casa Grande and vicinity map", "1970 Casa Grande And Vicinity Map")]
    [InlineData("official highway map", "Official Highway Map")]
    [InlineData("federal-aid highway system", "Federal-Aid Highway System")]
    [InlineData("roads (revised) and/or trails", "Roads (Revised) And/Or Trails")]
    [InlineData("ADOT map of U.S. routes", "ADOT Map Of U.S. Routes")]
    [InlineData("the 1950s  in   review", "The 1950s  In   Review")]
    [InlineData("Arizona's roads", "Arizona's Roads")]
    public void ToTitleWords_CapitalizesEachWord_AndKeepsTheRest(string input, string expected)
    {
        Assert.Equal(expected, input.ToTitleWords());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ToTitleWords_ReturnsEmpty_ForNullOrEmpty(string? input)
    {
        Assert.Equal(string.Empty, input.ToTitleWords());
    }
}
