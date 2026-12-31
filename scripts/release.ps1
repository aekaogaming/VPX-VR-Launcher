<#
.SYNOPSIS
  Builds BGFX Pinball Gizzard -Puke Edition for Windows x64 and optionally publishes a GitHub release.

.DESCRIPTION
  Checks the repository and tag, runs the smoke tests, publishes the desktop manager as a self-contained Windows x64
  application, creates a ZIP and SHA-256 file, and optionally tags the commit and creates the GitHub release.

.EXAMPLE
  .\scripts\release.ps1 -Version 1.0.0 -NoPublish
  .\scripts\release.ps1 -Version 1.0.0
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$')] [string] $Version,
    [string] $Notes = "",
    [string] $NotesFile,
    [switch] $Draft,
    [switch] $Prerelease,
    [switch] $SkipTests,
    [switch] $NoPublish,
    [string] $Repo
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$tag = "v$Version"
$out = Join-Path $root "artifacts\release"
$stage = Join-Path $out "BGFXPinballGizzard-PukeEdition"
$zip = Join-Path $out "BGFXPinballGizzard-PukeEdition-$Version-win-x64.zip"
$sha = "$zip.sha256"
$managerProj = Join-Path $root 'VrTableManager\VrTableManager.csproj'

function Step([string] $text) { Write-Host "`n==> $text" -ForegroundColor Cyan }
function Run($exe, [string[]] $arguments) {
    & $exe @arguments
    if ($LASTEXITCODE -ne 0) { throw "$exe $($arguments -join ' ') failed (exit $LASTEXITCODE)" }
}
function GitOut([string[]] $arguments) {
    $result = & git -C $root @arguments
    if ($LASTEXITCODE -ne 0) { throw "git $($arguments -join ' ') failed" }
    $result
}

Step "Checking the repository"
if (-not $Repo) {
    $url = (GitOut @('remote', 'get-url', 'origin')) -join ''
    if ($url -notmatch 'github\.com[:/](?<r>[^/]+/[^/]+?)(\.git)?$') {
        throw "origin isn't a GitHub repository ($url). Pass -Repo owner/name."
    }
    $Repo = $Matches.r
}
if (GitOut @('status', '--porcelain')) {
    if (-not $NoPublish) { throw "The working tree has uncommitted changes. Commit or stash them first." }
    Write-Warning "Uncommitted changes are included in this local build (-NoPublish)."
}
$commit = (GitOut @('rev-parse', 'HEAD')).Trim()
$branch = (GitOut @('rev-parse', '--abbrev-ref', 'HEAD')).Trim()
if (GitOut @('tag', '--list', $tag)) { throw "Tag $tag already exists." }
if (-not $NoPublish) {
    GitOut @('fetch', '--quiet', 'origin') | Out-Null
    if (-not (GitOut @('branch', '-r', '--contains', $commit))) {
        throw "HEAD ($($commit.Substring(0,7))) isn't on GitHub yet. Push $branch first."
    }
}
Write-Host "Building $tag of $Repo from $branch @ $($commit.Substring(0,7))"

Step "Generating the branded application icon"
Run dotnet @('run', '--project', (Join-Path $root 'tools\IconGen\IconGen.csproj'), '-c', 'Release')

if (-not $SkipTests) {
    Step "Running smoke tests"
    $env:VRTM_LIVE = '1'
    try {
        Run dotnet @('test', (Join-Path $root 'SmokeTest\SmokeTest.csproj'), '-c', 'Release')
    }
    finally {
        Remove-Item Env:VRTM_LIVE -ErrorAction SilentlyContinue
    }
}

Step "Publishing the Windows x64 application"
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force $stage | Out-Null
Run dotnet @(
    'publish', $managerProj, '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true',
    '-p:PublishSingleFile=true',
    '-p:IncludeNativeLibrariesForSelfExtract=true',
    '-p:EnableCompressionInSingleFile=true',
    '-p:_IsPublishing=true',
    "-p:Version=$Version",
    "-p:SourceRevisionId=$commit",
    '-o', $stage,
    '-nologo'
)
if (-not (Test-Path (Join-Path $stage 'BGFXPinballGizzard-PukeEdition.exe'))) {
    throw "The publish did not produce BGFXPinballGizzard-PukeEdition.exe."
}

Step "Creating the ZIP and checksum"
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal
$hash = (Get-FileHash -Path $zip -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $(Split-Path $zip -Leaf)" | Set-Content -Path $sha -Encoding ascii
Write-Host "Created $zip"
Write-Host "SHA-256: $hash"

if ($NoPublish) {
    Write-Host "Local build complete (-NoPublish): nothing was tagged or uploaded."
    exit 0
}

Step "Tagging and publishing the GitHub release"
$tagMessage = "BGFX Pinball Gizzard -Puke Edition $Version"
GitOut @('tag', '-a', $tag, '-m', $tagMessage) | Out-Null
GitOut @('push', 'origin', $tag) | Out-Null

$ghArgs = @('release', 'create', $tag, $zip, $sha, '--repo', $Repo, '--title', $tagMessage)
if ($NotesFile) {
    $ghArgs += @('--notes-file', (Resolve-Path $NotesFile).Path)
}
elseif ($Notes) {
    $ghArgs += @('--notes', $Notes)
}
else {
    $ghArgs += @('--generate-notes')
}
if ($Draft) { $ghArgs += '--draft' }
if ($Prerelease) { $ghArgs += '--prerelease' }
Run gh $ghArgs
Write-Host "Published https://github.com/$Repo/releases/tag/$tag"
