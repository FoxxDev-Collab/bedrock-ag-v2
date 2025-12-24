# Fix for InvalidCastException During Multi-File Import

## Issue
When importing 10 result files for a single system, an `InvalidCastException` occurs:
```
Unable to cast object of type 'System.String' to type 'System.DateTime'.
```

## Root Cause
The database columns for DateTime fields (`ScanStartTime`, `ScanEndTime`, `FirstDetectedDate`, `LastScanDate`) were created with string/text data types instead of proper DateTime/DATETIME2 types. This causes Entity Framework to fail when materializing entities from the database during concurrent file imports.

## Affected Tables
- `ScanImportHistory` - `ScanStartTime`, `ScanEndTime`
- `AssetFindings` - `FirstDetectedDate`, `LastScanDate`
- `AssetScans` - `ScanStartTime`, `ScanEndTime` (if exists)

## Solution
Run the migration script `014_FixDateTimeColumnTypes.sql` to correct the column types.

### For SQL Server
The migration will:
1. Check if DateTime columns are incorrectly typed as strings (nvarchar/varchar)
2. Create temporary columns with correct DATETIME2(7) type
3. Copy and convert existing data (invalid dates default to current UTC time)
4. Drop old columns and rename new columns
5. Apply NOT NULL constraints where appropriate

### For SQLite
The migration will:
1. Create new tables with correct schema
2. Copy all existing data
3. Drop old tables and rename new tables
4. Recreate indexes

## How to Apply

### Option 1: Using the Migration System (Recommended)
1. Navigate to Setup -> Manage Migrations in the application
2. Find migration `014_FixDateTimeColumnTypes`
3. Click "Apply Migration"

### Option 2: Manual SQL Execution
Execute the appropriate SQL file directly:
- **SQL Server**: `SQL/Migrations/SqlServer/014_FixDateTimeColumnTypes.sql`
- **SQLite**: `SQL/Migrations/SQLite/014_FixDateTimeColumnTypes.sql`

## Verification
After applying the migration:

1. Check column types:
   ```sql
   -- SQL Server
   SELECT 
       t.name AS TableName,
       c.name AS ColumnName,
       ty.name AS DataType,
       c.max_length,
       c.is_nullable
   FROM sys.columns c
   JOIN sys.tables t ON c.object_id = t.object_id
   JOIN sys.types ty ON c.user_type_id = ty.user_type_id
   WHERE t.name IN ('ScanImportHistory', 'AssetFindings', 'AssetScans')
       AND c.name IN ('ScanStartTime', 'ScanEndTime', 'FirstDetectedDate', 'LastScanDate')
   ORDER BY t.name, c.name;
   ```

2. Verify data integrity:
   ```sql
   -- Check for any NULL values in required DateTime fields
   SELECT COUNT(*) FROM ScanImportHistory WHERE ScanStartTime IS NULL;
   SELECT COUNT(*) FROM AssetFindings WHERE FirstDetectedDate IS NULL OR LastScanDate IS NULL;
   ```

3. Test multi-file import again with 10 files

## Prevention
This issue was likely caused by:
1. Manual database schema creation without proper type specifications
2. Schema drift between code models and database
3. Previous migration that didn't properly specify DateTime column types

To prevent future occurrences:
- Always use Entity Framework migrations or the provided SQL migration scripts
- Verify column types after applying migrations
- Test with multiple concurrent operations

## Related Files
- `Models/ScanImportHistory.cs` - Model definition with DateTime properties
- `Models/AssetScan.cs` - Model definition with DateTime properties (AssetFinding class)
- `SQL/Migrations/SqlServer/014_FixDateTimeColumnTypes.sql` - SQL Server fix
- `SQL/Migrations/SQLite/014_FixDateTimeColumnTypes.sql` - SQLite fix
