# SQL Migrations

This project uses **raw SQL migrations** instead of Entity Framework migrations for better control and predictability.

## How It Works

1. Migration files are stored in `SQL/Migrations/` with numbered names like `001_MigrationName.sql`
2. On application startup, the `SqlMigrationService` automatically applies pending migrations
3. Applied migrations are tracked in the `__SqlMigrations` table
4. Migrations run in order by number (000, 001, 002, etc.)

## Migration Files

| File | Description |
|------|-------------|
| `000_CreateMigrationTracking.sql` | Creates the `__SqlMigrations` tracking table |
| `001_InitialSchema.sql` | Initial database schema (all tables from InitialWithReports EF migration) |
| `002_AddKnowledgeBase.sql` | Knowledge Base tables for team wiki functionality |

## Creating a New Migration

1. Create a new SQL file in `SQL/Migrations/` with the next number:
   ```
   SQL/Migrations/003_YourMigrationName.sql
   ```

2. Add a header comment:
   ```sql
   -- Migration: 003_YourMigrationName
   -- Description: Brief description of what this migration does
   -- Author: Your Name
   -- Date: 2025-01-21
   ```

3. Write your SQL:
   ```sql
   -- Create new table
   CREATE TABLE IF NOT EXISTS MyNewTable (
       Id INTEGER PRIMARY KEY AUTOINCREMENT,
       Name VARCHAR(100) NOT NULL,
       CreatedDate DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
   );

   -- Create index
   CREATE INDEX IF NOT EXISTS IX_MyNewTable_Name
       ON MyNewTable(Name);
   ```

4. Use `CREATE TABLE IF NOT EXISTS` and `CREATE INDEX IF NOT EXISTS` to make migrations idempotent

## Testing Migrations

To test with a fresh database:

1. Stop the application
2. Delete or rename `bedrock.db`
3. Start the application
4. All migrations will run in order

## Migration History

View applied migrations in the database:

```sql
SELECT * FROM __SqlMigrations ORDER BY MigrationNumber;
```

## Advantages Over EF Migrations

- **Full control** - You write exact SQL that will be executed
- **No surprises** - No mysterious EF behavior or migration regeneration
- **Easier to review** - Plain SQL is universal and easy to audit
- **Better for teams** - SQL is the common language for database changes
- **Simpler deployment** - Just SQL files, no EF tooling required
- **Predictable** - What you write is what runs

## Disabling Auto-Migration

To prevent migrations from running automatically (useful for production deployments):

Set environment variable: `SKIP_AUTO_MIGRATE=true`
