-- Migration: 000_CreateMigrationTracking
-- Description: Creates the table to track applied SQL migrations
-- Author: System
-- Date: 2025-01-21
-- Provider: SQL Server

-- Create migration tracking table if it doesn't exist
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = '__SqlMigrations')
BEGIN
    CREATE TABLE __SqlMigrations (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        MigrationNumber NVARCHAR(10) NOT NULL UNIQUE,
        MigrationName NVARCHAR(200) NOT NULL,
        AppliedDate DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
        AppliedBy NVARCHAR(100) NOT NULL,
        ExecutionTimeMs INT,
        ScriptHash NVARCHAR(64),
        Notes NVARCHAR(MAX)
    );
END
GO

-- Create index for quick lookups
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_SqlMigrations_MigrationNumber')
    CREATE INDEX IX_SqlMigrations_MigrationNumber ON __SqlMigrations(MigrationNumber);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_SqlMigrations_AppliedDate')
    CREATE INDEX IX_SqlMigrations_AppliedDate ON __SqlMigrations(AppliedDate);
GO
