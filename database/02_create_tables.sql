USE [PCCare];
GO

IF OBJECT_ID(N'dbo.Issues', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Issues (
        Id int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Issues PRIMARY KEY,
        Title nvarchar(160) NOT NULL CONSTRAINT CK_Issues_Title CHECK (LEN(Title) > 0),
        Category nvarchar(30) NOT NULL,
        OccurredAt datetime2(0) NOT NULL,
        Symptoms nvarchar(4000) NOT NULL,
        RelatedEvent nvarchar(4000) NOT NULL,
        SuspectedCause nvarchar(4000) NOT NULL,
        Resolution nvarchar(4000) NOT NULL,
        Status nvarchar(20) NOT NULL CONSTRAINT CK_Issues_Status
            CHECK (Status IN (N'접수', N'처리 중', N'해결')),
        ResolvedAt datetime2(0) NULL,
        CreatedAt datetime2(0) NOT NULL CONSTRAINT DF_Issues_CreatedAt DEFAULT (SYSDATETIME()),
        UpdatedAt datetime2(0) NOT NULL CONSTRAINT DF_Issues_UpdatedAt DEFAULT (SYSDATETIME()),
        RowVersion rowversion NOT NULL,
        CONSTRAINT CK_Issues_ResolvedAt CHECK (
            (Status = N'해결' AND ResolvedAt IS NOT NULL AND ResolvedAt >= OccurredAt)
            OR (Status <> N'해결' AND ResolvedAt IS NULL)
        )
    );
END;
GO
