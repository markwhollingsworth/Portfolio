CREATE TABLE [dbo].[Mint] (
    [Id]           INT          IDENTITY (1, 1) NOT NULL,
    [Abbreviation] VARCHAR (5)  NOT NULL,
    [Name]         VARCHAR (50) NOT NULL,
    [IsActive]     BIT          NOT NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC)
);


GO

