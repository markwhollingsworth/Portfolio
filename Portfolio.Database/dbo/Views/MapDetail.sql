-- The flattened shape the application reads (it matches MapModel), shared by the map procedures.
CREATE VIEW [dbo].[MapDetail]
AS
SELECT m.[Id],
       CAST(m.[Year] AS VARCHAR (4)) AS [Year],
       CHOOSE(m.[MonthNumber], 'January', 'February', 'March', 'April', 'May', 'June', 'July',
              'August', 'September', 'October', 'November', 'December') AS [Month],
       m.[MonthNumber],
       m.[StateCode] AS [State],
       m.[Url],
       mt.[Description],
       ms.[Name] AS [Source],
       m.[Url] + 'tilegroup0/0-0-0.jpg' AS [ImageUrl],
       m.[LongDescription],
       m.[Year] AS [YearNumber]
FROM [dbo].[Map] m
INNER JOIN [dbo].[MapType] mt
    ON mt.[Id] = m.[MapTypeId]
INNER JOIN [dbo].[MapSource] ms
    ON ms.[Id] = m.[MapSourceId];
GO
