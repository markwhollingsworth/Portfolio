CREATE TABLE [dbo].[CoinImage] (
    [Id]        INT           IDENTITY (1, 1) NOT NULL,
    [CoinId]    INT           NOT NULL,
    [Url]       VARCHAR (500) NOT NULL,
    [SortOrder] INT           NOT NULL,
    [CreatedAt] DATETIME2 (0) CONSTRAINT [DF_CoinImage_CreatedAt] DEFAULT (SYSUTCDATETIME()) NOT NULL,
    CONSTRAINT [PK_CoinImage] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_CoinImage_Coin] FOREIGN KEY ([CoinId]) REFERENCES [dbo].[Coin] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [UQ_CoinImage_Url] UNIQUE ([Url])
);


GO

CREATE NONCLUSTERED INDEX [IX_CoinImage_CoinId_SortOrder]
    ON [dbo].[CoinImage]([CoinId] ASC, [SortOrder] ASC);


GO
