-- Migration: 003_AddMissingPrimaryKeys
-- Description: Placeholder migration for SQL Server
-- Author: System
-- Date: 2025-01-21
-- Provider: SQL Server
-- Note: This migration is a no-op for SQL Server because PRIMARY KEY constraints
--       are already defined inline with table creation in 001_InitialSchema.sql
--       (SQLite required UNIQUE indexes as a workaround since it can't add PK via ALTER TABLE)

-- This empty migration ensures migration number consistency between SQLite and SQL Server
-- No action needed - all primary keys are already defined in 001_InitialSchema.sql
PRINT 'Migration 003_AddMissingPrimaryKeys: No action needed for SQL Server (PKs already defined)';
GO
