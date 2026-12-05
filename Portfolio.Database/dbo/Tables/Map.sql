-- One row per historical Arizona highway map. The type and source are lookups (MapType, MapSource).
-- The thumbnail URL is not stored: it is always the Zoomify tile 'tilegroup0/0-0-0.jpg' under [Url],
-- so the procedures derive it.
CREATE TABLE [dbo].[Map] (
    [Id]              INT             IDENTITY (1, 1) NOT NULL,
    [Year]            SMALLINT        NOT NULL,
    [MonthNumber]     TINYINT         NULL,
    [StateCode]       CHAR (2)        CONSTRAINT [DF_Map_StateCode] DEFAULT ('AZ') NOT NULL,
    [MapTypeId]       INT             NOT NULL,
    [MapSourceId]     INT             NOT NULL,
    [Url]             VARCHAR (255)   NOT NULL,
    [LongDescription] NVARCHAR (4000) NULL,
    CONSTRAINT [PK_Map] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_Map_Url] UNIQUE ([Url]),
    CONSTRAINT [CK_Map_Year] CHECK ([Year] BETWEEN 1900 AND 2100),
    CONSTRAINT [CK_Map_MonthNumber] CHECK ([MonthNumber] BETWEEN 1 AND 12),
    CONSTRAINT [FK_Map_MapType] FOREIGN KEY ([MapTypeId]) REFERENCES [dbo].[MapType] ([Id]),
    CONSTRAINT [FK_Map_MapSource] FOREIGN KEY ([MapSourceId]) REFERENCES [dbo].[MapSource] ([Id])
);
GO

CREATE NONCLUSTERED INDEX [IX_Map_Year]
    ON [dbo].[Map]([Year] ASC, [MonthNumber] ASC);
GO

CREATE NONCLUSTERED INDEX [IX_Map_MapTypeId]
    ON [dbo].[Map]([MapTypeId] ASC);
GO

CREATE NONCLUSTERED INDEX [IX_Map_MapSourceId]
    ON [dbo].[Map]([MapSourceId] ASC);
GO
