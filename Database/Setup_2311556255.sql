-- Én Bubble Tea. Kết nối SQL Server trên localhost với Windows Authentication.
-- Chạy toàn bộ tệp. Các bảng rot được tạo một lần và giữ nguyên khi chạy lại.
USE [master];
GO

IF DB_ID(N'2311556255') IS NULL
    EXEC(N'CREATE DATABASE [2311556255]');
GO

IF DB_ID(N'2311556255') IS NULL
    THROW 51001, N'Không thể tạo database 2311556255.', 1;
GO

USE [2311556255];
GO

SET XACT_ABORT ON;
SET NOCOUNT ON;

IF DB_NAME() <> N'2311556255'
    THROW 51002, N'Chỉ cài đặt trong database 2311556255.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @ExistingTables INT = (
        SELECT COUNT(*)
        FROM sys.tables AS t
        JOIN sys.schemas AS s ON s.schema_id = t.schema_id
        WHERE s.name = N'rot'
            AND t.name IN (N'DrinkGroups', N'Drinks', N'Accounts', N'Receipts', N'ReceiptLines')
    );

    IF @ExistingTables = 5
    BEGIN
        COMMIT TRANSACTION;
        PRINT N'Các bảng Én Bubble Tea đã tồn tại. Giữ nguyên dữ liệu.';
        RETURN;
    END;

    IF @ExistingTables <> 0
        THROW 51003, N'Phát hiện lược đồ rot chưa đầy đủ. Kiểm tra trước khi cài lại.', 1;

    IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0)
        THROW 51004, N'Database đã có bảng khác. Dừng để kiểm tra trước khi cài.', 1;

    IF SCHEMA_ID(N'rot') IS NULL
        EXEC(N'CREATE SCHEMA [rot] AUTHORIZATION [dbo]');

    CREATE TABLE rot.DrinkGroups (
        Id INT NOT NULL CONSTRAINT PK_RotDrinkGroups PRIMARY KEY,
        Name NVARCHAR(80) NOT NULL CONSTRAINT UQ_RotDrinkGroups_Name UNIQUE
    );

    CREATE TABLE rot.Drinks (
        Id INT NOT NULL CONSTRAINT PK_RotDrinks PRIMARY KEY,
        GroupId INT NOT NULL,
        Name NVARCHAR(120) NOT NULL,
        Description NVARCHAR(600) NOT NULL,
        UnitPrice DECIMAL(18,2) NOT NULL CONSTRAINT CK_RotDrinks_UnitPrice CHECK (UnitPrice >= 0),
        ImagePath NVARCHAR(180) NOT NULL,
        IsActive BIT NOT NULL,
        IsFeatured BIT NOT NULL,
        CONSTRAINT FK_RotDrinks_Group FOREIGN KEY (GroupId) REFERENCES rot.DrinkGroups(Id)
    );

    CREATE TABLE rot.Accounts (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RotAccounts PRIMARY KEY,
        DisplayName NVARCHAR(100) NOT NULL,
        Email NVARCHAR(160) NOT NULL CONSTRAINT UQ_RotAccounts_Email UNIQUE,
        PasswordSalt BINARY(16) NOT NULL,
        PasswordHash BINARY(32) NOT NULL
    );

    CREATE TABLE rot.Receipts (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RotReceipts PRIMARY KEY,
        AccountId INT NOT NULL,
        BuyerName NVARCHAR(100) NOT NULL,
        PlacedUtc DATETIME2(0) NOT NULL,
        Total DECIMAL(18,2) NOT NULL CONSTRAINT CK_RotReceipts_Total CHECK (Total >= 0),
        RequestKey UNIQUEIDENTIFIER NOT NULL,
        CONSTRAINT UQ_RotReceipts_Account_Request UNIQUE (AccountId, RequestKey),
        CONSTRAINT FK_RotReceipts_Account FOREIGN KEY (AccountId) REFERENCES rot.Accounts(Id)
    );

    CREATE TABLE rot.ReceiptLines (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RotReceiptLines PRIMARY KEY,
        ReceiptId INT NOT NULL,
        DrinkId INT NOT NULL,
        DrinkName NVARCHAR(120) NOT NULL,
        UnitPrice DECIMAL(18,2) NOT NULL CONSTRAINT CK_RotReceiptLines_UnitPrice CHECK (UnitPrice >= 0),
        Quantity INT NOT NULL CONSTRAINT CK_RotReceiptLines_Quantity CHECK (Quantity BETWEEN 1 AND 20),
        CONSTRAINT UQ_RotReceiptLines_Receipt_Drink UNIQUE (ReceiptId, DrinkId),
        CONSTRAINT FK_RotReceiptLines_Receipt FOREIGN KEY (ReceiptId) REFERENCES rot.Receipts(Id),
        CONSTRAINT FK_RotReceiptLines_Drink FOREIGN KEY (DrinkId) REFERENCES rot.Drinks(Id)
    );

    CREATE INDEX IX_RotDrinks_Group_Active ON rot.Drinks (GroupId, IsActive);
    CREATE INDEX IX_RotReceipts_Account_Placed ON rot.Receipts (AccountId, PlacedUtc DESC, Id DESC);

    INSERT INTO rot.DrinkGroups (Id, Name) VALUES
        (1, N'Trà sữa nguyên lá'),
        (2, N'Vị béo'),
        (3, N'Trà trái cây');

    INSERT INTO rot.Drinks
        (Id, GroupId, Name, Description, UnitPrice, ImagePath, IsActive, IsFeatured)
    VALUES
        (1, 1, N'Hồng trà sữa kem muối',
            N'Hồng trà thơm dịu, quyện cùng sữa và lớp kem muối mềm. Vị mặn nhẹ ở đầu lưỡi, hậu trà thoảng mật.',
            39000, N'~/Content/img/milk-tea.jpg', 1, 1),
        (2, 1, N'Ô long sữa nướng',
            N'Ô long rang pha cùng sữa, có hương caramel nhẹ và hậu vị trà rõ. Uống lạnh để vị sữa dịu dần theo đá.',
            46000, N'~/Content/img/black-sugar.jpg', 1, 0),
        (3, 1, N'Trà sữa nhài trân châu trắng',
            N'Trà nhài thơm hoa, ít ngọt, đi cùng trân châu trắng giòn nhẹ. Hợp khi muốn một ly trà sữa thanh vị.',
            42000, N'~/Content/img/jasmine.jpg', 1, 0),
        (4, 1, N'Trà sữa sen rang',
            N'Trà sen pha với sữa tươi, có hậu thơm của hạt sen rang. Vị trà nhẹ và ngậy vừa.',
            44000, N'~/Content/img/milk-tea.jpg', 1, 0),
        (5, 2, N'Matcha kem vani',
            N'Matcha có vị đắng nhẹ, thêm sữa mát và một lớp kem vani để cân bằng vị trà.',
            53000, N'~/Content/img/matcha.jpg', 1, 1),
        (6, 2, N'Sữa tươi trân châu mật mía',
            N'Sữa tươi lạnh với trân châu đen và mật mía thơm. Khuấy đều để mật tan cùng sữa.',
            48000, N'~/Content/img/black-sugar.jpg', 1, 0),
        (7, 2, N'Khoai môn sữa dừa',
            N'Khoai môn béo nhẹ pha với sữa dừa, thêm trân châu cho kết cấu dẻo. Hậu vị thơm dừa.',
            49000, N'~/Content/img/taro.jpg', 1, 0),
        (8, 2, N'Cacao sữa yến mạch',
            N'Cacao hơi đắng phối sữa yến mạch. Vị socola rõ, độ ngọt vừa.',
            52000, N'~/Content/img/cocoa.jpg', 1, 0),
        (9, 3, N'Trà đen mơ vàng',
            N'Trà đen pha với mơ vàng chua dịu. Hợp khi muốn vị trà rõ mà vẫn nhẹ và mát.',
            43000, N'~/Content/img/fruit.jpg', 1, 1),
        (10, 3, N'Trà vải hồng',
            N'Trà thanh với vải ngọt và chút si-rô hồng. Hương trái cây nhẹ, dễ uống lạnh.',
            45000, N'~/Content/img/strawberry.jpg', 1, 0),
        (11, 3, N'Hồng trà cam thanh yên',
            N'Hồng trà pha cam và thanh yên, có vị chua vừa và thơm tinh dầu vỏ cam.',
            46000, N'~/Content/img/fruit.jpg', 1, 0),
        (12, 3, N'Ô long dứa mật ong',
            N'Ô long dịu với dứa chín và mật ong. Vị trái cây sáng, hậu trà thơm.',
            47000, N'~/Content/img/fruit.jpg', 1, 0);

    INSERT INTO rot.Accounts (DisplayName, Email, PasswordSalt, PasswordHash)
    VALUES (
        N'Khách dùng thử',
        N'demo@enbubbletea.test',
        0x3a91ed42572e0cb0fb9fdccc250a1ff3,
        0x7de1f47bf25572ab560092b15d1cb383918f73dd5b4d935963cdab6269549178
    );

    COMMIT TRANSACTION;
    PRINT N'Đã tạo 5 bảng của Én Bubble Tea và 12 món mẫu trong database 2311556255.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
