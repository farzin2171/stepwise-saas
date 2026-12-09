#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Creates or updates the repository ruleset defined in .github/rulesets/main.json.

.DESCRIPTION
    FR-017: repository protection rules live in a versioned file and are
    re-appliable with one command, rather than existing only as clicks in a web
    interface that nobody can review or restore.

    Run this from a maintainer's machine with an authenticated `gh`. It is
    deliberately NOT wired into a workflow: applying rules needs administrative
    rights, and keeping an admin token in the repository to automate an
    occasional action would trade a real secret for a small convenience.

    Apply it AFTER the first pipeline run, so the required status check names
    match what GitHub actually reports. A required context that never reports
    blocks every merge.

.EXAMPLE
    pwsh ./scripts/apply-ruleset.ps1
    pwsh ./scripts/apply-ruleset.ps1 -Repository owner/stepwise-saas -WhatIf
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    # Defaults to the repository the current directory belongs to.
    [string] $Repository,

    [string] $RulesetPath = (Join-Path $PSScriptRoot '..' '.github' 'rulesets' 'main.json')
)

$ErrorActionPreference = 'Stop'

function Assert-Prerequisite
{
    if (-not (Get-Command gh -ErrorAction SilentlyContinue))
    {
        throw "GitHub CLI ('gh') is not installed or not on PATH. See https://cli.github.com/."
    }

    gh auth status 2>&1 | Out-Null

    if ($LASTEXITCODE -ne 0)
    {
        throw "GitHub CLI is not authenticated. Run 'gh auth login' first."
    }
}

function Resolve-Repository
{
    param([string] $Explicit)

    if ($Explicit) { return $Explicit }

    $resolved = gh repo view --json nameWithOwner --jq .nameWithOwner 2>$null

    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($resolved))
    {
        throw "Could not determine the repository. Pass -Repository owner/name, or run this inside a clone with a GitHub remote."
    }

    return $resolved.Trim()
}

Assert-Prerequisite

$repo = Resolve-Repository -Explicit $Repository

if (-not (Test-Path -LiteralPath $RulesetPath))
{
    throw "Ruleset file not found at '$RulesetPath'."
}

# Fail early on a malformed file rather than sending it to the API.
$ruleset = Get-Content -LiteralPath $RulesetPath -Raw
$parsed = $ruleset | ConvertFrom-Json
$rulesetName = $parsed.name

Write-Host "Repository : $repo"
Write-Host "Ruleset    : $rulesetName ($RulesetPath)"

$existing = gh api "repos/$repo/rulesets" --jq "map(select(.name == ""$rulesetName"")) | .[0].id" 2>$null

if ($LASTEXITCODE -ne 0)
{
    throw "Could not list rulesets for '$repo'. Administrative access is required."
}

$existingId = ($existing | Out-String).Trim()
$hasExisting = -not [string]::IsNullOrWhiteSpace($existingId) -and $existingId -ne 'null'

$tempFile = New-TemporaryFile

try
{
    Set-Content -LiteralPath $tempFile -Value $ruleset -Encoding utf8

    if ($hasExisting)
    {
        $target = "ruleset $existingId on $repo"

        if ($PSCmdlet.ShouldProcess($target, 'Update'))
        {
            gh api --method PUT "repos/$repo/rulesets/$existingId" --input $tempFile | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "Updating $target failed." }
            Write-Host "Updated $target."
        }
    }
    else
    {
        $target = "a new ruleset on $repo"

        if ($PSCmdlet.ShouldProcess($target, 'Create'))
        {
            gh api --method POST "repos/$repo/rulesets" --input $tempFile | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "Creating $target failed." }
            Write-Host "Created $target."
        }
    }
}
finally
{
    Remove-Item -LiteralPath $tempFile -Force -ErrorAction SilentlyContinue
}

Write-Host "Done. Verify on a real pull request that every required context reports."
