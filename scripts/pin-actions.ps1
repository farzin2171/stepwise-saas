#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Rewrites every `uses: owner/repo@tag` in .github/workflows to a commit SHA.

.DESCRIPTION
    A tag is mutable. If a popular action's maintainer account is compromised,
    an attacker can move `v4` to a commit that exfiltrates whatever the job can
    reach. Pinning to a full commit SHA removes that, at the cost of readability
    - which is why the tag is kept in a trailing comment.

    This script is the one-command version of a chore nobody does by hand.
    Dependabot's github-actions ecosystem then keeps the SHAs current, so
    maintenance is a review rather than a hunt.

.EXAMPLE
    pwsh ./scripts/pin-actions.ps1 -WhatIf
    pwsh ./scripts/pin-actions.ps1
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [string] $WorkflowDirectory = (Join-Path $PSScriptRoot '..' '.github' 'workflows')
)

$ErrorActionPreference = 'Stop'

if (-not (Get-Command gh -ErrorAction SilentlyContinue))
{
    throw "GitHub CLI ('gh') is not installed or not on PATH. See https://cli.github.com/."
}

# owner/repo[/path]@ref  - the optional path matters for actions like
# github/codeql-action/init, whose SHA comes from the repository root.
$pattern = '(?<indent>\s*(?:-\s*)?uses:\s*)(?<owner>[\w.-]+)/(?<repo>[\w.-]+)(?<path>(?:/[\w.-]+)*)@(?<ref>[\w.-]+)'
$shaCache = @{}

foreach ($file in Get-ChildItem -LiteralPath $WorkflowDirectory -Include *.yml, *.yaml -Recurse -File)
{
    $content = Get-Content -LiteralPath $file.FullName -Raw
    $original = $content

    $content = [regex]::Replace($content, $pattern, {
        param($match)

        $owner = $match.Groups['owner'].Value
        $repo = $match.Groups['repo'].Value
        $path = $match.Groups['path'].Value
        $ref = $match.Groups['ref'].Value

        # Already a 40-character SHA: leave it alone.
        if ($ref -match '^[0-9a-f]{40}$') { return $match.Value }

        $key = "$owner/$repo@$ref"

        if (-not $shaCache.ContainsKey($key))
        {
            $sha = (gh api "repos/$owner/$repo/commits/$ref" --jq .sha 2>$null | Out-String).Trim()

            if ($LASTEXITCODE -ne 0 -or $sha -notmatch '^[0-9a-f]{40}$')
            {
                throw "Could not resolve $key to a commit SHA."
            }

            $shaCache[$key] = $sha
            Write-Host "$key -> $sha"
        }

        return "$($match.Groups['indent'].Value)$owner/$repo$path@$($shaCache[$key]) # $ref"
    })

    if ($content -ne $original -and $PSCmdlet.ShouldProcess($file.Name, 'Pin actions to SHAs'))
    {
        Set-Content -LiteralPath $file.FullName -Value $content -NoNewline -Encoding utf8
        Write-Host "Updated $($file.Name)."
    }
}

Write-Host "Done. Commit the result; Dependabot will keep the SHAs current."
