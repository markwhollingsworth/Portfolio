-- =============================================
-- Author:      Mark Hollingsworth
-- Create Date: 1-16-2023
-- Updates: 11-9-2024 - fix broken joins
-- Description: Gets coin inventory
-- =============================================
CREATE PROCEDURE [dbo].[GetInventory]
    @PageNumber INT = 1,
    @PageSize INT = 9,
	@Denomination INT = 0,
	@SearchTerm VARCHAR(150) = NULL
AS
BEGIN
    -- SET NOCOUNT ON added to prevent extra result sets from
    -- interfering with SELECT statements.
    SET NOCOUNT ON

	DECLARE @Offset INT = (@PageNumber - 1) * @PageSize;
    DECLARE @SanitizedSearch VARCHAR(150);

	-- Sanitize search term by escaping wildcard characters
    IF @SearchTerm IS NOT NULL
    BEGIN
        SET @SanitizedSearch = REPLACE(REPLACE(REPLACE(@SearchTerm, '[', '[[]'), '%', '[%]'), '_', '[_]');
    END
    
    -- Get total count
    SELECT COUNT(*) AS TotalRecords
    FROM dbo.Coin
	WHERE (@Denomination = 0 OR DenominationId = @Denomination)
	  AND (@SearchTerm IS NULL OR Description LIKE '%' + @SanitizedSearch + '%');

    SELECT c.Id
	      ,c.Year
	      ,c.Description 
		  ,c.ListPrice
		  ,ISNULL(c.Quantity, 0) AS Quantity
		  ,c.IsForSale
		  ,img.Url AS ImageUrl
		  ,MintId = m.Id
		  ,DenominationId = d.Id
		  ,GradingCompanyId = gc.Id
		  ,CollectibleType = 1
	FROM dbo.Coin c
	LEFT JOIN dbo.PurchaseDetail pd
	  ON c.Id = pd.CoinId
	LEFT JOIN dbo.Denomination d
	  ON c.DenominationId = d.Id
	LEFT JOIN dbo.Mint m 
	  ON c.MintId = m.Id
	LEFT JOIN dbo.GradingCompany gc
	  ON gc.Id = c.GradingCompanyId
	OUTER APPLY (SELECT TOP (1) ci.Url
	             FROM dbo.CoinImage ci
	             WHERE ci.CoinId = c.Id
	             ORDER BY ci.SortOrder, ci.Id) img
	WHERE (@Denomination = 0 OR DenominationId = @Denomination)
	  AND (@SearchTerm IS NULL OR c.Description LIKE '%' + @SanitizedSearch + '%')
	ORDER BY c.Id
    OFFSET @Offset ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END

GO

