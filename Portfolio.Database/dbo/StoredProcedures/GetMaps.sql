-- =============================================
-- Description: Gets all historical Arizona highway maps, oldest first.
-- =============================================
CREATE PROCEDURE [dbo].[GetMaps]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [Id], [Year], [Month], [State], [Url], [Description], [Source], [ImageUrl], [LongDescription]
    FROM [dbo].[MapDetail]
    ORDER BY [YearNumber], [MonthNumber], [Id];
END
GO
