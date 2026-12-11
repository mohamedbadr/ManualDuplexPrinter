# Publishes the app for x64, x86 and ARM64 and packs the three into one setup exe.
# Each run raises the last number of the version (1.0.0 -> 1.0.1) and saves it in the csproj
# once the setup is built. Use -SameVersion to rebuild without raising it.
# Needs the .NET 10 SDK or newer and Inno Setup 6 (winget install JRSoftware.InnoSetup).
param([switch]$SameVersion)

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

# Start clean, so files from an earlier build cannot end up in the setup.
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }

foreach ($rid in 'win-x64', 'win-x86', 'win-arm64') {
    dotnet publish $project -c Release -r $rid --self-contained true -p:DebugType=none "-p:Version=$version" -o (Join-Path $publish $rid)
    if ($LASTEXITCODE -ne 0) { throw "Publish failed for $rid" }
}

& $iscc "/DAppVersion=$version" (Join-Path $PSScriptRoot 'ManualDuplexPrinter.iss')
if ($LASTEXITCODE -ne 0) { throw 'Building the installer failed' }

# Saved last, so a failed build does not use up a number.
[IO.File]::WriteAllText($project, ($xml -replace '<Version>[^<]*</Version>', "<Version>$version</Version>"))
