-- =============================================
-- Author:      Mark Hollingsworth
-- Create Date: 12/6/26
-- Description: Updates a coin and its purchase detail (adding one if the coin has none).
--              Returns 1 when the coin was updated, or 0 when it doesn't exist.
-- =============================================
CREATE PROCEDURE [dbo].[UpdateCoin]
(
    @Id INT,
    @Year VARCHAR(250),
    @ListPrice DECIMAL(9,2),
    @Description VARCHAR(1000),
    @LongDescription VARCHAR(5000) = NULL,
    @Quantity INT,
    @Subtotal DECIMAL(9,2),
    @Shipping DECIMAL(9,2),
    @Tax DECIMAL(9,2),
    @Total DECIMAL(9,2),
    @Date DATETIME,
    @SellerName VARCHAR(250),
    @SellerAddress VARCHAR(500),
    @MintId INT = NULL,
    @DenominationId INT = NULL,
    @GradingCompanyId INT = NULL,
    @Grade VARCHAR(50) = NULL,
    @IsForSale BIT = 0
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE dbo.Coin
    SET [Year] = @Year,
        [ListPrice] = @ListPrice,
        [Description] = @Description,
        [LongDescription] = @LongDescription,
        [Quantity] = @Quantity,
        [MintId] = @MintId,
        [DenominationId] = @DenominationId,
        [GradingCompanyId] = @GradingCompanyId,
        [Grade] = @Grade,
        [IsForSale] = @IsForSale
    WHERE Id = @Id;

    DECLARE @Updated INT = @@ROWCOUNT;

    IF @Updated > 0
    BEGIN
        DECLARE @PurchaseDetailId INT = (SELECT PurchaseDetailId FROM dbo.Coin WHERE Id = @Id);

        IF @PurchaseDetailId IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.PurchaseDetail WHERE Id = @PurchaseDetailId)
        BEGIN
            UPDATE dbo.PurchaseDetail
            SET [Subtotal] = @Subtotal,
                [Shipping] = @Shipping,
                [Tax] = @Tax,
                [Total] = @Total,
                [Date] = @Date,
                [SellerName] = @SellerName,
                [SellerAddress] = @SellerAddress,
                [Quantity] = @Quantity
            WHERE Id = @PurchaseDetailId;
        END
        ELSE
        BEGIN
            INSERT INTO dbo.PurchaseDetail([Subtotal], [Shipping], [Tax], [Total], [Date], [SellerName], [SellerAddress], [Quantity], [CoinId])
            VALUES(@Subtotal, @Shipping, @Tax, @Total, @Date, @SellerName, @SellerAddress, @Quantity, @Id);

            UPDATE dbo.Coin
            SET PurchaseDetailId = SCOPE_IDENTITY()
            WHERE Id = @Id;
        END
    END

    COMMIT TRANSACTION;

    SELECT @Updated AS Updated;
END

GO
