-- Migration: 007_AddPerformanceIndexes
-- Description: Adds composite indexes to improve query performance for common access patterns
-- Date: 2025-12-17

-- UserTeamMemberships - For team membership lookups
CREATE INDEX IF NOT EXISTS IX_UserTeamMemberships_UserId_IsActive ON UserTeamMemberships (UserId, IsActive);

-- AssetFindings - For compliance dashboard queries
CREATE INDEX IF NOT EXISTS IX_AssetFindings_AssetId_Result ON AssetFindings (AssetId, Result);
CREATE INDEX IF NOT EXISTS IX_AssetFindings_Result_Severity ON AssetFindings (Result, Severity);

-- ControlStatuses - For NIST compliance dashboard
CREATE INDEX IF NOT EXISTS IX_ControlStatuses_SiteId_Status ON ControlStatuses (SiteId, Status);

-- WorkItems - For task board filtering
CREATE INDEX IF NOT EXISTS IX_WorkItems_Status_Priority_IsArchived ON WorkItems (Status, Priority, IsArchived);
CREATE INDEX IF NOT EXISTS IX_WorkItems_AssignedToUserId_Status ON WorkItems (AssignedToUserId, Status, IsArchived);

-- POAMs - For dashboard and filtering
CREATE INDEX IF NOT EXISTS IX_POAMs_Status_RiskLevel ON POAMs (Status, RiskLevel);
CREATE INDEX IF NOT EXISTS IX_POAMs_SiteId_Status ON POAMs (SiteId, Status);
CREATE INDEX IF NOT EXISTS IX_POAMs_AssignedToUserId_Status ON POAMs (AssignedToUserId, Status);

-- STPTestCases - For STP execution queries
CREATE INDEX IF NOT EXISTS IX_STPTestCases_FindingId ON STPTestCases (FindingId);

-- CalendarEvents - For calendar view queries
CREATE INDEX IF NOT EXISTS IX_CalendarEvents_StartDate_EndDate_IsDeleted ON CalendarEvents (StartDate, EndDate, IsDeleted);

-- STIGLibrary - For vulnerability lookups
CREATE INDEX IF NOT EXISTS IX_STIGLibrary_VulnId_BenchmarkId ON STIGLibrary (VulnId, BenchmarkId);
