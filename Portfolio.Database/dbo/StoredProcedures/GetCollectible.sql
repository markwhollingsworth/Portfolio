-- =============================================
-- Author:      Mark Hollingsworth
-- Create Date: 1/31/23
-- Description: Gets a coin for a given Id.
-- =============================================
CREATE PROCEDURE [dbo].[GetCollectible]
(
    @Id INT,
    @CollectibleType INT
)
AS
BEGIN
    -- SET NOCOUNT ON added to prevent extra result sets from
    -- interfering with SELECT statements.
    SET NOCOUNT ON

    IF @CollectibleType = 1
    BEGIN
        SELECT c.[Id], 
	           c.[Year], 
	    	   c.[ListPrice], 
               c.[Description],
	    	   c.[Quantity],
               c.[IsForSale],
               c.[PurchaseDetailId],
               c.[MintId],
               c.LongDescription,
               d.[Id] As DenominationId,
               gc.Id AS GradingCompanyId
	    FROM dbo.Coin c
        LEFT JOIN dbo.PurchaseDetail pd
	      ON c.Id = pd.CoinId
	    LEFT JOIN dbo.Denomination d
	      ON c.DenominationId = d.Id
	    LEFT JOIN dbo.Mint m 
	      ON c.MintId = m.Id
	    LEFT JOIN dbo.GradingCompany gc
	      ON gc.Id = c.GradingCompanyId
	    WHERE c.Id = @Id;
    END
END

GO

