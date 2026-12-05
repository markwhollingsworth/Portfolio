-- =============================================
-- Description: Adds a photo of a coin, after any it already has.
--              Returns the new image's id, or 0 when the coin doesn't exist.
-- =============================================
CREATE PROCEDURE [dbo].[AddCoinImage]
(
    @CoinId INT,
    @Url VARCHAR(500)
)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Coin WHERE Id = @CoinId)
    BEGIN
        SELECT 0 AS Id;
        RETURN;
    END

    INSERT INTO dbo.CoinImage ([CoinId], [Url], [SortOrder])
    SELECT @CoinId, @Url, ISNULL(MAX([SortOrder]), 0) + 1
    FROM dbo.CoinImage WITH (UPDLOCK, HOLDLOCK)
    WHERE [CoinId] = @CoinId;

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
END

GO
