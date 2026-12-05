CREATE TABLE [dbo].[Coin] (
    [Id]               INT            IDENTITY (1, 1) NOT NULL,
    [Year]             VARCHAR (250)  NOT NULL,
    [ListPrice]        MONEY          NULL,
    [Description]      VARCHAR (1000) NOT NULL,
    [Quantity]         INT            DEFAULT ((0)) NOT NULL,
    [PurchaseDetailId] INT            NULL,
    [DenominationId]   INT            NULL,
    [MintId]           INT            NULL,
    [GradingCompanyId] INT            NULL,
    [Grade]            VARCHAR (50)   NULL,
    [IsForSale]        BIT            DEFAULT ((0)) NOT NULL,
    [LongDescription]  VARCHAR (5000) NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Coin_Denomination] FOREIGN KEY ([DenominationId]) REFERENCES [dbo].[Denomination] ([Id]) ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT [FK_Coin_GradingCompany] FOREIGN KEY ([GradingCompanyId]) REFERENCES [dbo].[GradingCompany] ([Id]) ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT [FK_Coin_Mint] FOREIGN KEY ([MintId]) REFERENCES [dbo].[Mint] ([Id]) ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT [FK_Coin_PurchaseDetail] FOREIGN KEY ([PurchaseDetailId]) REFERENCES [dbo].[PurchaseDetail] ([Id]) ON DELETE CASCADE ON UPDATE CASCADE
);


GO

