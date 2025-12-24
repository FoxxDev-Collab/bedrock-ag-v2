-- Migration: 000_CreateMigrationTracking
-- Description: Creates the table to track applied SQL migrations
-- Author: System
-- Date: 2025-01-21

-- Create migration tracking table if it doesn't exist
CREATE TABLE IF NOT EXISTS __SqlMigrations (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    MigrationNumber VARCHAR(10) NOT NULL UNIQUE,
    MigrationName VARCHAR(200) NOT NULL,
    AppliedDate DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    AppliedBy VARCHAR(100) NOT NULL,
    ExecutionTimeMs INTEGER,
    ScriptHash VARCHAR(64),
    Notes TEXT
);

-- Create index for quick lookups
CREATE INDEX IF NOT EXISTS IX_SqlMigrations_MigrationNumber
    ON __SqlMigrations(MigrationNumber);
CREATE INDEX IF NOT EXISTS IX_SqlMigrations_AppliedDate
    ON __SqlMigrations(AppliedDate);
