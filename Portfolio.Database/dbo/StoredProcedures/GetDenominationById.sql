-- =============================================
-- Author:      Mark Hollingsworth
-- Create Date: Feb 16 2026
-- Description: Gets denomination details by id
-- =============================================
CREATE PROCEDURE dbo.GetDenominationById
(
    -- Add the parameters for the stored procedure here
    @Id int
)
AS
BEGIN
    -- SET NOCOUNT ON added to prevent extra result sets from
    -- interfering with SELECT statements.
    SET NOCOUNT ON

    -- Insert statements for procedure here
    SELECT Id,
           Description
    FROM dbo.Denomination
    WHERE Id = @Id;
END

GO

