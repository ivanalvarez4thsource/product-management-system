IF DB_ID(N'ProductManagement') IS NULL
BEGIN
    CREATE DATABASE ProductManagement;
END;
GO

USE ProductManagement;
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        Id uniqueidentifier NOT NULL
            CONSTRAINT PK_Users PRIMARY KEY,
        Name nvarchar(200) NOT NULL
            CONSTRAINT CK_Users_Name_NotEmpty CHECK (LEN(LTRIM(RTRIM(Name))) > 0),
        Email nvarchar(320) NOT NULL
            CONSTRAINT CK_Users_Email_NotEmpty CHECK (LEN(LTRIM(RTRIM(Email))) > 0),
        PasswordHash nvarchar(512) NOT NULL
            CONSTRAINT CK_Users_PasswordHash_NotEmpty CHECK (LEN(PasswordHash) > 0),
        CreatedAt datetime2(7) NOT NULL
            CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME())
    );
END;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Users')
      AND name = N'UX_Users_Email'
)
BEGIN
    CREATE UNIQUE INDEX UX_Users_Email
        ON dbo.Users(Email);
END;
GO

IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Products
    (
        Id uniqueidentifier NOT NULL
            CONSTRAINT PK_Products PRIMARY KEY,
        Name nvarchar(200) NOT NULL
            CONSTRAINT CK_Products_Name_NotEmpty CHECK (LEN(LTRIM(RTRIM(Name))) > 0),
        Description nvarchar(2000) NULL,
        Price decimal(18,2) NOT NULL
            CONSTRAINT CK_Products_Price_NonNegative CHECK (Price >= 0),
        Stock int NOT NULL
            CONSTRAINT CK_Products_Stock_NonNegative CHECK (Stock >= 0),
        CreatedAt datetime2(7) NOT NULL
            CONSTRAINT DF_Products_CreatedAt DEFAULT (SYSUTCDATETIME())
    );
END;
GO
