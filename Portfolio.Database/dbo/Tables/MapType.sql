CREATE TABLE [dbo].[MapType] (
    [Id]          INT           NOT NULL,
    [Description] VARCHAR (100) NOT NULL,
    CONSTRAINT [PK_MapType] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_MapType_Description] UNIQUE ([Description])
);
GO
