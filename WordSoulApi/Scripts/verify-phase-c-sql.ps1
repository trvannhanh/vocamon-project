[CmdletBinding()]
param(
    [ValidatePattern('\AWordSoul_PhaseC_[A-Za-z0-9_]{1,112}\z')]
    [string]$DatabaseName = 'WordSoul_PhaseC_Acceptance',
    [ValidatePattern('\A[A-Za-z0-9_-]{1,128}\z')]
    [string]$LocalDbInstance = 'MSSQLLocalDB',
    [ValidatePattern('\A[A-Za-z0-9][A-Za-z0-9.-]{0,252}\z')]
    [string]$RedisHost,
    [ValidateRange(1, 65535)]
    [int]$RedisPort = 6379,
    [ValidateRange(0, 15)]
    [int]$RedisDatabase = 0,
    [switch]$RedisTls,
    [ValidatePattern('\A[A-Za-z0-9_.-]{1,128}\z')]
    [string]$RedisUser,
    [switch]$RedisRequirePassword
)

$ErrorActionPreference = 'Stop'
if (-not $RedisHost -and @('RedisPort','RedisDatabase','RedisTls','RedisUser','RedisRequirePassword' | Where-Object { $PSBoundParameters.ContainsKey($_) }).Count -gt 0) {
    throw 'Redis options require an explicit RedisHost.'
}
if ($RedisRequirePassword -and -not [Environment]::GetEnvironmentVariable('WORDSOUL_PHASEC_REDIS_PASSWORD', 'Process')) {
    throw 'Set WORDSOUL_PHASEC_REDIS_PASSWORD privately in this PowerShell process; never pass a password on the command line.'
}
if ([System.Security.Principal.WindowsIdentity]::GetCurrent().Name -ne 'Nhanh\tranv') {
    throw 'Run this SQL verification under Nhanh\tranv, using the isolated Phase C database.'
}
$apiRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $PSScriptRoot 'PhaseCSqlVerification\PhaseCSqlVerification.csproj'
$binary = Join-Path $PSScriptRoot 'PhaseCSqlVerification\bin\Debug\net9.0\PhaseCSqlVerification.dll'
$runId = [Guid]::NewGuid().ToString('N')
$runFolder = Join-Path $apiRoot "obj\phase-c-sql\$runId"
$children = @()

function Invoke-Verification {
    param([string]$Command)
    & dotnet $binary $Command $LocalDbInstance $DatabaseName $runId $runFolder
    if ($LASTEXITCODE -ne 0) { throw "SQL verification failed at $Command. Receipt directory: $runFolder" }
}

function Invoke-WorkerPair {
    param([string]$Phase)
    $pair = @()
    foreach ($worker in @('1', '2')) {
        # Start-Process joins arguments on Windows; explicitly quote filesystem paths.
        $workerArguments = @(('"' + $binary + '"'), $Phase, $LocalDbInstance, $DatabaseName,
            $runId, ('"' + $runFolder + '"'), $worker)
        $process = Start-Process -FilePath 'dotnet' -ArgumentList $workerArguments -PassThru -WindowStyle Hidden `
            -RedirectStandardOutput (Join-Path $runFolder "$Phase-$worker.stdout.log") `
            -RedirectStandardError (Join-Path $runFolder "$Phase-$worker.stderr.log")
        $script:children += $process
        # Windows PowerShell 5.1 returns a PID-associated Process. Retain its native
        # handle before polling/Refresh so ExitCode remains available after exit.
        $null = $process.Handle
        $pair += $process
    }
    $deadline = [DateTime]::UtcNow.AddSeconds(120)
    while (-not ((Test-Path -LiteralPath (Join-Path $runFolder "$Phase-1.ready")) -and
        (Test-Path -LiteralPath (Join-Path $runFolder "$Phase-2.ready")))) {
        foreach ($process in $pair) {
            $process.Refresh()
            if ($process.HasExited) { throw "$Phase worker exited before the barrier. Inspect stderr logs in $runFolder" }
        }
        if ([DateTime]::UtcNow -gt $deadline) { throw "$Phase barrier timed out. Receipts: $runFolder" }
        Start-Sleep -Milliseconds 100
    }
    New-Item -ItemType File -Path (Join-Path $runFolder "$Phase.start") | Out-Null
    foreach ($process in $pair) {
        while (-not $process.HasExited) {
            if ([DateTime]::UtcNow -gt $deadline) { throw "$Phase worker timed out. Receipts: $runFolder" }
            Start-Sleep -Milliseconds 100
            $process.Refresh()
        }
        $process.WaitForExit()
        if ($null -eq $process.ExitCode) { throw "$Phase worker exit code unavailable. Inspect receipts in $runFolder" }
        if ($process.ExitCode -ne 0) { throw "$Phase worker failed (exit $($process.ExitCode)). Inspect stderr logs in $runFolder" }
    }
}

Push-Location $apiRoot
try {
    & dotnet build $project --verbosity quiet
    if ($LASTEXITCODE -ne 0) { throw 'Harness build failed; no SQL fixtures were created.' }
    New-Item -ItemType Directory -Path $runFolder | Out-Null
    if ($RedisHost) {
        # Only endpoint metadata is written. Workers inherit the test password privately.
        [ordered]@{ Host = $RedisHost; Port = $RedisPort; Database = $RedisDatabase; Tls = [bool]$RedisTls;
            User = $(if ($RedisUser) { $RedisUser } else { $null }); RequirePassword = [bool]$RedisRequirePassword } |
            ConvertTo-Json | Set-Content -LiteralPath (Join-Path $runFolder 'redis-test.json') -Encoding UTF8
        Write-Host "Redis test enabled; key namespace phase-c:${runId}: (10 minute TTL)."
    }
    Write-Host "Test database: $DatabaseName; run: $runId"
    Write-Host 'Synthetic SQL fixtures are retained. No migration, reset or provider call is performed.'
    if (-not $RedisHost) { Write-Host 'Using process-local memory cache; no Redis call is performed.' }
    Invoke-Verification 'seed'
    Invoke-WorkerPair 'cas'
    Invoke-WorkerPair 'deliver'
    Invoke-Verification 'verify'
    Write-Host "Receipt: $runFolder\summary.json"
}
finally {
    foreach ($process in $children) {
        $process.Refresh()
        if (-not $process.HasExited) { $process.Kill(); $process.WaitForExit() }
        $process.Dispose()
    }
    Pop-Location
}
