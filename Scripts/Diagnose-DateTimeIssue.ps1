<#
.SYNOPSIS
    Diagnoses DateTime column type issues in the Bedrock AG database.

.DESCRIPTION
    This script checks if DateTime columns in the database are stored as strings,
    which causes the InvalidCastException during multi-file imports.

.PARAMETER ConnectionString
    The SQL Server connection string. If not provided, uses default localhost.

.PARAMETER DatabaseName
    The database name. Default: BedrockAG

.EXAMPLE
    .\Diagnose-DateTimeIssue.ps1

.EXAMPLE
    .\Diagnose-DateTimeIssue.ps1 -DatabaseName "BedrockAG_Test"
#>

[CmdletBinding()]
param(
    [Parameter()]
    [string]$ConnectionString,

    [Parameter()]
    [string]$DatabaseName = "BedrockAG"
)

Write-Host ""
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "  DateTime Column Type Diagnostic" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# Build connection string if not provided
if ([string]::IsNullOrEmpty($ConnectionString)) {
    $ConnectionString = "Server=localhost;Database=$DatabaseName;Trusted_Connection=True;TrustServerCertificate=True;"
}

Write-Host "Checking database: $DatabaseName" -ForegroundColor White
Write-Host ""

$query = @"
SELECT 
    t.name AS TableName,
    c.name AS ColumnName,
    ty.name AS DataType,
    c.max_length AS MaxLength,
    CASE WHEN c.is_nullable = 1 THEN 'YES' ELSE 'NO' END AS IsNullable,
    CASE 
        WHEN ty.name IN ('nvarchar', 'varchar', 'char', 'nchar') THEN 'INCORRECT - Should be datetime2'
        WHEN ty.name IN ('datetime', 'datetime2') THEN 'CORRECT'
        ELSE 'UNKNOWN'
    END AS Status
FROM sys.columns c
JOIN sys.tables t ON c.object_id = t.object_id
JOIN sys.types ty ON c.user_type_id = ty.user_type_id
WHERE t.name IN ('ScanImportHistory', 'AssetFindings', 'AssetScans')
    AND c.name IN ('ScanStartTime', 'ScanEndTime', 'FirstDetectedDate', 'LastScanDate', 'ImportDate')
ORDER BY 
    CASE 
        WHEN ty.name IN ('nvarchar', 'varchar', 'char', 'nchar') THEN 0
        ELSE 1
    END,
    t.name, 
    c.name;
"@

try {
    # Try to load SQL Server module
    if (-not (Get-Module -ListAvailable -Name SqlServer)) {
        Write-Host "[!] SqlServer PowerShell module not found. Attempting to import..." -ForegroundColor Yellow
        try {
            Import-Module SqlServer -ErrorAction Stop
        } catch {
            Write-Host "[X] Could not load SqlServer module. Installing..." -ForegroundColor Red
            Install-Module -Name SqlServer -Scope CurrentUser -Force -AllowClobber
            Import-Module SqlServer
        }
    }

    Write-Host "[*] Executing diagnostic query..." -ForegroundColor White
    Write-Host ""

    $results = Invoke-Sqlcmd -ConnectionString $ConnectionString -Query $query -ErrorAction Stop

    if ($results.Count -eq 0) {
        Write-Host "[!] No DateTime columns found. Tables may not exist yet." -ForegroundColor Yellow
        Write-Host ""
        exit 0
    }

    # Display results
    $hasIssues = $false
    $correctCount = 0
    $incorrectCount = 0

    Write-Host "Column Type Report:" -ForegroundColor Cyan
    Write-Host "-----------------------------------------------------------" -ForegroundColor Gray

    foreach ($row in $results) {
        $statusColor = switch ($row.Status) {
            "CORRECT" { "Green"; $correctCount++; $color = "Green" }
            "INCORRECT - Should be datetime2" { "Red"; $incorrectCount++; $hasIssues = $true; $color = "Red" }
            default { "Yellow"; $color = "Yellow" }
        }

        Write-Host ("  {0,-20} {1,-20}" -f $row.TableName, $row.ColumnName) -NoNewline
        Write-Host (" {0,-15}" -f $row.DataType) -NoNewline
        Write-Host (" {0}" -f $row.Status) -ForegroundColor $color
    }

    Write-Host "-----------------------------------------------------------" -ForegroundColor Gray
    Write-Host ""

    # Summary
    Write-Host "Summary:" -ForegroundColor Cyan
    Write-Host "  Correct columns:   " -NoNewline
    Write-Host "$correctCount" -ForegroundColor Green
    Write-Host "  Incorrect columns: " -NoNewline
    Write-Host "$incorrectCount" -ForegroundColor Red
    Write-Host ""

    if ($hasIssues) {
        Write-Host "[!] ISSUE DETECTED" -ForegroundColor Red
        Write-Host ""
        Write-Host "One or more DateTime columns are stored as string types." -ForegroundColor Yellow
        Write-Host "This will cause InvalidCastException errors during imports." -ForegroundColor Yellow
        Write-Host ""
        Write-Host "To fix this issue:" -ForegroundColor White
        Write-Host "  1. Apply migration: 014_FixDateTimeColumnTypes" -ForegroundColor White
        Write-Host "  2. Navigate to Setup -> Manage Migrations" -ForegroundColor White
        Write-Host "  3. Or run: SQL\Migrations\SqlServer\014_FixDateTimeColumnTypes.sql" -ForegroundColor White
        Write-Host ""
        exit 1
    } else {
        Write-Host "[+] All DateTime columns have correct types!" -ForegroundColor Green
        Write-Host ""
        Write-Host "No action needed. Your database schema is correct." -ForegroundColor White
        Write-Host ""
        exit 0
    }

} catch {
    Write-Host ""
    Write-Host "[X] Error occurred!" -ForegroundColor Red
    Write-Host ""
    Write-Host "  $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""

    if ($_.Exception.Message -like "*Login failed*" -or $_.Exception.Message -like "*network*") {
        Write-Host "[!] Could not connect to database. Make sure:" -ForegroundColor Yellow
        Write-Host "    - SQL Server is running" -ForegroundColor Yellow
        Write-Host "    - Database name is correct: $DatabaseName" -ForegroundColor Yellow
        Write-Host "    - You have permission to connect" -ForegroundColor Yellow
    }

    Write-Host ""
    exit 2
}

# Helper function
function Format-FileSize {
    param([long]$size)
    if ($size -gt 1GB) { return "{0:N2} GB" -f ($size / 1GB) }
    elseif ($size -gt 1MB) { return "{0:N2} MB" -f ($size / 1MB) }
    elseif ($size -gt 1KB) { return "{0:N2} KB" -f ($size / 1KB) }
    else { return "$size bytes" }
}
