CREATE TABLE [dbo].[MapSource] (
    [Id]   INT           NOT NULL,
    [Name] VARCHAR (100) NOT NULL,
    CONSTRAINT [PK_MapSource] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_MapSource_Name] UNIQUE ([Name])
);
GO
