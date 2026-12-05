-- =============================================
-- Description: Gets a single historical Arizona highway map.
-- =============================================
CREATE PROCEDURE [dbo].[GetMapById]
(
    @Id INT
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [Id], [Year], [Month], [State], [Url], [Description], [Source], [ImageUrl], [LongDescription]
    FROM [dbo].[MapDetail]
    WHERE [Id] = @Id;
END
GO
