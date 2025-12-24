-- Migration: 004_AddMissingPrimaryKeys
-- Description: Adds missing PRIMARY KEY constraints to tables
-- Author: System
-- Date: 2025-01-21
-- Note: SQLite doesn't support ALTER TABLE ADD PRIMARY KEY, so we need to work around this

-- SQLite doesn't allow adding PRIMARY KEY constraints to existing tables
-- The only way is to recreate tables with PRIMARY KEY or create UNIQUE indexes
-- Since the tables were just created and should be empty, we can safely recreate them

-- For tables that should have PRIMARY KEY on Id column, we create UNIQUE indexes instead
-- This allows foreign keys to work properly

-- Disable foreign keys temporarily
PRAGMA foreign_keys = OFF;

-- Core Identity Tables
CREATE UNIQUE INDEX IF NOT EXISTS PK_ApplicationVersions ON ApplicationVersions(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_AspNetRoles ON AspNetRoles(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_AspNetUsers ON AspNetUsers(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_AspNetRoleClaims ON AspNetRoleClaims(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_AspNetUserClaims ON AspNetUserClaims(Id);

-- Application Tables
CREATE UNIQUE INDEX IF NOT EXISTS PK_AuditEvents ON AuditEvents(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_Benchmarks ON Benchmarks(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_CalendarEvents ON CalendarEvents(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_CalendarEventAttendees ON CalendarEventAttendees(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_CCIControls ON CCIControls(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_CCIReferences ON CCIReferences(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_CMControlTests ON CMControlTests(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_CMScanResults ON CMScanResults(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_CMScanTargets ON CMScanTargets(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_CMScanTasks ON CMScanTasks(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_CMStrategies ON CMStrategies(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_CMStrategyAssignments ON CMStrategyAssignments(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_CMStrategyControls ON CMStrategyControls(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_Documents ON Documents(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_DocumentFolders ON DocumentFolders(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_EvidenceFiles ON EvidenceFiles(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_Findings ON Findings(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_FindingEvidences ON FindingEvidences(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_Milestones ON Milestones(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_NISTControls ON NISTControls(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_PasswordHistories ON PasswordHistories(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_POAMEvidences ON POAMEvidences(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_POAMs ON POAMs(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_Reports ON Reports(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_ReportSchedules ON ReportSchedules(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_STEPItems ON STEPItems(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_STPs ON STPs(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_STPEvidences ON STPEvidences(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_STPTestCaseEvidences ON STPTestCaseEvidences(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_STPTestCases ON STPTestCases(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_TaskBoardItems ON TaskBoardItems(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_TeamChannels ON TeamChannels(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_TeamMessages ON TeamMessages(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_Teams ON Teams(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_UserTeamMemberships ON UserTeamMemberships(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_Vulnerabilities ON Vulnerabilities(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_WorkItemAttachments ON WorkItemAttachments(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_WorkItemComments ON WorkItemComments(Id);
CREATE UNIQUE INDEX IF NOT EXISTS PK_WorkItems ON WorkItems(Id);

-- Re-enable foreign keys
PRAGMA foreign_keys = ON;
