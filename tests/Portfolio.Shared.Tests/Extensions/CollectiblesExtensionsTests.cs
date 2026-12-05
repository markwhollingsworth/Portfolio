using System.Globalization;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Extensions;
using Portfolio.Shared.Models;

namespace Portfolio.Shared.Tests.Extensions;

public class CollectiblesExtensionsTests
{
    private static CollectibleModel Collectible(int id = 7, CollectibleType type = CollectibleType.Coin, decimal price = 0m)
        => new() { Id = id, CollectibleType = type, ListPrice = price, Description = "1888-O Morgan Dollar" };

    [Fact]
    public void IsFavorite_ReturnsTrue_WhenIdIsInSet()
    {
        var favorites = new HashSet<int> { 1, 2 };

        Assert.True(favorites.IsFavorite(2));
    }

    [Fact]
    public void IsFavorite_ReturnsFalse_WhenIdIsNotInSet()
    {
        Assert.False(new HashSet<int> { 1 }.IsFavorite(5));
    }

    [Fact]
    public void IsFavorite_ReturnsFalse_WhenSetIsNull()
    {
        HashSet<int> favorites = null!;

        Assert.False(favorites.IsFavorite(1));
    }

    [Fact]
    public void ToggleFavorite_AddsMissingId_AndReturnsTrue()
    {
        var favorites = new List<int>();

        var result = favorites.ToggleFavorite(3);

        Assert.True(result);
        Assert.Equal([3], favorites);
    }

    [Fact]
    public void ToggleFavorite_RemovesExistingId_AndReturnsFalse()
    {
        var favorites = new List<int> { 3 };

        var result = favorites.ToggleFavorite(3);

        Assert.False(result);
        Assert.Empty(favorites);
    }

    [Fact]
    public void ToggleFavorite_Throws_WhenCollectionIsNull()
    {
        ICollection<int> favorites = null!;

        Assert.Throws<ArgumentNullException>(() => favorites.ToggleFavorite(1));
    }

    [Fact]
    public void AddFavorites_AddsOnlyIdsNotAlreadyPresent()
    {
        var favorites = new List<int> { 1 };

        favorites.AddFavorites(1, 2, 3, 2);

        Assert.Equal([1, 2, 3], favorites);
    }

    [Fact]
    public void AddFavorites_Throws_WhenCollectionIsNull()
    {
        ICollection<int> favorites = null!;

        Assert.Throws<ArgumentNullException>(() => favorites.AddFavorites(1));
    }

    [Fact]
    public void RemoveFavorites_RemovesGivenIds_AndIgnoresMissingOnes()
    {
        var favorites = new List<int> { 1, 2, 3 };

        favorites.RemoveFavorites(2, 9);

        Assert.Equal([1, 3], favorites);
    }

    [Fact]
    public void RemoveFavorites_Throws_WhenCollectionIsNull()
    {
        ICollection<int> favorites = null!;

        Assert.Throws<ArgumentNullException>(() => favorites.RemoveFavorites(1));
    }

    [Theory]
    [InlineData(CollectibleType.Unknown, "Unknown")]
    [InlineData(CollectibleType.Coin, "Coin")]
    [InlineData(CollectibleType.Currency, "Currency")]
    [InlineData((CollectibleType)99, "Unknown")]
    public void ToCollectibleTypeName_MapsEachType(CollectibleType type, string expected)
    {
        Assert.Equal(expected, Collectible(type: type).ToCollectibleTypeName());
    }

    [Theory]
    [InlineData(CollectibleType.Coin, 42, "/collectible/1/42")]
    [InlineData(CollectibleType.Currency, 5, "/collectible/2/5")]
    [InlineData(CollectibleType.Unknown, 1, "/collectible/0/1")]
    public void ToCollectibleUrl_UsesNumericTypeAndId(CollectibleType type, int id, string expected)
    {
        Assert.Equal(expected, Collectible(id, type).ToCollectibleUrl());
    }

    [Fact]
    public void ToListPrice_FormatsAsCurrencyWithTwoDecimals()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("en-US");

            Assert.Equal("$1,234.50", Collectible(price: 1234.5m).ToListPrice());
            Assert.Equal("$0.00", Collectible(price: 0m).ToListPrice());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
