# Bedrock AG Scripts

## Seed-TestUsers.ps1

Seeds 8 test users with various roles for development and testing.

### Usage

```powershell
# Basic usage (application must be running)
.\Seed-TestUsers.ps1

# With custom URL
.\Seed-TestUsers.ps1 -BaseUrl "https://localhost:7234"

# Skip SSL certificate check (for self-signed certs)
.\Seed-TestUsers.ps1 -SkipCertCheck

# Custom seed key
.\Seed-TestUsers.ps1 -SeedKey "your-custom-key"
```

### Test Users Created

| Username   | Email                    | Name                | Roles              |
|------------|--------------------------|---------------------|---------------------|
| admin      | admin@bedrock.local      | System Administrator| Admin               |
| jsmith     | jsmith@bedrock.local     | John Smith          | ISSM                |
| mjohnson   | mjohnson@bedrock.local   | Mary Johnson        | ISSO                |
| rwilliams  | rwilliams@bedrock.local  | Robert Williams     | System Admin        |
| sbrown     | sbrown@bedrock.local     | Sarah Brown         | Auditor             |
| dgarcia    | dgarcia@bedrock.local    | David Garcia        | ISSO, Auditor       |
| lmiller    | lmiller@bedrock.local    | Lisa Miller         | ISSM, Admin         |
| jdavis     | jdavis@bedrock.local     | James Davis         | System Admin, ISSO  |

**All users have password:** `Test@123456!`

### Security Note

The seed endpoint uses a simple key-based authentication. The default key is `BedrockAG-Seed-2025!`.

To use a custom key, set the `SEED_KEY` environment variable before starting the application:

```powershell
$env:SEED_KEY = "your-custom-key"
dotnet run
```

### Alternative: Web UI Seeding

If you're already logged in as an Admin, you can also seed users via the web interface:

1. Log in as Admin
2. Navigate to: `/SeedData/SeedUsers` (POST request via form)
3. Or trigger via the User Management page (if button is added)
