<#
  The changes of a release as its page on GitHub gives them (docs/launcher.md, section 7): the version's own section of
  changelog.md - what stands between its heading  ## [<x>] - <yyyy-mm-dd>  and the next - with every link the changelog
  writes against the repository made a whole address at the tag, since a release's page is not in the tree.

  Usage: tools/release_changes.ps1 -Version 1.1.1 [-Tag v1.1.1] [-Block] [-Check]
         tools/release_changes.ps1 -Unreleased [-Tag <commit>] [-Block]
    -Version     the release, its tag without the v. Writes its section to the pipeline, a line a line; nothing where
                 the changelog has none.
    -Check       writes nothing and fails where a release is not ready: a version that is a number and nothing else
                 wants its section, with the day of the release in its heading. Run before the long build, so that a
                 tag pushed too early fails in seconds. A version with anything after its number - 1.2.0-rc1 - is a
                 test build and is asked nothing.
    -Unreleased  the section of what is not released yet, for the rolling build of the main branch.
    -Block       the section as a part of a release's notes: under a heading of its own - "What changed", or "Not
                 released yet" - and with a line after it that links the whole changelog. Still nothing where the
                 changelog has none, so that the notes then say nothing of changes.
    -Tag         what the links are made against: the release's tag, v<version> where not given, or the commit built.

  Runs on Windows PowerShell and on PowerShell alike: the pipeline's two systems both ask it.
#>
param(
    [string] $Version,
    [string] $Tag,
    [switch] $Check,
    [switch] $Unreleased,
    [switch] $Block
)
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$text = [System.IO.File]::ReadAllText((Join-Path $root 'changelog.md'), [System.Text.Encoding]::UTF8)
$lines = $text -split "`r?`n"

if (-not $Unreleased -and -not $Version) {
    throw 'Say which release: -Version 1.1.1, or -Unreleased.'
}
$wanted = if ($Unreleased) { 'Unreleased' } else { $Version }
$isRelease = (-not $Unreleased) -and ($Version -match '^\d+(\.\d+)*$')

# The section's heading, and with it the day where it has one.
$start = -1
$day = $null
for ($index = 0; $index -lt $lines.Count; $index++) {
    if ($lines[$index] -match '^## \[(.+?)\](?:\s*-\s*(.*))?\s*$' -and $Matches[1] -eq $wanted) {
        $start = $index
        $day = if ($Matches[2]) { $Matches[2].Trim() } else { $null }
        break
    }
}

if ($Check) {
    if (-not $isRelease) {
        Write-Host "${wanted}: a build that is no numbered release; nothing is asked of the changelog."
        return
    }
    if ($start -lt 0) {
        throw "changelog.md has no section '## [$Version] - <day>'. A release wants its changes: give what stands under Unreleased that heading, and open an empty Unreleased above it."
    }
    if ($day -notmatch '^\d{4}-\d{2}-\d{2}$') {
        throw "changelog.md says '$day' in the heading of $Version where the day of the release belongs, as yyyy-mm-dd."
    }
    Write-Host "${Version}: a release, its changes in changelog.md under $day."
    return
}

if ($start -lt 0) {
    return
}
$taken = New-Object System.Collections.Generic.List[string]
for ($index = $start + 1; $index -lt $lines.Count; $index++) {
    if ($lines[$index] -match '^## ') { break }
    $taken.Add($lines[$index].TrimEnd())
}
# Without the empty lines at either end.
while ($taken.Count -gt 0 -and $taken[0] -eq '') { $taken.RemoveAt(0) }
while ($taken.Count -gt 0 -and $taken[$taken.Count - 1] -eq '') { $taken.RemoveAt($taken.Count - 1) }
if ($taken.Count -eq 0) {
    return
}

# Where this repository is, for the links: the pipeline says it, a run by hand takes the engine's own.
$server = if ($env:GITHUB_SERVER_URL) { $env:GITHUB_SERVER_URL } else { 'https://github.com' }
$repository = if ($env:GITHUB_REPOSITORY) { $env:GITHUB_REPOSITORY } else { 'Dsafe1/OpenHOI3' }
if (-not $Tag) {
    $Tag = if ($Unreleased) { 'main' } else { "v$Version" }
}
$base = "$server/$repository/blob/$Tag/"
# A link written against the repository - (docs/enhanced-features.md) - and not one that is an address or a place on
# the page already.
$relative = '\]\((?!https?://|mailto:|#)([^)\s]+)\)'
if ($Block) {
    if ($Unreleased) { '## Not released yet' } else { '## What changed' }
    ''
}
foreach ($line in $taken) {
    [regex]::Replace($line, $relative, { param($match) '](' + $base + $match.Groups[1].Value + ')' })
}
if ($Block) {
    ''
    "The whole changelog: [changelog.md](${base}changelog.md)"
}
