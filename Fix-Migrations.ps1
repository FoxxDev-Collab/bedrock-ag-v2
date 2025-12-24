# Fix Database Migrations Script
Write-Host "Fixing database migrations..." -ForegroundColor Cyan

$connectionString = "Data Source=bedrock.db;Password=DevEncryptionKey2025!"

# Load the SQLite assembly from the project's bin folder
Add-Type -Path ".\bin\Debug\net8.0\Microsoft.Data.Sqlite.dll"

try {
    $connection = New-Object Microsoft.Data.Sqlite.SqliteConnection($connectionString)
    $connection.Open()

    $transaction = $connection.BeginTransaction()

    try {
        # 1. Mark InitialConsolidated as applied
        $cmd = $connection.CreateCommand()
        $cmd.Transaction = $transaction
        $cmd.CommandText = "INSERT OR IGNORE INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES ('20251115152241_InitialConsolidated', '8.0.0');"
        $cmd.ExecuteNonQuery() | Out-Null
        Write-Host "[OK] Marked InitialConsolidated migration as applied" -ForegroundColor Green

        # 2. Create Reports table
        $cmd = $connection.CreateCommand()
        $cmd.Transaction = $transaction
        $cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Reports (
    Id INTEGER NOT NULL CONSTRAINT PK_Reports PRIMARY KEY AUTOINCREMENT,
    ReportName TEXT NOT NULL,
    Description TEXT NULL,
    ReportType INTEGER NOT NULL,
    ReportCategory TEXT NOT NULL,
    ReportDefinition TEXT NULL,
    IsScheduled INTEGER NOT NULL,
    ScheduleFrequency TEXT NULL,
    NextRunDate TEXT NULL,
    LastRunDate TEXT NULL,
    OutputFormat TEXT NOT NULL,
    AutoSave INTEGER NOT NULL,
    AccessLevel TEXT NOT NULL,
    IsPublic INTEGER NOT NULL,
    CreatedDate TEXT NOT NULL,
    CreatedBy TEXT NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy TEXT NOT NULL,
    IsDeleted INTEGER NOT NULL,
    DeletedDate TEXT NULL,
    DeletedBy TEXT NULL
);
"@
        $cmd.ExecuteNonQuery() | Out-Null
        Write-Host "[OK] Created Reports table" -ForegroundColor Green

        # 3. Create GeneratedReports table
        $cmd = $connection.CreateCommand()
        $cmd.Transaction = $transaction
        $cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS GeneratedReports (
    Id INTEGER NOT NULL CONSTRAINT PK_GeneratedReports PRIMARY KEY AUTOINCREMENT,
    ReportId INTEGER NOT NULL,
    EvidenceFileId INTEGER NOT NULL,
    GeneratedDate TEXT NOT NULL,
    GeneratedBy TEXT NOT NULL,
    Status TEXT NOT NULL,
    ErrorMessage TEXT NULL,
    Parameters TEXT NULL,
    CONSTRAINT FK_GeneratedReports_Reports_ReportId FOREIGN KEY (ReportId) REFERENCES Reports (Id) ON DELETE CASCADE,
    CONSTRAINT FK_GeneratedReports_EvidenceFiles_EvidenceFileId FOREIGN KEY (EvidenceFileId) REFERENCES EvidenceFiles (Id) ON DELETE RESTRICT
);
"@
        $cmd.ExecuteNonQuery() | Out-Null
        Write-Host "[OK] Created GeneratedReports table" -ForegroundColor Green

        # 4. Create indexes
        $cmd = $connection.CreateCommand()
        $cmd.Transaction = $transaction
        $cmd.CommandText = @"
CREATE INDEX IF NOT EXISTS IX_Reports_ReportName ON Reports (ReportName);
CREATE INDEX IF NOT EXISTS IX_Reports_ReportType ON Reports (ReportType);
CREATE INDEX IF NOT EXISTS IX_Reports_ReportCategory ON Reports (ReportCategory);
CREATE INDEX IF NOT EXISTS IX_Reports_IsDeleted ON Reports (IsDeleted);
CREATE INDEX IF NOT EXISTS IX_GeneratedReports_ReportId ON GeneratedReports (ReportId);
CREATE INDEX IF NOT EXISTS IX_GeneratedReports_EvidenceFileId ON GeneratedReports (EvidenceFileId);
CREATE INDEX IF NOT EXISTS IX_GeneratedReports_GeneratedDate ON GeneratedReports (GeneratedDate);
"@
        $cmd.ExecuteNonQuery() | Out-Null
        Write-Host "[OK] Created indexes" -ForegroundColor Green

        # 5. Mark AddReportCenter as applied
        $cmd = $connection.CreateCommand()
        $cmd.Transaction = $transaction
        $cmd.CommandText = "INSERT OR IGNORE INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES ('20251116003700_AddReportCenter', '8.0.0');"
        $cmd.ExecuteNonQuery() | Out-Null
        Write-Host "[OK] Marked AddReportCenter migration as applied" -ForegroundColor Green

        $transaction.Commit()
        Write-Host ""
        Write-Host "SUCCESS: Migration fix completed!" -ForegroundColor Green
        Write-Host "You can now run the application." -ForegroundColor Cyan
    }
    catch {
        $transaction.Rollback()
        throw
    }
    finally {
        $connection.Close()
    }
}
catch {
    Write-Host ""
    Write-Host "ERROR: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host $_.Exception.StackTrace -ForegroundColor Red
    exit 1
}
