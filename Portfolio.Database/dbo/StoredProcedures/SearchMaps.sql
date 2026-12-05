-- =============================================
-- Description: Searches maps by year, month name or map type, case-insensitively
--              (e.g. '195' finds every 1950s map, 'june' finds June maps,
--              'interstate' finds interstate system maps). Oldest first.
-- =============================================
CREATE PROCEDURE [dbo].[SearchMaps]
(
    @SearchText VARCHAR (100)
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Search VARCHAR (100) = LTRIM(RTRIM(@SearchText));

    IF @Search IS NULL OR @Search = ''
    BEGIN
        -- Return the shape with no rows, so callers always get the same result set.
        SELECT TOP (0) [Id], [Year], [Month], [State], [Url], [Description], [Source], [ImageUrl], [LongDescription]
        FROM [dbo].[MapDetail];
        RETURN;
    END

    -- Treat LIKE wildcards in the input as literal characters.
    DECLARE @Pattern VARCHAR (310) =
        '%' + REPLACE(REPLACE(REPLACE(@Search, '[', '[[]'), '%', '[%]'), '_', '[_]') + '%';

    SELECT [Id], [Year], [Month], [State], [Url], [Description], [Source], [ImageUrl], [LongDescription]
    FROM [dbo].[MapDetail]
    WHERE [Description] LIKE @Pattern
       OR [Year] LIKE @Pattern
       OR [Month] LIKE @Pattern
    ORDER BY [YearNumber], [MonthNumber], [Id];
END
GO
