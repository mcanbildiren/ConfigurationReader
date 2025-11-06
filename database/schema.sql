IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'ConfigurationDB')
BEGIN
    CREATE DATABASE ConfigurationDB;
END
GO

USE ConfigurationDB;
GO

IF OBJECT_ID('dbo.ConfigurationItems', 'U') IS NOT NULL
    DROP TABLE dbo.ConfigurationItems;
GO

CREATE TABLE dbo.ConfigurationItems
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ApplicationName NVARCHAR(100) NOT NULL,
    Name NVARCHAR(200) NOT NULL,
    Value NVARCHAR(MAX) NOT NULL,
    Type NVARCHAR(50) NOT NULL CHECK (Type IN ('string', 'int', 'double', 'boolean')),
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    
    CONSTRAINT UQ_ApplicationName_Name UNIQUE (ApplicationName, Name)
);
GO

CREATE NONCLUSTERED INDEX IX_ApplicationName 
ON dbo.ConfigurationItems (ApplicationName)
INCLUDE (Name, Value, Type, IsActive, UpdatedAt);
GO

CREATE NONCLUSTERED INDEX IX_IsActive 
ON dbo.ConfigurationItems (IsActive)
INCLUDE (ApplicationName, Name, Value, Type);
GO

INSERT INTO dbo.ConfigurationItems (ApplicationName, Name, Value, Type, IsActive)
VALUES 
    ('SERVICE-A', 'SiteName', 'test.com.tr', 'string', 1),
    ('SERVICE-A', 'MaxConnections', '100', 'int', 1),
    ('SERVICE-A', 'Timeout', '30.5', 'double', 1),
    ('SERVICE-A', 'IsFeatureEnabled', 'true', 'boolean', 1),
    ('SERVICE-A', 'CacheExpiration', '3600', 'int', 1),
    ('SERVICE-A', 'ApiKey', 'abc123xyz', 'string', 1),
    ('SERVICE-A', 'RetryCount', '3', 'int', 1),
    ('SERVICE-A', 'EnableLogging', 'true', 'boolean', 1),
    ('SERVICE-A', 'OldSetting', 'deprecated', 'string', 0), -- Inactive
    
    ('SERVICE-B', 'DatabaseTimeout', '60.0', 'double', 1),
    ('SERVICE-B', 'MaxThreads', '50', 'int', 1),
    ('SERVICE-B', 'ServiceUrl', 'https://api.example.com', 'string', 1),
    ('SERVICE-B', 'EnableDebug', 'false', 'boolean', 1),
    
    ('WEB-API', 'Port', '8080', 'int', 1),
    ('WEB-API', 'AllowCors', 'true', 'boolean', 1),
    ('WEB-API', 'RateLimitPerMinute', '1000', 'int', 1);
GO

CREATE OR ALTER PROCEDURE dbo.GetActiveConfigurations
    @ApplicationName NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        Id,
        ApplicationName,
        Name,
        Value,
        Type,
        IsActive,
        CreatedAt,
        UpdatedAt
    FROM dbo.ConfigurationItems
    WHERE ApplicationName = @ApplicationName
      AND IsActive = 1
    ORDER BY Name;
END
GO

CREATE OR ALTER PROCEDURE dbo.GetChangedConfigurations
    @ApplicationName NVARCHAR(100),
    @After DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        Id,
        ApplicationName,
        Name,
        Value,
        Type,
        IsActive,
        CreatedAt,
        UpdatedAt
    FROM dbo.ConfigurationItems
    WHERE ApplicationName = @ApplicationName
      AND IsActive = 1
      AND UpdatedAt > @After
    ORDER BY UpdatedAt DESC;
END
GO

PRINT 'Database schema created successfully!';
PRINT 'Sample data inserted for SERVICE-A, SERVICE-B, and WEB-API.';
GO