using Portfolio.Shared.Helpers;

namespace Portfolio.Shared.Tests.Helpers;

public class StringHelpersTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SanitizeSearchTerm_ReturnsEmpty_ForBlankInput(string? input)
    {
        Assert.Equal(string.Empty, StringHelpers.SanitizeSearchTerm(input!));
    }

    [Fact]
    public void SanitizeSearchTerm_TrimsWhitespace()
    {
        Assert.Equal("morgan dollar", StringHelpers.SanitizeSearchTerm("  morgan dollar  "));
    }

    [Fact]
    public void SanitizeSearchTerm_KeepsLettersDigitsSpacesAndHyphens()
    {
        Assert.Equal("1888-O Morgan Dollar", StringHelpers.SanitizeSearchTerm("1888-O Morgan Dollar"));
    }

    [Fact]
    public void SanitizeSearchTerm_TruncatesTo150Characters()
    {
        var result = StringHelpers.SanitizeSearchTerm(new string('a', 200));

        Assert.Equal(150, result.Length);
    }

    [Theory]
    [InlineData("'; DROP TABLE Coins;--", "DROP TABLE Coins--")]
    [InlineData("<script>alert(1)</script>", "scriptalert1script")]
    [InlineData("coin\"s", "coins")]
    public void SanitizeSearchTerm_RemovesPunctuationAndSymbols(string input, string expected)
    {
        Assert.Equal(expected, StringHelpers.SanitizeSearchTerm(input));
    }

    [Fact]
    public void SanitizeSearchTerm_RemovesPercentSigns()
    {
        // The method first escapes % as [%], but the symbol filter then strips the brackets and %,
        // so a percent sign is removed rather than matched literally.
        Assert.Equal("50 off", StringHelpers.SanitizeSearchTerm("50% off"));
    }

    [Fact]
    public void SanitizeSearchTerm_KeepsUnderscores()
    {
        // _ is escaped as [_] and the brackets are then stripped, leaving a bare underscore.
        Assert.Equal("half_dollar", StringHelpers.SanitizeSearchTerm("half_dollar"));
    }
}
