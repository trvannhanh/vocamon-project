# Regression for the SQL wrapper's Windows process supervision; no SQL/Redis/API calls.
$ErrorActionPreference = 'Stop'
$tokens = $null
$parseErrors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile(
    (Join-Path $PSScriptRoot 'verify-phase-c-sql.ps1'), [ref]$tokens, [ref]$parseErrors)
if ($parseErrors.Count -ne 0) { throw 'SQL wrapper has syntax errors.' }
$functionAst = $ast.Find({ param($node)
    $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Invoke-WorkerPair'
}, $true)
if ($null -eq $functionAst) { throw 'Worker supervisor function not found.' }
Invoke-Expression $functionAst.Extent.Text

$testRoot = Join-Path (Split-Path -Parent $PSScriptRoot) ('obj\phase-c-process-test\' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testRoot | Out-Null
$childScript = Join-Path $testRoot 'synthetic worker.ps1'
@'
param([string]$Folder, [string]$Phase, [string]$Worker, [int]$Code)
$ErrorActionPreference = 'Stop'
Set-Content -LiteralPath (Join-Path $Folder "$Phase-$Worker.ready") -Value $PID
$deadline = [DateTime]::UtcNow.AddSeconds(10)
while (-not (Test-Path -LiteralPath (Join-Path $Folder "$Phase.start"))) {
    if ([DateTime]::UtcNow -gt $deadline) { exit 9 }
    Start-Sleep -Milliseconds 50
}
Write-Output "SYNTHETIC_WORKER_$Worker"
if ($Code -ne 0) { [Console]::Error.WriteLine("SYNTHETIC_FAILURE_$Code") }
exit $Code
'@ | Set-Content -LiteralPath $childScript -Encoding UTF8

# Replace only the executable at the launch boundary. The real wrapper function
# still starts, polls, waits for and reads exit codes from native child processes.
function Start-Process {
    param($FilePath, $ArgumentList, [switch]$PassThru, $WindowStyle, $RedirectStandardOutput, $RedirectStandardError)
    if ($FilePath -ne 'dotnet' -or $WindowStyle -ne 'Hidden' -or $ArgumentList.Count -ne 7) {
        throw 'Unexpected worker launch arguments.'
    }
    if ($ArgumentList[0] -ne ('"' + $binary + '"') -or $ArgumentList[5] -ne ('"' + $runFolder + '"')) {
        throw 'Worker filesystem arguments must be quoted.'
    }
    $worker = $ArgumentList[6]
    $code = if ($worker -eq '1') { $script:expectedExit } else { 0 }
    Microsoft.PowerShell.Management\Start-Process -FilePath (Join-Path $PSHOME 'powershell.exe') `
        -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'RemoteSigned', '-File', ('"' + $childScript + '"'),
            ('"' + $runFolder + '"'), $ArgumentList[1], $worker, $code) -PassThru -WindowStyle Hidden `
        -RedirectStandardOutput $RedirectStandardOutput -RedirectStandardError $RedirectStandardError
}

$binary = Join-Path $testRoot 'synthetic helper.dll'
$LocalDbInstance = 'MSSQLLocalDB'
$DatabaseName = 'WordSoul_PhaseC_Synthetic'
$runId = 'synthetic'
foreach ($script:expectedExit in @(0, 7)) {
    $runFolder = Join-Path $testRoot "exit $expectedExit"
    New-Item -ItemType Directory -Path $runFolder | Out-Null
    $script:children = @()
    $failure = $null
    try {
        try { Invoke-WorkerPair 'cas' } catch { $failure = $_.Exception.Message }
        if ($expectedExit -eq 0 -and $null -ne $failure) { throw "Successful workers rejected: $failure" }
        if ($expectedExit -ne 0 -and $failure -notmatch 'worker failed \(exit 7\)') {
            throw 'Nonzero worker exit must stop verification.'
        }
        if ($children.Count -ne 2) { throw 'Expected two native child processes.' }
        foreach ($process in $children) {
            if (-not $process.WaitForExit(10000)) { throw 'Synthetic worker timed out.' }
        }
        if ($children[0].ExitCode -ne $expectedExit -or $children[1].ExitCode -ne 0) {
            throw 'Native exit codes were lost or changed.'
        }
        if ((Get-Content -LiteralPath (Join-Path $runFolder 'cas-1.stdout.log') -Raw) -notmatch 'SYNTHETIC_WORKER_1') {
            throw 'Worker stdout was not captured.'
        }
        if ($expectedExit -ne 0 -and (Get-Content -LiteralPath (Join-Path $runFolder 'cas-1.stderr.log') -Raw) -notmatch 'SYNTHETIC_FAILURE_7') {
            throw 'Worker stderr was not captured.'
        }
        Write-Host "PROCESS_REGRESSION_PASS: worker1=$expectedExit; worker2=0; native exit codes and logs retained."
    }
    finally {
        foreach ($process in $children) {
            $process.Refresh()
            if (-not $process.HasExited) { $process.Kill(); $process.WaitForExit() }
            $process.Dispose()
        }
    }
}
