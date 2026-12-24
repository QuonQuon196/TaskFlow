/* TaskFlow - SQL Server 2019+
   Chạy:  sqlcmd -S localhost -E -C -f 65001 -i database/init.sql
   (hoặc mở bằng SSMS rồi nhấn F5). Chạy lại nhiều lần không mất dữ liệu. */
IF DB_ID(N'TaskFlowDb') IS NULL
    CREATE DATABASE TaskFlowDb;
GO
USE TaskFlowDb;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
CREATE TABLE dbo.Users (
    Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    FullName     NVARCHAR(100)     NOT NULL,
    Email        NVARCHAR(256)     NOT NULL CONSTRAINT UQ_Users_Email UNIQUE,
    PasswordHash VARCHAR(100)      NOT NULL,
    CreatedAt    DATETIME2(0)      NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME()
);
GO

IF OBJECT_ID(N'dbo.Tasks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Tasks (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tasks PRIMARY KEY,
        UserId      INT               NOT NULL,
        Title       NVARCHAR(200)     NOT NULL,
        Description NVARCHAR(1000)    NULL,
        Status      VARCHAR(20)       NOT NULL CONSTRAINT DF_Tasks_Status   DEFAULT 'Todo',
        Priority    VARCHAR(10)       NOT NULL CONSTRAINT DF_Tasks_Priority DEFAULT 'Medium',
        DueDate     DATE              NULL,
        CompletedAt DATETIME2(0)      NULL,
        CreatedAt   DATETIME2(0)      NOT NULL CONSTRAINT DF_Tasks_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedAt   DATETIME2(0)      NOT NULL CONSTRAINT DF_Tasks_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_Tasks_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE,
        CONSTRAINT CK_Tasks_Status   CHECK (Status IN ('Todo','InProgress','Done')),
        CONSTRAINT CK_Tasks_Priority CHECK (Priority IN ('Low','Medium','High'))
    );
    CREATE INDEX IX_Tasks_User_Status_DueDate ON dbo.Tasks (UserId, Status, DueDate);
END
GO

IF OBJECT_ID(N'dbo.Transactions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Transactions (
        Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Transactions PRIMARY KEY,
        UserId          INT               NOT NULL,
        Type            VARCHAR(10)       NOT NULL,
        Category        VARCHAR(30)       NOT NULL,
        Amount          DECIMAL(18,2)     NOT NULL,
        Note            NVARCHAR(500)     NULL,
        TransactionDate DATE              NOT NULL,
        CreatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_Tx_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_Tx_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_Transactions_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE,
        CONSTRAINT CK_Tx_Amount CHECK (Amount > 0),
        CONSTRAINT CK_Tx_TypeCategory CHECK (
            (Type = 'Income'  AND Category IN ('Salary','PartTime','Allowance','OtherIncome')) OR
            (Type = 'Expense' AND Category IN ('Food','Transport','Study','Housing',
                                               'Entertainment','Shopping','Health','OtherExpense')))
    );
    CREATE INDEX IX_Transactions_User_Date ON dbo.Transactions (UserId, TransactionDate DESC)
        INCLUDE (Type, Category, Amount);
END
GO

/* ===== DỮ LIỆU MẪU: demo@example.com / Demo@123456 =====
   Ngày được tính theo ngày chạy script nên Dashboard luôn có số liệu. */
SET XACT_ABORT ON;
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email = N'demo@example.com')
BEGIN
    BEGIN TRANSACTION;

    DECLARE @today      DATE = CAST(DATEADD(HOUR, 7, SYSUTCDATETIME()) AS DATE); -- giờ Việt Nam
    DECLARE @monthStart DATE = DATEFROMPARTS(YEAR(@today), MONTH(@today), 1);
    DECLARE @prevStart  DATE = DATEADD(MONTH, -1, @monthStart);

    INSERT INTO dbo.Users (FullName, Email, PasswordHash)
    VALUES (N'Người dùng Demo', N'demo@example.com',
            '$2b$11$HXP7GO602Z6ZlRd8J9P.ROHZe7Koi0ZZcyWdUIRSjA2FJD13iDN4e');
    DECLARE @uid INT = SCOPE_IDENTITY();

    INSERT INTO dbo.Tasks (UserId, Title, Description, Status, Priority, DueDate, CompletedAt)
    SELECT @uid, v.Title, v.Descr, v.Status, v.Priority,
           DATEADD(DAY, v.DueIn, @today),
           CASE WHEN v.Status = 'Done' THEN SYSUTCDATETIME() END
    FROM (VALUES
        (N'Viết CV thực tập',            N'Bản 1 trang, có link GitHub', 'Done',       'High',   -3),
        (N'Ôn lại SQL JOIN',             NULL,                           'Done',       'Medium', -2),
        (N'Đóng tiền internet',          NULL,                           'Done',       'Low',    -1),
        (N'Nộp báo cáo môn học',         N'Gửi qua email giảng viên',    'InProgress', 'High',   -1),
        (N'Luyện 2 bài thuật toán',      NULL,                           'Todo',       'Medium', -2),
        (N'Hoàn thiện dự án TaskFlow',   N'Viết README, chụp màn hình',  'InProgress', 'High',    5),
        (N'Chuẩn bị câu hỏi phỏng vấn',  NULL,                           'Todo',       'Medium',  3),
        (N'Dọn lại thư mục tài liệu',    NULL,                           'Todo',       'Low',    10)
    ) AS v(Title, Descr, Status, Priority, DueIn);

    -- Tháng này (ngày bị chặn ở mùng 1 nếu đang đầu tháng)
    INSERT INTO dbo.Transactions (UserId, Type, Category, Amount, Note, TransactionDate)
    SELECT @uid, v.Type, v.Category, v.Amount, v.Note,
           CASE WHEN DATEADD(DAY, -v.DaysAgo, @today) < @monthStart THEN @monthStart
                ELSE DATEADD(DAY, -v.DaysAgo, @today) END
    FROM (VALUES
        ('Income',  'Salary',        6000000, N'Lương thực tập',   20),
        ('Income',  'PartTime',      1500000, N'Dạy kèm',          10),
        ('Expense', 'Housing',       1800000, N'Tiền phòng',       18),
        ('Expense', 'Food',           320000, N'Đi chợ',            8),
        ('Expense', 'Food',            65000, N'Ăn trưa',           1),
        ('Expense', 'Food',            45000, N'Cà phê',            0),
        ('Expense', 'Transport',       80000, N'Đổ xăng',           6),
        ('Expense', 'Transport',       30000, N'Gửi xe',            2),
        ('Expense', 'Study',          450000, N'Sách lập trình',   12),
        ('Expense', 'Study',          199000, N'Khóa học online',   5),
        ('Expense', 'Entertainment',  120000, N'Xem phim',          4),
        ('Expense', 'Shopping',       350000, N'Áo sơ mi',          3)
    ) AS v(Type, Category, Amount, Note, DaysAgo);

    -- Tháng trước
    INSERT INTO dbo.Transactions (UserId, Type, Category, Amount, Note, TransactionDate)
    SELECT @uid, v.Type, v.Category, v.Amount, v.Note, DATEADD(DAY, v.DayIndex, @prevStart)
    FROM (VALUES
        ('Income',  'Salary',    6000000, N'Lương thực tập',  4),
        ('Expense', 'Housing',   1800000, N'Tiền phòng',      5),
        ('Expense', 'Food',       900000, N'Ăn uống',        12),
        ('Expense', 'Transport',  250000, N'Xăng xe',        15),
        ('Expense', 'Health',     300000, N'Khám răng',      20)
    ) AS v(Type, Category, Amount, Note, DayIndex);

    COMMIT TRANSACTION;
END
GO
