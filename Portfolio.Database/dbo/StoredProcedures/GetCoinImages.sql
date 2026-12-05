-- =============================================
-- Description: Gets the photos of a coin, in the order they were added.
-- =============================================
CREATE PROCEDURE [dbo].[GetCoinImages]
(
    @CoinId INT
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [Url]
    FROM dbo.CoinImage
    WHERE [CoinId] = @CoinId
    ORDER BY [SortOrder], [Id];
END

GO
