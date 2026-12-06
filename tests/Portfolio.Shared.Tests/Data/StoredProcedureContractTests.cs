using System.Globalization;
using System.Text.RegularExpressions;
using Portfolio.Shared.DataAccess;
using Portfolio.Shared.Requests.Collectibles;

namespace Portfolio.Shared.Tests.Data;

/// <summary>
/// Keeps the code and the Portfolio.Database project in step. Every stored procedure the code calls
/// must be defined in the database project, so a renamed or missing procedure fails CI instead of
/// failing quietly at run time (the data access classes log errors and return null).
/// </summary>
public partial class StoredProcedureContractTests
{
    /// <summary>
    /// Procedures the code calls that do not exist yet. The currency feature has no table or procedures.
    /// Remove an entry here when its procedure is added to Portfolio.Database.
    /// </summary>
    private static readonly HashSet<string> KnownMissing = new(StringComparer.OrdinalIgnoreCase)
    {
        "GetAllCurrency",
        "GetCurrencyById",
    };

    private static readonly string RepoRoot = FindRepoRoot();

    [Fact]
    public void FindsProcedureCallsAndDefinitions()
    {
        // Guards the other tests against passing just because nothing was found.
        Assert.Contains("GetInventory", ProceduresCalledByCode());
        Assert.Contains("GetInventory", ProceduresDefinedInDatabaseProject().Keys);
    }

    [Fact]
    public void EveryProcedureCalledByCode_IsDefinedInTheDatabaseProject()
    {
        var defined = ProceduresDefinedInDatabaseProject();

        var missing = ProceduresCalledByCode()
            .Where(name => !defined.ContainsKey(name) && !KnownMissing.Contains(name))
            .OrderBy(name => name)
            .ToList();

        Assert.True(missing.Count == 0,
            $"These procedures are called in code but not defined in Portfolio.Database: {string.Join(", ", missing)}");
    }

    [Fact]
    public void KnownMissingProcedures_AreStillMissing()
    {
        var defined = ProceduresDefinedInDatabaseProject();

        Assert.All(KnownMissing, name => Assert.False(defined.ContainsKey(name),
            $"dbo.{name} now exists in Portfolio.Database. Remove it from {nameof(KnownMissing)}."));
    }

    [Fact]
    public void SaveCoinParameters_MatchTheProcedureSignature()
    {
        var sql = ProceduresDefinedInDatabaseProject()["SaveCoin"];
        var expected = ParameterNames(sql);

        var sent = CollectibleDataAccess.ToSaveCoinParameters(new AddCollectibleRequest())
            .GetType().GetProperties().Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.NotEmpty(expected);
        Assert.Equal(expected.Order(StringComparer.OrdinalIgnoreCase), sent.Order(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("GetMaps", new string[0])]
    [InlineData("GetMapById", new[] { "Id" })]
    [InlineData("SearchMaps", new[] { "SearchText" })]
    public void MapProcedures_DeclareTheParametersMapDataAccessSends(string procedure, string[] parameters)
    {
        var declared = ParameterNames(ProceduresDefinedInDatabaseProject()[procedure]);

        Assert.Equal(parameters.Order(StringComparer.OrdinalIgnoreCase), declared.Order(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("AddCoinImage", new[] { "CoinId", "Url" })]
    [InlineData("GetCoinImages", new[] { "CoinId" })]
    [InlineData("DeleteCoin", new[] { "CoinId" })]
    [InlineData("GetGradingCompanies", new string[0])]
    public void ImageAndLookupProcedures_DeclareTheParametersCollectibleDataAccessSends(string procedure, string[] parameters)
    {
        var declared = ParameterNames(ProceduresDefinedInDatabaseProject()[procedure]);

        Assert.Equal(parameters.Order(StringComparer.OrdinalIgnoreCase), declared.Order(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void DeleteCoin_RemovesThePurchaseDetail_InOneTransaction_AndReturnsWhetherItDeleted()
    {
        var sql = ProceduresDefinedInDatabaseProject()["DeleteCoin"];

        // Coin photos cascade from dbo.Coin, but dbo.PurchaseDetail.CoinId has no foreign key.
        Assert.Matches(@"DELETE\s+FROM\s+dbo\.Coin\s+WHERE\s+Id\s*=\s*@CoinId", sql);
        Assert.Matches(@"DELETE\s+FROM\s+dbo\.PurchaseDetail\s+WHERE\s+CoinId\s*=\s*@CoinId", sql);
        Assert.Contains("BEGIN TRANSACTION", sql);
        Assert.Contains("SET XACT_ABORT ON", sql);
        Assert.Contains("SELECT @Deleted AS Deleted", sql);
    }

    [Fact]
    public void CoinImages_AreDeletedWithTheirCoin()
    {
        var table = File.ReadAllText(Path.Combine(RepoRoot, "Portfolio.Database", "dbo", "Tables", "CoinImage.sql"));

        Assert.Matches(@"FOREIGN KEY\s*\(\[CoinId\]\)\s*REFERENCES\s*\[dbo\]\.\[Coin\]\s*\(\[Id\]\)\s*ON DELETE CASCADE", table);
    }

    [Fact]
    public void SaveCoin_ReturnsTheNewCoinsId()
    {
        Assert.Contains("SELECT @NewCoinId AS Id", ProceduresDefinedInDatabaseProject()["SaveCoin"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ToSaveCoinParameters_SendsWhetherTheItemIsForSale(bool isForSale)
    {
        var p = Values(CollectibleDataAccess.ToSaveCoinParameters(new AddCollectibleRequest { Description = "x", IsForSale = isForSale }));

        Assert.Equal(isForSale, p["IsForSale"]);
    }

    [Fact]
    public void ToSaveCoinParameters_MapsTheRequest()
    {
        var request = new AddCollectibleRequest
        {
            Year = "1921",
            ListPrice = 45.5m,
            Description = "1921 Peace Dollar",
            MintId = 1,
            DenominationId = 6,
            GradingCompanyId = 2,
            Grade = "MS63",
            PurchaseDetail = new PurchaseDetail
            {
                Quantity = 2,
                Subtotal = 40m,
                Shipping = 4m,
                Tax = 1.5m,
                Total = 45.5m,
                Date = new DateTime(2025, 3, 9).ToString(CultureInfo.CurrentCulture),
                SellerName = "Coin Shop",
                SellerAddress = "Phoenix, AZ",
            },
        };

        var p = Values(CollectibleDataAccess.ToSaveCoinParameters(request));

        Assert.Equal("1921", p["Year"]);
        Assert.Equal(45.5m, p["ListPrice"]);
        Assert.Equal("1921 Peace Dollar", p["Description"]);
        Assert.Equal(2, p["Quantity"]);
        Assert.Equal(40m, p["Subtotal"]);
        Assert.Equal(4m, p["Shipping"]);
        Assert.Equal(1.5m, p["Tax"]);
        Assert.Equal(45.5m, p["Total"]);
        Assert.Equal(new DateTime(2025, 3, 9), p["Date"]);
        Assert.Equal("Coin Shop", p["SellerName"]);
        Assert.Equal("Phoenix, AZ", p["SellerAddress"]);
        Assert.Equal(1, p["MintId"]);
        Assert.Equal(6, p["DenominationId"]);
        Assert.Equal(2, p["GradingCompanyId"]);
        Assert.Equal("MS63", p["Grade"]);
    }

    [Fact]
    public void ToSaveCoinParameters_FillsRequiredColumns_WhenOptionalValuesAreMissing()
    {
        var request = new AddCollectibleRequest { Description = "Wheat cent" };
        request.PurchaseDetail.Subtotal = null;
        request.PurchaseDetail.Date = "not a date";

        var p = Values(CollectibleDataAccess.ToSaveCoinParameters(request));

        Assert.Equal(string.Empty, p["Year"]); // dbo.Coin.Year is NOT NULL
        Assert.Equal(0m, p["Subtotal"]);
        Assert.Null(p["Date"]);
        Assert.Null(p["MintId"]);
        Assert.Null(p["DenominationId"]);
        Assert.Null(p["GradingCompanyId"]);
        Assert.Null(p["Grade"]);
    }

    [Fact]
    public void UpdateCoinParameters_MatchTheProcedureSignature()
    {
        var expected = ParameterNames(ProceduresDefinedInDatabaseProject()["UpdateCoin"]);

        var sent = Values(CollectibleDataAccess.ToUpdateCoinParameters(new UpdateCollectibleRequest())).Keys;

        Assert.NotEmpty(expected);
        Assert.Equal(expected.Order(StringComparer.OrdinalIgnoreCase), sent.Order(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void GetCoinForEdit_TakesTheId_AndReturnsEveryEditableColumn()
    {
        var sql = ProceduresDefinedInDatabaseProject()["GetCoinForEdit"];

        Assert.Equal(["Id"], ParameterNames(sql));
        foreach (var column in typeof(CollectibleDataAccess.CoinEditRow).GetProperties().Select(p => p.Name))
        {
            Assert.Matches($@"\.\[{column}\]", sql);
        }
    }

    [Fact]
    public void UpdateCoin_UpdatesCoinAndPurchaseDetail_InOneTransaction_AndReturnsWhetherItUpdated()
    {
        var sql = ProceduresDefinedInDatabaseProject()["UpdateCoin"];

        Assert.Matches(@"UPDATE\s+dbo\.Coin\s+SET", sql);
        Assert.Matches(@"UPDATE\s+dbo\.PurchaseDetail\s+SET", sql);
        Assert.Matches(@"INSERT\s+INTO\s+dbo\.PurchaseDetail", sql); // for coins saved without one
        Assert.Contains("BEGIN TRANSACTION", sql);
        Assert.Contains("SET XACT_ABORT ON", sql);
        Assert.Contains("SELECT @Updated AS Updated", sql);
    }

    [Fact]
    public void ToUpdateCoinParameters_MapsTheRequest()
    {
        var request = new UpdateCollectibleRequest
        {
            Id = 42,
            Year = "1888",
            ListPrice = 80m,
            Description = "1888-O Morgan Dollar",
            LongDescription = "<p>Nice luster</p>",
            MintId = 3,
            DenominationId = 6,
            GradingCompanyId = 1,
            Grade = "AU58",
            IsForSale = true,
        };
        request.PurchaseDetail.Quantity = 1;
        request.PurchaseDetail.Subtotal = 70m;
        request.PurchaseDetail.Shipping = 5m;
        request.PurchaseDetail.Tax = 2m;
        request.PurchaseDetail.Total = 77m;
        request.PurchaseDetail.Date = "2024-06-15";
        request.PurchaseDetail.SellerName = "Coin Shop";
        request.PurchaseDetail.SellerAddress = "Hartford, CT";

        var p = Values(CollectibleDataAccess.ToUpdateCoinParameters(request));

        Assert.Equal(42, p["Id"]);
        Assert.Equal("1888", p["Year"]);
        Assert.Equal(80m, p["ListPrice"]);
        Assert.Equal("1888-O Morgan Dollar", p["Description"]);
        Assert.Equal("<p>Nice luster</p>", p["LongDescription"]);
        Assert.Equal(1, p["Quantity"]);
        Assert.Equal(70m, p["Subtotal"]);
        Assert.Equal(5m, p["Shipping"]);
        Assert.Equal(2m, p["Tax"]);
        Assert.Equal(77m, p["Total"]);
        Assert.Equal(new DateTime(2024, 6, 15), p["Date"]);
        Assert.Equal("Coin Shop", p["SellerName"]);
        Assert.Equal("Hartford, CT", p["SellerAddress"]);
        Assert.Equal(3, p["MintId"]);
        Assert.Equal(6, p["DenominationId"]);
        Assert.Equal(1, p["GradingCompanyId"]);
        Assert.Equal("AU58", p["Grade"]);
        Assert.Equal(true, p["IsForSale"]);
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("not a date", null)]
    [InlineData("2023-01-31", "2023-01-31")]
    public void ToUpdateCoinParameters_ReadsTheDateInputsFormat_AndBlankIsNull(string typed, string? expected)
    {
        var request = new UpdateCollectibleRequest { Description = "x", LongDescription = "  " };
        request.PurchaseDetail.Date = typed;
        request.PurchaseDetail.Subtotal = null;

        var p = Values(CollectibleDataAccess.ToUpdateCoinParameters(request));

        Assert.Equal(expected == null ? null : DateTime.ParseExact(expected, "yyyy-MM-dd", CultureInfo.InvariantCulture), p["Date"]);
        Assert.Null(p["LongDescription"]);
        Assert.Equal(0m, p["Subtotal"]);
        Assert.Equal(string.Empty, p["Year"]);
    }

    [Fact]
    public void ToUpdateRequest_FillsTheEditForm_FromTheDatabaseRow()
    {
        var row = new CollectibleDataAccess.CoinEditRow
        {
            Id = 9,
            Year = "1829",
            ListPrice = null,
            Description = "1829 Capped Bust Half",
            LongDescription = "Details",
            Quantity = 2,
            MintId = 1,
            DenominationId = 5,
            GradingCompanyId = null,
            Grade = "VF20",
            IsForSale = false,
            Subtotal = 150m,
            Shipping = null,
            Tax = 9.5m,
            Total = 159.5m,
            Date = new DateTime(2022, 11, 3, 14, 30, 0),
            SellerName = "Dealer",
            SellerAddress = null,
        };

        var request = CollectibleDataAccess.ToUpdateRequest(row);

        Assert.Equal(9, request.Id);
        Assert.Equal("1829", request.Year);
        Assert.Equal(0m, request.ListPrice);
        Assert.Equal("1829 Capped Bust Half", request.Description);
        Assert.Equal("Details", request.LongDescription);
        Assert.Equal(1, request.MintId);
        Assert.Equal(5, request.DenominationId);
        Assert.Null(request.GradingCompanyId);
        Assert.Equal("VF20", request.Grade);
        Assert.False(request.IsForSale);
        Assert.Equal(2, request.PurchaseDetail.Quantity);
        Assert.Equal(150m, request.PurchaseDetail.Subtotal);
        Assert.Equal(0m, request.PurchaseDetail.Shipping);
        Assert.Equal(9.5m, request.PurchaseDetail.Tax);
        Assert.Equal(159.5m, request.PurchaseDetail.Total);
        Assert.Equal("2022-11-03", request.PurchaseDetail.Date);
        Assert.Equal("Dealer", request.PurchaseDetail.SellerName);
        Assert.Null(request.PurchaseDetail.SellerAddress);
    }

    [Fact]
    public void ToUpdateRequest_LeavesTheDateBlank_WhenThereIsNoPurchaseDetail()
    {
        var request = CollectibleDataAccess.ToUpdateRequest(new CollectibleDataAccess.CoinEditRow { Id = 1, Description = "x" });

        Assert.Equal(string.Empty, request.PurchaseDetail.Date);
        Assert.Equal(0m, request.PurchaseDetail.Subtotal);
    }

    private static Dictionary<string, object?> Values(object parameters) =>
        parameters.GetType().GetProperties().ToDictionary(p => p.Name, p => p.GetValue(parameters));

    /// <summary>Procedure names used as "dbo.Name" string literals in the application source.</summary>
    private static HashSet<string> ProceduresCalledByCode()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var project in new[] { "Portfolio.Shared", "Portfolio.API", "Portfolio.UI" })
        {
            foreach (var file in SourceFiles(Path.Combine(RepoRoot, project), "*.cs"))
            {
                foreach (Match match in ProcedureLiteral().Matches(File.ReadAllText(file)))
                {
                    names.Add(match.Groups[1].Value);
                }
            }
        }
        return names;
    }

    /// <summary>Procedure name to its CREATE PROCEDURE script, for every procedure in Portfolio.Database.</summary>
    private static Dictionary<string, string> ProceduresDefinedInDatabaseProject()
    {
        var procedures = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in SourceFiles(Path.Combine(RepoRoot, "Portfolio.Database"), "*.sql"))
        {
            var sql = File.ReadAllText(file);
            foreach (Match match in CreateProcedure().Matches(sql))
            {
                procedures[match.Groups[1].Value] = sql;
            }
        }
        return procedures;
    }

    /// <summary>The @parameters declared before the procedure body.</summary>
    private static HashSet<string> ParameterNames(string createProcedureSql)
    {
        var header = BodyStart().Split(createProcedureSql, 2)[0];
        return ParameterDeclaration().Matches(header).Select(m => m.Groups[1].Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static IEnumerable<string> SourceFiles(string directory, string pattern) =>
        Directory.EnumerateFiles(directory, pattern, SearchOption.AllDirectories)
            .Where(f => !f.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(part => part is "bin" or "obj"));

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Portfolio.sln"))) return dir.FullName;
        }
        throw new InvalidOperationException("Could not find Portfolio.sln above " + AppContext.BaseDirectory);
    }

    [GeneratedRegex("\"dbo\\.(\\w+)\"")]
    private static partial Regex ProcedureLiteral();

    [GeneratedRegex(@"CREATE\s+(?:OR\s+ALTER\s+)?PROC(?:EDURE)?\s+(?:\[?dbo\]?\.)?\[?(\w+)\]?", RegexOptions.IgnoreCase)]
    private static partial Regex CreateProcedure();

    [GeneratedRegex(@"^\s*AS\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex BodyStart();

    [GeneratedRegex(@"@(\w+)\s+[A-Za-z]")]
    private static partial Regex ParameterDeclaration();
}
