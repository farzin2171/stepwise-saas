#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Fails when a test run executed no tests.

.DESCRIPTION
    FR-016: no required check may report success without having done its work.

    `dotnet test` exits 0 when it discovers zero tests. That was verified
    against .NET SDK 10.0.101 while building this repository, and neither
    -p:VSTestFailWhenNoTestsFound=true nor a runsettings FailWhenNoTestsFound
    changed it. A deleted test project, a broken discoverer or a filter that
    matches nothing would therefore turn the pipeline green while verifying
    nothing at all — the exact failure the requirement exists to prevent.

    This script reads the TRX files produced by the run and fails when the
    total across them is zero, or when no TRX file was produced.

.EXAMPLE
    pwsh ./scripts/assert-tests-ran.ps1 -ResultsDirectory artifacts/test-results
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $ResultsDirectory,

    # Raise this as the suite grows if you want a floor rather than a tripwire.
    [int] $MinimumTests = 1
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $ResultsDirectory))
{
    Write-Error "No results directory at '$ResultsDirectory'. The test step did not run or did not write results."
    exit 1
}

$trxFiles = @(Get-ChildItem -LiteralPath $ResultsDirectory -Filter *.trx -Recurse -File)

if ($trxFiles.Count -eq 0)
{
    Write-Error "No .trx files under '$ResultsDirectory'. A test run that produces no report has not been verified."
    exit 1
}

$total = 0

foreach ($file in $trxFiles)
{
    [xml] $trx = Get-Content -LiteralPath $file.FullName -Raw
    $counters = $trx.TestRun.ResultSummary.Counters

    if ($null -eq $counters)
    {
        Write-Error "'$($file.Name)' has no ResultSummary/Counters element; cannot confirm anything ran."
        exit 1
    }

    $executed = [int] $counters.total
    Write-Host "$($file.Name): $executed test(s)"
    $total += $executed
}

if ($total -lt $MinimumTests)
{
    Write-Error "Expected at least $MinimumTests test(s); the run reported $total. Failing: a green check that verified nothing is worse than a red one."
    exit 1
}

Write-Host "OK: $total test(s) executed across $($trxFiles.Count) result file(s)."
