# Publishes the app for x64, x86 and ARM64, packs the three into one setup exe and releases it on
# GitHub, where installed copies of the app find it.
# Each run raises the last number of the version (1.0.0 -> 1.0.1) and saves it in the csproj
# once everything has succeeded. Use -NoRelease to build the setup only, and -SameVersion to build
# without raising the number.
# Needs the .NET 10 SDK or newer and Inno Setup 6 (winget install JRSoftware.InnoSetup).
# Releasing also needs the GitHub CLI (winget install GitHub.cli, then gh auth login).
param([switch]$SameVersion, [switch]$NoRelease)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src\ManualDuplexPrinter\ManualDuplexPrinter.csproj'
$publish = Join-Path $root 'artifacts\publish'

$iscc = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 was not found. Install it with: winget install JRSoftware.InnoSetup' }

# Read and written as UTF-8 text, so nothing else in the file changes.
$xml = [IO.File]::ReadAllText($project)
if ($xml -notmatch '<Version>(\d+)\.(\d+)\.(\d+)</Version>') { throw "No <Version>x.y.z</Version> in $project" }
$patch = [int]$Matches[3]
if (-not $SameVersion) { $patch++ }
$version = "$($Matches[1]).$($Matches[2]).$patch"
Write-Host "Building version $version"

# Checked before the long build. The release is tagged on the commit being built, so that commit
# must hold everything and be on GitHub.
if (-not $NoRelease) {
    if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
        throw 'The GitHub CLI was not found. Install it with "winget install GitHub.cli", then run "gh auth login". Or use -NoRelease.'
    }
    Set-Location $root   # git and gh work on the current folder
    gh auth status *> $null
    if ($LASTEXITCODE -ne 0) { throw 'Not signed in to GitHub. Run: gh auth login' }
    if (git status --porcelain) { throw 'There are uncommitted changes. Commit and push them first, or use -NoRelease.' }
    if (-not (git branch -r --contains HEAD)) { throw 'The latest commit is not on GitHub. Push it first, or use -NoRelease.' }
    $commit = git rev-parse HEAD
    gh release view "v$version" *> $null
    if ($LASTEXITCODE -eq 0) { throw "Version $version is already released." }
}

# Start clean, so files from an earlier build cannot end up in the setup.
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }

foreach ($rid in 'win-x64', 'win-x86', 'win-arm64') {
    dotnet publish $project -c Release -r $rid --self-contained true -p:DebugType=none "-p:Version=$version" -o (Join-Path $publish $rid)
    if ($LASTEXITCODE -ne 0) { throw "Publish failed for $rid" }
}

& $iscc "/DAppVersion=$version" (Join-Path $PSScriptRoot 'ManualDuplexPrinter.iss')
if ($LASTEXITCODE -ne 0) { throw 'Building the installer failed' }

if (-not $NoRelease) {
    $setup = Join-Path $root "artifacts\installer\ManualDuplexPrinter-Setup-$version.exe"
    gh release create "v$version" $setup --target $commit --title "Version $version" --generate-notes --latest
    if ($LASTEXITCODE -ne 0) { throw 'Releasing on GitHub failed' }
}

# Saved last, so a failed build or release does not use up a number.
[IO.File]::WriteAllText($project, ($xml -replace '<Version>[^<]*</Version>', "<Version>$version</Version>"))
if (-not $NoRelease) { Write-Host "Released version $version. Commit and push the new version number in the csproj." }
