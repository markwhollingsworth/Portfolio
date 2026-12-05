-- =============================================
-- Author:      Mark Hollingsworth
-- Create Date: 1/26/23
-- Description: Deletes a coin, its photos (by cascade) and its purchase detail.
--              Returns 1 when the coin was deleted, or 0 when it doesn't exist.
-- =============================================
CREATE PROCEDURE dbo.DeleteCoin
(
    @CoinId INT
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DELETE
    FROM dbo.Coin
    WHERE Id = @CoinId;

    DECLARE @Deleted INT = @@ROWCOUNT;

    -- dbo.PurchaseDetail.CoinId has no foreign key, so nothing cascades to it.
    IF @Deleted > 0
    BEGIN
        DELETE
        FROM dbo.PurchaseDetail
        WHERE CoinId = @CoinId;
    END

    COMMIT TRANSACTION;

    SELECT @Deleted AS Deleted;
END

GO
