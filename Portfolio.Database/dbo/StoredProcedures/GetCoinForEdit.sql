-- =============================================
-- Author:      Mark Hollingsworth
-- Create Date: 12/6/26
-- Description: Gets everything the owner can edit about a coin, including its purchase detail.
--              Returns no row when the coin doesn't exist.
-- =============================================
CREATE PROCEDURE [dbo].[GetCoinForEdit]
(
    @Id INT
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT c.[Id],
           c.[Year],
           c.[ListPrice],
           c.[Description],
           c.[LongDescription],
           c.[Quantity],
           c.[MintId],
           c.[DenominationId],
           c.[GradingCompanyId],
           c.[Grade],
           c.[IsForSale],
           pd.[Subtotal],
           pd.[Shipping],
           pd.[Tax],
           pd.[Total],
           pd.[Date],
           pd.[SellerName],
           pd.[SellerAddress]
    FROM dbo.Coin c
    LEFT JOIN dbo.PurchaseDetail pd
      ON pd.Id = c.PurchaseDetailId
    WHERE c.Id = @Id;
END

GO
