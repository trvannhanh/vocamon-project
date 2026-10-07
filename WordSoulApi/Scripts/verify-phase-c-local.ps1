[CmdletBinding()]
param(
    [switch]$ApplyMigrations,
    [ValidatePattern('^WordSoul_PhaseC_[A-Za-z0-9_]+$')]
    [string]$DatabaseName = 'WordSoul_PhaseC_Acceptance',
    [string]$LocalDbInstance = 'MSSQLLocalDB',
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
$apiRoot = Split-Path -Parent $PSScriptRoot
$environmentNames = @(
    'ASPNETCORE_ENVIRONMENT', 'DOTNET_ENVIRONMENT',
    'Features__ReleaseGates__C0T002Satisfied', 'Pronunciation__UseLiveProvider',
    'Features__ExternalProviders__AiVocabularyLiveEnabled',
    'Features__ExternalProviders__ImageSearchLiveEnabled',
    'Features__ExternalProviders__TtsLiveEnabled'
)
$savedEnvironment = @{}
foreach ($name in $environmentNames) {
    $savedEnvironment[$name] = [Environment]::GetEnvironmentVariable($name, 'Process')
}

function Invoke-CheckedDotNet {
    param([string[]]$Arguments, [string]$Failure)
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw $Failure }
}

Push-Location $apiRoot
try {
    foreach ($name in $environmentNames) {
        [Environment]::SetEnvironmentVariable($name,
            $(if ($name -match 'ENVIRONMENT$') { 'Test' } else { 'false' }), 'Process')
    }
    Invoke-CheckedDotNet -Arguments @('build', 'WordSoulApi.sln', '--no-restore', '--verbosity', 'quiet') `
        -Failure 'Build failed; migrations were not applied.'
    Invoke-CheckedDotNet -Arguments @('ef', 'migrations', 'has-pending-model-changes',
        '--project', 'WordSoul.Infrastructure', '--startup-project', 'WordSoul.Api', '--no-build') `
        -Failure 'EF model verification failed; inspect the EF error above. Migrations were not applied.'

    $outputFolder = Join-Path $apiRoot 'obj'
    New-Item -ItemType Directory -Force -Path $outputFolder | Out-Null
    $sqlPath = Join-Path $outputFolder 'phase-c-idempotent.sql'
    Invoke-CheckedDotNet -Arguments @('ef', 'migrations', 'script', '--idempotent',
        '--project', 'WordSoul.Infrastructure', '--startup-project', 'WordSoul.Api',
        '--no-build', '--output', $sqlPath) -Failure 'SQL generation failed; migrations were not applied.'
    Write-Host "Generated review script: $sqlPath"

    if (-not $SkipTests) {
        # Keep integration tests from competing with the isolated timing collection.
        # Both projects still run in full, and any failure stops before database update.
        foreach ($testProject in @('WordSoul.Tests/WordSoul.Tests.csproj',
            'WordSoul.IntegrationTests/WordSoul.IntegrationTests.csproj')) {
            Write-Host "Running local tests: $testProject"
            Invoke-CheckedDotNet -Arguments @('test', $testProject, '--no-build', '--no-restore',
                '--verbosity', 'quiet') -Failure "Local tests failed in $testProject; migrations were not applied."
        }
    }

    if ($ApplyMigrations) {
        if ([System.Security.Principal.WindowsIdentity]::GetCurrent().Name -ne 'Nhanh\tranv') {
            throw 'LocalDB apply must run in PowerShell under Nhanh\tranv, not the Codex sandbox account.'
        }
        if ($LocalDbInstance -notmatch '^[A-Za-z0-9_-]+$') { throw 'Invalid LocalDB instance name.' }
        $connection = "Server=(localdb)\$LocalDbInstance;Database=$DatabaseName;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
        # Only an explicitly named isolated Phase C database is eligible, never the application database.
        Invoke-CheckedDotNet -Arguments @('ef', 'database', 'update', '--project', 'WordSoul.Infrastructure',
            '--startup-project', 'WordSoul.Api', '--no-build', '--connection', $connection) `
            -Failure 'Isolated LocalDB migration apply failed; do not interpret this as acceptance.'
        Write-Host "Migration apply finished for isolated database $DatabaseName."
        Write-Host 'SQL Server multi-process, Redis and live/device acceptance are separate checks.'
    }
    else {
        Write-Host 'No database update requested. Inspect the SQL before running with -ApplyMigrations.'
    }
}
finally {
    foreach ($name in $environmentNames) {
        [Environment]::SetEnvironmentVariable($name, $savedEnvironment[$name], 'Process')
    }
    Pop-Location
}
