CREATE   PROCEDURE dbo.GetAllCollectibles
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        c.Id,
        c.Year,
        c.ListPrice,
        c.Description,
        c.LongDescription,
        c.Quantity,
        c.IsForSale,
        c.MintId,
        --m.MintName,
        --m.MintAbbreviation,
        d.Id AS DenominationId,
        g.Id As GradingCompanyId,
        --g.GradingCompanyDescription,
        --g.GradingCompanyAbbreviation,
        1 As CollectibleType--c.CollectibleType,
        --c.DenominationId AS Denomination
    FROM dbo.Coin c
    LEFT JOIN dbo.Mint m ON c.MintId = m.Id
    LEFT JOIN dbo.Denomination d ON c.DenominationId = d.Id
    LEFT JOIN dbo.GradingCompany g ON c.GradingCompanyId = g.Id
    ORDER BY c.Id;
END;

GO

