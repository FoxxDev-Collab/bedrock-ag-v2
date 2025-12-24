-- Migration: 007_AddPerformanceIndexes
-- Description: Adds composite indexes to improve query performance for common access patterns
-- Date: 2025-12-17

-- ==============================================
-- UserTeamMemberships - For team membership lookups
-- ==============================================
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_UserTeamMemberships_UserId_IsActive' AND object_id = OBJECT_ID('UserTeamMemberships'))
BEGIN
    CREATE INDEX IX_UserTeamMemberships_UserId_IsActive ON UserTeamMemberships (UserId, IsActive) INCLUDE (TeamId, Role);
END
GO

-- ==============================================
-- AssetFindings - For compliance dashboard queries
-- ==============================================
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AssetFindings_AssetId_Result' AND object_id = OBJECT_ID('AssetFindings'))
BEGIN
    CREATE INDEX IX_AssetFindings_AssetId_Result ON AssetFindings (AssetId, Result) INCLUDE (Severity, CAT);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AssetFindings_Result_Severity' AND object_id = OBJECT_ID('AssetFindings'))
BEGIN
    CREATE INDEX IX_AssetFindings_Result_Severity ON AssetFindings (Result, Severity) INCLUDE (AssetId, VulnId);
END
GO

-- ==============================================
-- ControlStatuses - For NIST compliance dashboard
-- ==============================================
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ControlStatuses_SiteId_Status' AND object_id = OBJECT_ID('ControlStatuses'))
BEGIN
    CREATE INDEX IX_ControlStatuses_SiteId_Status ON ControlStatuses (SiteId, Status) INCLUDE (ControlId, IsManualOverride);
END
GO

-- ==============================================
-- WorkItems - For task board filtering
-- ==============================================
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_WorkItems_Status_Priority_IsArchived' AND object_id = OBJECT_ID('WorkItems'))
BEGIN
    CREATE INDEX IX_WorkItems_Status_Priority_IsArchived ON WorkItems (Status, Priority, IsArchived) INCLUDE (AssignedToUserId, AssignedToTeamId, DueDate);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_WorkItems_AssignedToUserId_Status' AND object_id = OBJECT_ID('WorkItems'))
BEGIN
    CREATE INDEX IX_WorkItems_AssignedToUserId_Status ON WorkItems (AssignedToUserId, Status, IsArchived) INCLUDE (Priority, DueDate, WorkItemType);
END
GO

-- ==============================================
-- POAMs - For dashboard and filtering
-- ==============================================
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_POAMs_Status_RiskLevel' AND object_id = OBJECT_ID('POAMs'))
BEGIN
    CREATE INDEX IX_POAMs_Status_RiskLevel ON POAMs (Status, RiskLevel) INCLUDE (ScheduledCompletionDate, SiteId, AssignedToUserId);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_POAMs_SiteId_Status' AND object_id = OBJECT_ID('POAMs'))
BEGIN
    CREATE INDEX IX_POAMs_SiteId_Status ON POAMs (SiteId, Status) INCLUDE (RiskLevel, ScheduledCompletionDate);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_POAMs_AssignedToUserId_Status' AND object_id = OBJECT_ID('POAMs'))
BEGIN
    CREATE INDEX IX_POAMs_AssignedToUserId_Status ON POAMs (AssignedToUserId, Status) INCLUDE (RiskLevel, ScheduledCompletionDate, SiteId);
END
GO

-- ==============================================
-- STPTestCases - For STP execution queries
-- ==============================================
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_STPTestCases_FindingId' AND object_id = OBJECT_ID('STPTestCases'))
BEGIN
    CREATE INDEX IX_STPTestCases_FindingId ON STPTestCases (FindingId) INCLUDE (STPId, TestStatus, TestResult);
END
GO

-- ==============================================
-- CalendarEvents - For calendar view queries
-- ==============================================
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CalendarEvents_StartDate_EndDate_IsDeleted' AND object_id = OBJECT_ID('CalendarEvents'))
BEGIN
    CREATE INDEX IX_CalendarEvents_StartDate_EndDate_IsDeleted ON CalendarEvents (StartDate, EndDate, IsDeleted) INCLUDE (EventType, Status, Title);
END
GO

-- ==============================================
-- STIGLibrary - For vulnerability lookups
-- ==============================================
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_STIGLibrary_VulnId_BenchmarkId' AND object_id = OBJECT_ID('STIGLibrary'))
BEGIN
    CREATE INDEX IX_STIGLibrary_VulnId_BenchmarkId ON STIGLibrary (VulnId, BenchmarkId) INCLUDE (Severity, CAT, RuleTitle);
END
GO

PRINT 'Migration 007_AddPerformanceIndexes completed successfully';
