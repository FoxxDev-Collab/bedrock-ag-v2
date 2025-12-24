<#
.SYNOPSIS
    Seeds test users into the Bedrock AG application.

.DESCRIPTION
    This script creates 8 test users with various roles for testing purposes.
    All users have the password: Test@123456!

.PARAMETER BaseUrl
    The base URL of the Bedrock AG application. Default: https://localhost:5074

.PARAMETER SeedKey
    The seed key for authentication. Default: BedrockAG-Seed-2025!
    Can also be set via SEED_KEY environment variable.

.PARAMETER SkipCertCheck
    Skip SSL certificate validation (useful for local development with self-signed certs).

.EXAMPLE
    .\Seed-TestUsers.ps1
    Seeds users to https://localhost:5074

.EXAMPLE
    .\Seed-TestUsers.ps1 -BaseUrl "https://localhost:7234"
    Seeds users to a custom URL

.EXAMPLE
    .\Seed-TestUsers.ps1 -SkipCertCheck
    Seeds users and ignores SSL certificate errors

.NOTES
    Test Users Created:
    ==================
    | Username   | Email                    | Name              | Roles                |
    |------------|--------------------------|-------------------|----------------------|
    | admin      | admin@bedrock.local      | System Administrator | Admin             |
    | jsmith     | jsmith@bedrock.local     | John Smith        | ISSM                 |
    | mjohnson   | mjohnson@bedrock.local   | Mary Johnson      | ISSO                 |
    | rwilliams  | rwilliams@bedrock.local  | Robert Williams   | System Admin         |
    | sbrown     | sbrown@bedrock.local     | Sarah Brown       | Auditor              |
    | dgarcia    | dgarcia@bedrock.local    | David Garcia      | ISSO, Auditor        |
    | lmiller    | lmiller@bedrock.local    | Lisa Miller       | ISSM, Admin          |
    | jdavis     | jdavis@bedrock.local     | James Davis       | System Admin, ISSO   |

    All users have password: Test@123456!
#>

[CmdletBinding()]
param(
    [Parameter()]
    [string]$BaseUrl = "https://localhost:7172",

    [Parameter()]
    [string]$SeedKey = $env:SEED_KEY,

    [Parameter()]
    [switch]$SkipCertCheck
)

# Set default seed key if not provided
if ([string]::IsNullOrEmpty($SeedKey)) {
    $SeedKey = "BedrockAG-Seed-2025!"
}

# Banner
Write-Host ""
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "  Bedrock AG - Test User Seeder" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# Skip certificate check if requested (for self-signed certs in development)
if ($SkipCertCheck) {
    Write-Host "[!] Skipping SSL certificate validation" -ForegroundColor Yellow

    # PowerShell 7+
    if ($PSVersionTable.PSVersion.Major -ge 7) {
        $PSDefaultParameterValues['Invoke-RestMethod:SkipCertificateCheck'] = $true
        $PSDefaultParameterValues['Invoke-WebRequest:SkipCertificateCheck'] = $true
    }
    # PowerShell 5.1
    else {
        Add-Type @"
using System.Net;
using System.Security.Cryptography.X509Certificates;
public class TrustAllCertsPolicy : ICertificatePolicy {
    public bool CheckValidationResult(
        ServicePoint srvPoint, X509Certificate certificate,
        WebRequest request, int certificateProblem) {
        return true;
    }
}
"@
        [System.Net.ServicePointManager]::CertificatePolicy = New-Object TrustAllCertsPolicy
        [System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]::Tls12
    }
}

$ApiUrl = "$BaseUrl/api/seed/users"

Write-Host "Target URL: $ApiUrl" -ForegroundColor Gray
Write-Host ""

try {
    Write-Host "[*] Sending seed request..." -ForegroundColor White

    $headers = @{
        "X-Seed-Key" = $SeedKey
        "Content-Type" = "application/json"
    }

    $response = Invoke-RestMethod -Uri $ApiUrl -Method Post -Headers $headers -ErrorAction Stop

    Write-Host ""
    Write-Host "[+] Seed operation completed successfully!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Summary:" -ForegroundColor Cyan
    Write-Host "  Total Users: $($response.totalUsers)" -ForegroundColor White
    Write-Host "  Created:     $($response.created)" -ForegroundColor Green
    Write-Host "  Skipped:     $($response.skipped)" -ForegroundColor Yellow
    Write-Host "  Failed:      $($response.failed)" -ForegroundColor Red
    Write-Host ""

    if ($response.details) {
        Write-Host "Details:" -ForegroundColor Cyan
        Write-Host "-----------------------------------------" -ForegroundColor Gray

        foreach ($user in $response.details) {
            $status = $user.status
            $email = $user.email

            switch ($status) {
                "created" {
                    $roles = $user.roles -join ", "
                    Write-Host "  [+] $email" -ForegroundColor Green -NoNewline
                    Write-Host " - $roles" -ForegroundColor Gray
                }
                "skipped" {
                    Write-Host "  [=] $email" -ForegroundColor Yellow -NoNewline
                    Write-Host " - already exists" -ForegroundColor Gray
                }
                "failed" {
                    $errors = $user.errors -join "; "
                    Write-Host "  [-] $email" -ForegroundColor Red -NoNewline
                    Write-Host " - $errors" -ForegroundColor Gray
                }
            }
        }
        Write-Host "-----------------------------------------" -ForegroundColor Gray
    }

    Write-Host ""
    Write-Host "All test users have password: " -ForegroundColor White -NoNewline
    Write-Host "Test@123456!" -ForegroundColor Yellow
    Write-Host ""

} catch {
    Write-Host ""
    Write-Host "[X] Error occurred!" -ForegroundColor Red
    Write-Host ""

    if ($_.Exception.Response) {
        $statusCode = $_.Exception.Response.StatusCode.value__
        Write-Host "  Status Code: $statusCode" -ForegroundColor Red

        try {
            $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
            $responseBody = $reader.ReadToEnd()
            $reader.Close()

            if ($responseBody) {
                $errorObj = $responseBody | ConvertFrom-Json -ErrorAction SilentlyContinue
                if ($errorObj.error) {
                    Write-Host "  Error: $($errorObj.error)" -ForegroundColor Red
                } else {
                    Write-Host "  Response: $responseBody" -ForegroundColor Red
                }
            }
        } catch {
            # Ignore parsing errors
        }

        if ($statusCode -eq 401) {
            Write-Host ""
            Write-Host "  [!] Authentication failed. Make sure:" -ForegroundColor Yellow
            Write-Host "      - The application is running" -ForegroundColor Yellow
            Write-Host "      - The seed key is correct" -ForegroundColor Yellow
            Write-Host "      - Set SEED_KEY environment variable or use -SeedKey parameter" -ForegroundColor Yellow
        }
    } else {
        Write-Host "  $($_.Exception.Message)" -ForegroundColor Red

        if ($_.Exception.Message -like "*Could not establish trust*" -or
            $_.Exception.Message -like "*SSL*" -or
            $_.Exception.Message -like "*certificate*") {
            Write-Host ""
            Write-Host "  [!] SSL Certificate Error. Try using -SkipCertCheck parameter" -ForegroundColor Yellow
        }

        if ($_.Exception.Message -like "*Unable to connect*" -or
            $_.Exception.Message -like "*connection*refused*") {
            Write-Host ""
            Write-Host "  [!] Could not connect to the server. Make sure:" -ForegroundColor Yellow
            Write-Host "      - The application is running" -ForegroundColor Yellow
            Write-Host "      - The URL is correct: $BaseUrl" -ForegroundColor Yellow
        }
    }

    Write-Host ""
    exit 1
}

Write-Host "Done!" -ForegroundColor Green
Write-Host ""
