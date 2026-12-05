using System.ComponentModel.DataAnnotations;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;
using Portfolio.Shared.Requests.Collectibles;
using Portfolio.Shared.Requests.Commands;
using Portfolio.Shared.Requests.Queries;

namespace Portfolio.Shared.Tests.Requests;

public class GetCollectibleQueryTests
{
    [Fact]
    public void Constructor_CopiesSearchCriteria()
    {
        var query = new GetCollectibleQuery(new SearchCriteria(2, 12, CoinDenomination.Quarter, "washington"));

        Assert.Equal(2, query.PageNumber);
        Assert.Equal(12, query.PageSize);
        Assert.Equal(CoinDenomination.Quarter, query.Denomination);
        Assert.Equal("washington", query.SearchTerm);
    }

    [Fact]
    public void Constructor_UsesDefaults_WhenCriteriaIsNull()
    {
        var query = new GetCollectibleQuery(null!);

        Assert.Equal(1, query.PageNumber);
        Assert.Equal(9, query.PageSize);
        Assert.Equal(CoinDenomination.All, query.Denomination);
        Assert.Equal(string.Empty, query.SearchTerm);
    }

    [Fact]
    public void SearchTerm_HasMaxLengthOf150()
    {
        var attribute = typeof(GetCollectibleQuery).GetProperty(nameof(GetCollectibleQuery.SearchTerm))!
            .GetCustomAttributes(typeof(MaxLengthAttribute), false).Cast<MaxLengthAttribute>().Single();

        Assert.Equal(150, attribute.Length);
    }
}

public class QueryConstructorTests
{
    [Fact]
    public void GetCollectibleByIdQuery_SetsIdAndType()
    {
        var query = new GetCollectibleByIdQuery(5, CollectibleType.Currency);

        Assert.Equal(5, query.Id);
        Assert.Equal(CollectibleType.Currency, query.CollectibleType);
    }

    [Fact]
    public void IdQueries_SetId()
    {
        Assert.Equal(1, new GetDenominationByIdQuery(1).Id);
        Assert.Equal(2, new GetGradingCompanyByIdQuery(2).Id);
        Assert.Equal(3, new GetMapByIdQuery(3).Id);
        Assert.Equal(4, new GetMintByIdQuery(4).Id);
    }

    [Theory]
    [InlineData("1956", "1956")]
    [InlineData(null, "")]
    public void SearchMapsQuery_SetsSearchText(string? text, string expected)
    {
        Assert.Equal(expected, new SearchMapsQuery(text).SearchText);
    }

    [Fact]
    public void SearchMapsQuery_SearchText_HasMaxLengthOf100()
    {
        var attribute = typeof(SearchMapsQuery).GetProperty(nameof(SearchMapsQuery.SearchText))!
            .GetCustomAttributes(typeof(MaxLengthAttribute), false).Cast<MaxLengthAttribute>().Single();

        Assert.Equal(100, attribute.Length);
    }

    [Fact]
    public void AddCollectibleCommand_WrapsRequest()
    {
        var request = new AddCollectibleRequest();

        Assert.Same(request, new AddCollectibleCommand(request).Request);
    }
}

public class AddCollectibleRequestTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void Constructor_SetsSensibleDefaults()
    {
        var request = new AddCollectibleRequest();

        Assert.Equal(0m, request.ListPrice);
        Assert.Equal(string.Empty, request.Description);
        Assert.Equal(1, request.PurchaseDetail.Quantity);
        Assert.Equal(0m, request.PurchaseDetail.Subtotal);
        Assert.Equal(0m, request.PurchaseDetail.Shipping);
        Assert.Equal(0m, request.PurchaseDetail.Tax);
        Assert.Equal(0m, request.PurchaseDetail.Total);
        Assert.Equal(DateTime.Today.ToShortDateString(), request.PurchaseDetail.Date);
        Assert.Equal(string.Empty, request.PurchaseDetail.SellerName);
        Assert.Equal(string.Empty, request.PurchaseDetail.SellerAddress);
    }

    [Fact]
    public void Validation_RequiresDescription()
    {
        var results = Validate(new AddCollectibleRequest { Description = "" });

        Assert.Contains(results, r => r.ErrorMessage == "Description is required");
    }

    [Fact]
    public void Validation_Passes_WithDescription()
    {
        Assert.Empty(Validate(new AddCollectibleRequest { Description = "1921 Peace Dollar" }));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(1, true)]
    [InlineData(250, true)]
    public void PurchaseDetail_Quantity_MustBeAtLeastOne(int quantity, bool isValid)
    {
        var results = Validate(new PurchaseDetail { Quantity = quantity });

        Assert.Equal(isValid, !results.Any(r => r.ErrorMessage == "Quantity must be at least 1"));
    }
}
