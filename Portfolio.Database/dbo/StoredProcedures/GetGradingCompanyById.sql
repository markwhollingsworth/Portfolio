-- =============================================
-- Author:      Mark Hollingsworth
-- Create Date: Feb 15 2026
-- Description: Gets a grading company by id
-- =============================================
CREATE PROCEDURE dbo.GetGradingCompanyById
(
    -- Add the parameters for the stored procedure here
    @Id INT
)
AS
BEGIN
    -- SET NOCOUNT ON added to prevent extra result sets from
    -- interfering with SELECT statements.
    SET NOCOUNT ON

    -- Insert statements for procedure here
    SELECT Id,
           Description,
           Abbreviation
    FROM dbo.GradingCompany
    WHERE id = @Id
END

GO

