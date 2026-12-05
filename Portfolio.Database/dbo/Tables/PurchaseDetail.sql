CREATE TABLE [dbo].[PurchaseDetail] (
    [Id]            INT           IDENTITY (1, 1) NOT NULL,
    [Subtotal]      MONEY         DEFAULT ((0.00)) NULL,
    [Shipping]      MONEY         DEFAULT ((0.00)) NULL,
    [Tax]           MONEY         DEFAULT ((0.00)) NULL,
    [Total]         MONEY         DEFAULT ((0.00)) NULL,
    [Date]          DATETIME      NULL,
    [SellerName]    VARCHAR (250) NULL,
    [SellerAddress] VARCHAR (500) NULL,
    [Quantity]      INT           DEFAULT ((0)) NOT NULL,
    [CoinId]        INT           NOT NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC)
);


GO

