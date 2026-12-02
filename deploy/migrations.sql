IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE TABLE [Categories] (
        [CategoryId] uniqueidentifier NOT NULL,
        [CategoryName] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NULL,
        CONSTRAINT [PK_Categories] PRIMARY KEY ([CategoryId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE TABLE [Currencies] (
        [CurrencyId] uniqueidentifier NOT NULL,
        [CurrencyCode] nvarchar(450) NOT NULL,
        [CurrencyName] nvarchar(max) NOT NULL,
        [Symbol] nvarchar(max) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Currencies] PRIMARY KEY ([CurrencyId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE TABLE [Customers] (
        [CustomerId] uniqueidentifier NOT NULL,
        [CustomerName] nvarchar(max) NOT NULL,
        [Address] nvarchar(300) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_Customers] PRIMARY KEY ([CustomerId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE TABLE [Suppliers] (
        [SupplierId] uniqueidentifier NOT NULL,
        [SupplierName] nvarchar(max) NOT NULL,
        [Address] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_Suppliers] PRIMARY KEY ([SupplierId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE TABLE [Units] (
        [UnitId] uniqueidentifier NOT NULL,
        [UnitName] nvarchar(max) NOT NULL,
        [Abbreviation] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Units] PRIMARY KEY ([UnitId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE TABLE [ExchangeRates] (
        [ExchangeRateId] uniqueidentifier NOT NULL,
        [CurrencyId] uniqueidentifier NOT NULL,
        [Rate] decimal(18,6) NOT NULL,
        [EffectiveDate] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ExchangeRates] PRIMARY KEY ([ExchangeRateId]),
        CONSTRAINT [FK_ExchangeRates_Currencies_CurrencyId] FOREIGN KEY ([CurrencyId]) REFERENCES [Currencies] ([CurrencyId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE TABLE [SalesInvoices] (
        [SalesInvoiceId] uniqueidentifier NOT NULL,
        [InvoiceNumber] nvarchar(450) NOT NULL,
        [CustomerId] uniqueidentifier NOT NULL,
        [CurrencyId] uniqueidentifier NOT NULL,
        [InvoiceDate] datetime2 NOT NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [PaidAmount] decimal(18,2) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SalesInvoices] PRIMARY KEY ([SalesInvoiceId]),
        CONSTRAINT [CK_SalesInvoices_PaidAmount] CHECK ([PaidAmount] >= 0 AND [PaidAmount] <= [TotalAmount]),
        CONSTRAINT [FK_SalesInvoices_Currencies_CurrencyId] FOREIGN KEY ([CurrencyId]) REFERENCES [Currencies] ([CurrencyId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalesInvoices_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE TABLE [Products] (
        [ProductId] uniqueidentifier NOT NULL,
        [ProductName] nvarchar(200) NOT NULL,
        [Description] nvarchar(500) NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        [UnitId] uniqueidentifier NOT NULL,
        [CurrencyId] uniqueidentifier NOT NULL,
        [PurchasePrice] decimal(18,2) NOT NULL,
        [SellingPrice] decimal(18,2) NOT NULL,
        [QuantityInStock] decimal(18,3) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Products] PRIMARY KEY ([ProductId]),
        CONSTRAINT [CK_Products_QuantityInStock] CHECK ([QuantityInStock] >= 0),
        CONSTRAINT [FK_Products_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([CategoryId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Products_Currencies_CurrencyId] FOREIGN KEY ([CurrencyId]) REFERENCES [Currencies] ([CurrencyId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Products_Units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [Units] ([UnitId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE TABLE [SalesInvoiceItems] (
        [SalesInvoiceItemId] uniqueidentifier NOT NULL,
        [SalesInvoiceId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [TotalPrice] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_SalesInvoiceItems] PRIMARY KEY ([SalesInvoiceItemId]),
        CONSTRAINT [CK_SalesInvoiceItems_Quantity] CHECK ([Quantity] > 0),
        CONSTRAINT [FK_SalesInvoiceItems_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([ProductId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalesInvoiceItems_SalesInvoices_SalesInvoiceId] FOREIGN KEY ([SalesInvoiceId]) REFERENCES [SalesInvoices] ([SalesInvoiceId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Currencies_CurrencyCode] ON [Currencies] ([CurrencyCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ExchangeRates_CurrencyId_EffectiveDate] ON [ExchangeRates] ([CurrencyId], [EffectiveDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE INDEX [IX_Products_CategoryId] ON [Products] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE INDEX [IX_Products_CurrencyId] ON [Products] ([CurrencyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE INDEX [IX_Products_UnitId] ON [Products] ([UnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE INDEX [IX_SalesInvoiceItems_ProductId] ON [SalesInvoiceItems] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE INDEX [IX_SalesInvoiceItems_SalesInvoiceId] ON [SalesInvoiceItems] ([SalesInvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE INDEX [IX_SalesInvoices_CurrencyId] ON [SalesInvoices] ([CurrencyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE INDEX [IX_SalesInvoices_CustomerId] ON [SalesInvoices] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SalesInvoices_InvoiceNumber] ON [SalesInvoices] ([InvoiceNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173307_AddProductRowVersionAndItemCheck'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261116173307_AddProductRowVersionAndItemCheck', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116194658_AddIdentityTables'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116194658_AddIdentityTables'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] uniqueidentifier NOT NULL,
        [FullName] nvarchar(max) NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116194658_AddIdentityTables'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116194658_AddIdentityTables'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116194658_AddIdentityTables'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116194658_AddIdentityTables'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116194658_AddIdentityTables'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] uniqueidentifier NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116194658_AddIdentityTables'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116194658_AddIdentityTables'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116194658_AddIdentityTables'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116194658_AddIdentityTables'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116194658_AddIdentityTables'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116194658_AddIdentityTables'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116194658_AddIdentityTables'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116194658_AddIdentityTables'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261116194658_AddIdentityTables', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116203430_AddRefreshTokens'
)
BEGIN
    CREATE TABLE [RefreshTokens] (
        [RefreshTokenId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [TokenHash] nvarchar(max) NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [RevokedAt] datetime2 NULL,
        [ReplacedByTokenHash] nvarchar(max) NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([RefreshTokenId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116203430_AddRefreshTokens'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261116203430_AddRefreshTokens', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117190406_AddStockMovements'
)
BEGIN
    CREATE TABLE [StockMovements] (
        [StockMovementId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [Type] nvarchar(20) NOT NULL,
        [QuantityChange] decimal(18,3) NOT NULL,
        [QuantityBefore] decimal(18,3) NOT NULL,
        [QuantityAfter] decimal(18,3) NOT NULL,
        [Reference] nvarchar(100) NULL,
        [Note] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_StockMovements] PRIMARY KEY ([StockMovementId]),
        CONSTRAINT [FK_StockMovements_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([ProductId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117190406_AddStockMovements'
)
BEGIN
    CREATE INDEX [IX_StockMovements_ProductId_CreatedAt] ON [StockMovements] ([ProductId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117190406_AddStockMovements'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261117190406_AddStockMovements', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117195214_AddDualCurrencySalesInvoices'
)
BEGIN
    ALTER TABLE [SalesInvoices] ADD [ExchangeRate] decimal(18,6) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117195214_AddDualCurrencySalesInvoices'
)
BEGIN
    ALTER TABLE [SalesInvoices] ADD [ExchangeRateDate] datetime2 NOT NULL DEFAULT '0001-01-01T00:00:00.0000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117195214_AddDualCurrencySalesInvoices'
)
BEGIN
    ALTER TABLE [SalesInvoices] ADD [PaidAmountAfn] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117195214_AddDualCurrencySalesInvoices'
)
BEGIN
    ALTER TABLE [SalesInvoices] ADD [PaidAmountUsd] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117195214_AddDualCurrencySalesInvoices'
)
BEGIN
    ALTER TABLE [SalesInvoices] ADD [TotalAmountAfn] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117195214_AddDualCurrencySalesInvoices'
)
BEGIN
    ALTER TABLE [SalesInvoices] ADD [TotalAmountUsd] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117195214_AddDualCurrencySalesInvoices'
)
BEGIN
    ALTER TABLE [SalesInvoiceItems] ADD [TotalPriceAfn] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117195214_AddDualCurrencySalesInvoices'
)
BEGIN
    ALTER TABLE [SalesInvoiceItems] ADD [TotalPriceUsd] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117195214_AddDualCurrencySalesInvoices'
)
BEGIN
    ALTER TABLE [SalesInvoiceItems] ADD [UnitPriceAfn] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117195214_AddDualCurrencySalesInvoices'
)
BEGIN
    ALTER TABLE [SalesInvoiceItems] ADD [UnitPriceUsd] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117195214_AddDualCurrencySalesInvoices'
)
BEGIN

                    ;WITH InvoiceRates AS
                    (
                        SELECT
                            si.SalesInvoiceId,
                            COALESCE(
                                (
                                    SELECT TOP (1) er.Rate
                                    FROM ExchangeRates er
                                    INNER JOIN Currencies c ON c.CurrencyId = er.CurrencyId
                                    WHERE c.CurrencyCode = 'USD'
                                      AND c.IsActive = 1
                                      AND er.EffectiveDate <= si.InvoiceDate
                                      AND er.Rate > 0
                                    ORDER BY er.EffectiveDate DESC, er.CreatedAt DESC
                                ),
                                1.000000
                            ) AS FrozenRate,
                            COALESCE(
                                (
                                    SELECT TOP (1) er.EffectiveDate
                                    FROM ExchangeRates er
                                    INNER JOIN Currencies c ON c.CurrencyId = er.CurrencyId
                                    WHERE c.CurrencyCode = 'USD'
                                      AND c.IsActive = 1
                                      AND er.EffectiveDate <= si.InvoiceDate
                                      AND er.Rate > 0
                                    ORDER BY er.EffectiveDate DESC, er.CreatedAt DESC
                                ),
                                si.InvoiceDate
                            ) AS FrozenRateDate
                        FROM SalesInvoices si
                    )
                    UPDATE si
                    SET ExchangeRate = ir.FrozenRate,
                        ExchangeRateDate = ir.FrozenRateDate
                    FROM SalesInvoices si
                    INNER JOIN InvoiceRates ir ON ir.SalesInvoiceId = si.SalesInvoiceId;

                    UPDATE si
                    SET
                        TotalAmountUsd = CASE
                            WHEN c.CurrencyCode = 'USD' THEN si.TotalAmount
                            ELSE ROUND(si.TotalAmount / si.ExchangeRate, 2)
                        END,
                        TotalAmountAfn = CASE
                            WHEN c.CurrencyCode = 'AFN' THEN si.TotalAmount
                            ELSE ROUND(si.TotalAmount * si.ExchangeRate, 2)
                        END,
                        PaidAmountUsd = CASE
                            WHEN c.CurrencyCode = 'USD' THEN si.PaidAmount
                            ELSE ROUND(si.PaidAmount / si.ExchangeRate, 2)
                        END,
                        PaidAmountAfn = CASE
                            WHEN c.CurrencyCode = 'AFN' THEN si.PaidAmount
                            ELSE ROUND(si.PaidAmount * si.ExchangeRate, 2)
                        END
                    FROM SalesInvoices si
                    INNER JOIN Currencies c ON c.CurrencyId = si.CurrencyId;

                    UPDATE i
                    SET
                        UnitPriceUsd = CASE
                            WHEN c.CurrencyCode = 'USD' THEN i.UnitPrice
                            ELSE ROUND(i.UnitPrice / si.ExchangeRate, 2)
                        END,
                        UnitPriceAfn = CASE
                            WHEN c.CurrencyCode = 'AFN' THEN i.UnitPrice
                            ELSE ROUND(i.UnitPrice * si.ExchangeRate, 2)
                        END,
                        TotalPriceUsd = CASE
                            WHEN c.CurrencyCode = 'USD' THEN i.TotalPrice
                            ELSE ROUND(i.TotalPrice / si.ExchangeRate, 2)
                        END,
                        TotalPriceAfn = CASE
                            WHEN c.CurrencyCode = 'AFN' THEN i.TotalPrice
                            ELSE ROUND(i.TotalPrice * si.ExchangeRate, 2)
                        END
                    FROM SalesInvoiceItems i
                    INNER JOIN SalesInvoices si ON si.SalesInvoiceId = i.SalesInvoiceId
                    INNER JOIN Currencies c ON c.CurrencyId = si.CurrencyId;
                
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117195214_AddDualCurrencySalesInvoices'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261117195214_AddDualCurrencySalesInvoices', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118163709_AddEmployees'
)
BEGIN
    CREATE TABLE [Employees] (
        [EmployeeId] uniqueidentifier NOT NULL,
        [FullName] nvarchar(200) NOT NULL,
        [PhoneNumber] nvarchar(20) NULL,
        [Address] nvarchar(500) NULL,
        [Position] nvarchar(100) NOT NULL,
        [HireDate] datetime2 NOT NULL,
        [MonthlySalary] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_Employees] PRIMARY KEY ([EmployeeId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118163709_AddEmployees'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118163709_AddEmployees', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118164904_EmployeeAdded'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118164904_EmployeeAdded', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119091605_AddSalaryManagement'
)
BEGIN
    CREATE TABLE [EmployeeSalaries] (
        [EmployeeSalaryId] uniqueidentifier NOT NULL,
        [EmployeeId] uniqueidentifier NOT NULL,
        [SalaryMonth] int NOT NULL,
        [SalaryYear] int NOT NULL,
        [MonthlySalary] decimal(18,2) NOT NULL,
        [PaidAmount] decimal(18,2) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_EmployeeSalaries] PRIMARY KEY ([EmployeeSalaryId]),
        CONSTRAINT [CK_EmployeeSalaries_Month] CHECK ([SalaryMonth] >= 1 AND [SalaryMonth] <= 12),
        CONSTRAINT [CK_EmployeeSalaries_PaidAmount] CHECK ([PaidAmount] >= 0 AND [PaidAmount] <= [MonthlySalary]),
        CONSTRAINT [FK_EmployeeSalaries_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([EmployeeId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119091605_AddSalaryManagement'
)
BEGIN
    CREATE TABLE [SalaryPayments] (
        [SalaryPaymentId] uniqueidentifier NOT NULL,
        [EmployeeSalaryId] uniqueidentifier NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [PaymentDate] datetime2 NOT NULL,
        [Reference] nvarchar(100) NULL,
        [Note] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SalaryPayments] PRIMARY KEY ([SalaryPaymentId]),
        CONSTRAINT [CK_SalaryPayments_Amount] CHECK ([Amount] > 0),
        CONSTRAINT [FK_SalaryPayments_EmployeeSalaries_EmployeeSalaryId] FOREIGN KEY ([EmployeeSalaryId]) REFERENCES [EmployeeSalaries] ([EmployeeSalaryId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119091605_AddSalaryManagement'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EmployeeSalaries_EmployeeId_SalaryMonth_SalaryYear] ON [EmployeeSalaries] ([EmployeeId], [SalaryMonth], [SalaryYear]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119091605_AddSalaryManagement'
)
BEGIN
    CREATE INDEX [IX_SalaryPayments_EmployeeSalaryId] ON [SalaryPayments] ([EmployeeSalaryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119091605_AddSalaryManagement'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119091605_AddSalaryManagement', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119093202_AddEmployeeSalaries'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119093202_AddEmployeeSalaries', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119094745_AddPurchaseManagement'
)
BEGIN
    CREATE TABLE [PurchaseInvoices] (
        [PurchaseInvoiceId] uniqueidentifier NOT NULL,
        [InvoiceNumber] nvarchar(20) NOT NULL,
        [SupplierId] uniqueidentifier NOT NULL,
        [CurrencyId] uniqueidentifier NOT NULL,
        [InvoiceDate] datetime2 NOT NULL,
        [SubTotal] decimal(18,2) NOT NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [PaidAmount] decimal(18,2) NOT NULL,
        [ExchangeRate] decimal(18,6) NOT NULL,
        [ExchangeRateDate] datetime2 NOT NULL,
        [TotalAmountUsd] decimal(18,2) NOT NULL,
        [TotalAmountAfn] decimal(18,2) NOT NULL,
        [PaidAmountUsd] decimal(18,2) NOT NULL,
        [PaidAmountAfn] decimal(18,2) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PurchaseInvoices] PRIMARY KEY ([PurchaseInvoiceId]),
        CONSTRAINT [CK_PurchaseInvoices_Amounts] CHECK ([SubTotal] >= 0 AND [PaidAmount] >= 0 AND [PaidAmount] <= [TotalAmount]),
        CONSTRAINT [FK_PurchaseInvoices_Currencies_CurrencyId] FOREIGN KEY ([CurrencyId]) REFERENCES [Currencies] ([CurrencyId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PurchaseInvoices_Suppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [Suppliers] ([SupplierId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119094745_AddPurchaseManagement'
)
BEGIN
    CREATE TABLE [PurchaseInvoiceItems] (
        [PurchaseInvoiceItemId] uniqueidentifier NOT NULL,
        [PurchaseInvoiceId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [TotalPrice] decimal(18,2) NOT NULL,
        [UnitPriceUsd] decimal(18,2) NOT NULL,
        [UnitPriceAfn] decimal(18,2) NOT NULL,
        [TotalPriceUsd] decimal(18,2) NOT NULL,
        [TotalPriceAfn] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_PurchaseInvoiceItems] PRIMARY KEY ([PurchaseInvoiceItemId]),
        CONSTRAINT [CK_PurchaseInvoiceItems_QuantityAndPrice] CHECK ([Quantity] > 0 AND [UnitPrice] > 0),
        CONSTRAINT [FK_PurchaseInvoiceItems_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([ProductId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PurchaseInvoiceItems_PurchaseInvoices_PurchaseInvoiceId] FOREIGN KEY ([PurchaseInvoiceId]) REFERENCES [PurchaseInvoices] ([PurchaseInvoiceId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119094745_AddPurchaseManagement'
)
BEGIN
    CREATE INDEX [IX_PurchaseInvoiceItems_ProductId] ON [PurchaseInvoiceItems] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119094745_AddPurchaseManagement'
)
BEGIN
    CREATE INDEX [IX_PurchaseInvoiceItems_PurchaseInvoiceId] ON [PurchaseInvoiceItems] ([PurchaseInvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119094745_AddPurchaseManagement'
)
BEGIN
    CREATE INDEX [IX_PurchaseInvoices_CurrencyId] ON [PurchaseInvoices] ([CurrencyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119094745_AddPurchaseManagement'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PurchaseInvoices_InvoiceNumber] ON [PurchaseInvoices] ([InvoiceNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119094745_AddPurchaseManagement'
)
BEGIN
    CREATE INDEX [IX_PurchaseInvoices_SupplierId] ON [PurchaseInvoices] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119094745_AddPurchaseManagement'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119094745_AddPurchaseManagement', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124104929_AddSupplierPayments'
)
BEGIN
    ALTER TABLE [PurchaseInvoices] ADD [PaymentStatus] nvarchar(20) NOT NULL DEFAULT N'Unpaid';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124104929_AddSupplierPayments'
)
BEGIN

                    UPDATE PurchaseInvoices
                    SET PaymentStatus = CASE
                        WHEN PaidAmount <= 0 THEN 'Unpaid'
                        WHEN PaidAmount >= TotalAmount THEN 'Paid'
                        ELSE 'PartiallyPaid'
                    END;
                
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124104929_AddSupplierPayments'
)
BEGIN
    CREATE TABLE [SupplierPayments] (
        [SupplierPaymentId] uniqueidentifier NOT NULL,
        [PurchaseInvoiceId] uniqueidentifier NOT NULL,
        [SupplierId] uniqueidentifier NOT NULL,
        [CurrencyId] uniqueidentifier NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [ExchangeRate] decimal(18,6) NOT NULL,
        [ExchangeRateDate] datetime2 NOT NULL,
        [AmountUsd] decimal(18,2) NOT NULL,
        [AmountAfn] decimal(18,2) NOT NULL,
        [AmountInInvoiceCurrency] decimal(18,2) NOT NULL,
        [PaymentDate] datetime2 NOT NULL,
        [PaymentMethod] nvarchar(30) NOT NULL,
        [ReferenceNumber] nvarchar(100) NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SupplierPayments] PRIMARY KEY ([SupplierPaymentId]),
        CONSTRAINT [CK_SupplierPayments_Amount] CHECK ([Amount] > 0 AND [AmountInInvoiceCurrency] > 0 AND [AmountUsd] >= 0 AND [AmountAfn] >= 0),
        CONSTRAINT [FK_SupplierPayments_Currencies_CurrencyId] FOREIGN KEY ([CurrencyId]) REFERENCES [Currencies] ([CurrencyId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SupplierPayments_PurchaseInvoices_PurchaseInvoiceId] FOREIGN KEY ([PurchaseInvoiceId]) REFERENCES [PurchaseInvoices] ([PurchaseInvoiceId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SupplierPayments_Suppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [Suppliers] ([SupplierId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124104929_AddSupplierPayments'
)
BEGIN
    CREATE INDEX [IX_SupplierPayments_CurrencyId] ON [SupplierPayments] ([CurrencyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124104929_AddSupplierPayments'
)
BEGIN
    CREATE INDEX [IX_SupplierPayments_PurchaseInvoiceId] ON [SupplierPayments] ([PurchaseInvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124104929_AddSupplierPayments'
)
BEGIN
    CREATE INDEX [IX_SupplierPayments_SupplierId_PaymentDate] ON [SupplierPayments] ([SupplierId], [PaymentDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124104929_AddSupplierPayments'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261124104929_AddSupplierPayments', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125164813_AddCustomerPayments'
)
BEGIN
    ALTER TABLE [SalesInvoices] ADD [PaymentStatus] nvarchar(20) NOT NULL DEFAULT N'Unpaid';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125164813_AddCustomerPayments'
)
BEGIN
    UPDATE [SalesInvoices] SET [PaymentStatus] = CASE WHEN [PaidAmount] <= 0 THEN 'Unpaid' WHEN [PaidAmount] >= [TotalAmount] THEN 'Paid' ELSE 'PartiallyPaid' END
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125164813_AddCustomerPayments'
)
BEGIN
    CREATE TABLE [CustomerPayments] (
        [CustomerPaymentId] uniqueidentifier NOT NULL,
        [SalesInvoiceId] uniqueidentifier NOT NULL,
        [CurrencyId] uniqueidentifier NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [ExchangeRate] decimal(18,6) NOT NULL,
        [ExchangeRateDate] datetime2 NOT NULL,
        [AmountUsd] decimal(18,2) NOT NULL,
        [AmountAfn] decimal(18,2) NOT NULL,
        [AmountInInvoiceCurrency] decimal(18,2) NOT NULL,
        [PaymentDate] datetime2 NOT NULL,
        [PaymentMethod] nvarchar(30) NOT NULL,
        [ReferenceNumber] nvarchar(100) NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_CustomerPayments] PRIMARY KEY ([CustomerPaymentId]),
        CONSTRAINT [CK_CustomerPayments_Amount] CHECK ([Amount] > 0 AND [AmountInInvoiceCurrency] > 0 AND [AmountUsd] >= 0 AND [AmountAfn] >= 0),
        CONSTRAINT [FK_CustomerPayments_Currencies_CurrencyId] FOREIGN KEY ([CurrencyId]) REFERENCES [Currencies] ([CurrencyId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CustomerPayments_SalesInvoices_SalesInvoiceId] FOREIGN KEY ([SalesInvoiceId]) REFERENCES [SalesInvoices] ([SalesInvoiceId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125164813_AddCustomerPayments'
)
BEGIN
    CREATE INDEX [IX_CustomerPayments_CurrencyId_PaymentDate] ON [CustomerPayments] ([CurrencyId], [PaymentDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125164813_AddCustomerPayments'
)
BEGIN
    CREATE INDEX [IX_CustomerPayments_SalesInvoiceId_PaymentDate] ON [CustomerPayments] ([SalesInvoiceId], [PaymentDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125164813_AddCustomerPayments'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125164813_AddCustomerPayments', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125170127_VerifyCustomerPaymentsSchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125170127_VerifyCustomerPaymentsSchema', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125182238_AddCustomerCreatorTracking'
)
BEGIN
    ALTER TABLE [Customers] ADD [CreatedByUserId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125182238_AddCustomerCreatorTracking'
)
BEGIN
    CREATE INDEX [IX_Customers_CreatedAt] ON [Customers] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125182238_AddCustomerCreatorTracking'
)
BEGIN
    CREATE INDEX [IX_Customers_CreatedByUserId] ON [Customers] ([CreatedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125182238_AddCustomerCreatorTracking'
)
BEGIN
    ALTER TABLE [Customers] ADD CONSTRAINT [FK_Customers_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125182238_AddCustomerCreatorTracking'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125182238_AddCustomerCreatorTracking', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125183218_CreatedByAdded'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125183218_CreatedByAdded', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125190237_AddEmployeeCreatorTracking'
)
BEGIN
    ALTER TABLE [Employees] ADD [CreatedByUserId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125190237_AddEmployeeCreatorTracking'
)
BEGIN
    CREATE INDEX [IX_Employees_CreatedAt] ON [Employees] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125190237_AddEmployeeCreatorTracking'
)
BEGIN
    CREATE INDEX [IX_Employees_CreatedByUserId] ON [Employees] ([CreatedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125190237_AddEmployeeCreatorTracking'
)
BEGIN
    ALTER TABLE [Employees] ADD CONSTRAINT [FK_Employees_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125190237_AddEmployeeCreatorTracking'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125190237_AddEmployeeCreatorTracking', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125193011_All-Added'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125193011_All-Added', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129171702_ReplaceSalaryPeriodsWithSalaryDate'
)
BEGIN
    DROP INDEX [IX_EmployeeSalaries_EmployeeId_SalaryMonth_SalaryYear] ON [EmployeeSalaries];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129171702_ReplaceSalaryPeriodsWithSalaryDate'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[EmployeeSalaries]') AND [c].[name] = N'SalaryMonth');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [EmployeeSalaries] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [EmployeeSalaries] ALTER COLUMN [SalaryMonth] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129171702_ReplaceSalaryPeriodsWithSalaryDate'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[EmployeeSalaries]') AND [c].[name] = N'SalaryYear');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [EmployeeSalaries] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [EmployeeSalaries] ALTER COLUMN [SalaryYear] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129171702_ReplaceSalaryPeriodsWithSalaryDate'
)
BEGIN
    ALTER TABLE [EmployeeSalaries] ADD [SalaryDate] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129171702_ReplaceSalaryPeriodsWithSalaryDate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_EmployeeSalaries_EmployeeId_SalaryDate] ON [EmployeeSalaries] ([EmployeeId], [SalaryDate]) WHERE [SalaryDate] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129171702_ReplaceSalaryPeriodsWithSalaryDate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129171702_ReplaceSalaryPeriodsWithSalaryDate', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN
    ALTER TABLE [SalesInvoices] ADD [ExchangeRateIsManual] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN
    ALTER TABLE [SalesInvoiceItems] ADD [ExchangeRate] decimal(18,6) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN
    ALTER TABLE [SalesInvoiceItems] ADD [LineCurrencyCode] nvarchar(3) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN
    ALTER TABLE [SalesInvoiceItems] ADD [LineTotal] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN
    ALTER TABLE [SalesInvoiceItems] ADD [LineUnitPrice] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN
    ALTER TABLE [SalesInvoiceItems] ADD [ProductCurrencyCode] nvarchar(3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN
    ALTER TABLE [SalesInvoiceItems] ADD [ProductPrice] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN
    ALTER TABLE [PurchaseInvoices] ADD [ExchangeRateIsManual] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN
    ALTER TABLE [PurchaseInvoiceItems] ADD [ExchangeRate] decimal(18,6) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN
    ALTER TABLE [PurchaseInvoiceItems] ADD [LineCurrencyCode] nvarchar(3) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN
    ALTER TABLE [PurchaseInvoiceItems] ADD [LineTotal] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN
    ALTER TABLE [PurchaseInvoiceItems] ADD [LineUnitPrice] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN
    ALTER TABLE [PurchaseInvoiceItems] ADD [ProductCurrencyCode] nvarchar(3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN
    ALTER TABLE [PurchaseInvoiceItems] ADD [ProductPrice] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN

    EXEC(N'
    UPDATE item
    SET item.LineCurrencyCode = UPPER(LTRIM(RTRIM(currency.CurrencyCode))),
        item.LineUnitPrice = item.UnitPrice,
        item.LineTotal = item.TotalPrice,
        item.ExchangeRate = invoice.ExchangeRate
    FROM SalesInvoiceItems AS item
    INNER JOIN SalesInvoices AS invoice ON invoice.SalesInvoiceId = item.SalesInvoiceId
    INNER JOIN Currencies AS currency ON currency.CurrencyId = invoice.CurrencyId
    WHERE item.LineCurrencyCode = N'''';
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN

    EXEC(N'
    UPDATE item
    SET item.LineCurrencyCode = UPPER(LTRIM(RTRIM(currency.CurrencyCode))),
        item.LineUnitPrice = item.UnitPrice,
        item.LineTotal = item.TotalPrice,
        item.ExchangeRate = invoice.ExchangeRate
    FROM PurchaseInvoiceItems AS item
    INNER JOIN PurchaseInvoices AS invoice ON invoice.PurchaseInvoiceId = item.PurchaseInvoiceId
    INNER JOIN Currencies AS currency ON currency.CurrencyId = invoice.CurrencyId
    WHERE item.LineCurrencyCode = N'''';
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172545_InvoiceLineCurrencies'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202172545_InvoiceLineCurrencies', N'10.0.14');
END;

COMMIT;
GO

