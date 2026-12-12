<#
.SYNOPSIS
    Builds the release archive of Blu Ray Maker Pro 9000 for one runtime (and, on Windows, optionally the MSI).

.DESCRIPTION
    Publishes the desktop app (BluRayMakerPro9000) and the command line (bdmaker) self-contained into one folder, adds
    the helper scripts (scripts/disc/* as scripts/), LICENSE, README.md and CHANGELOG.md, and packs it:

        bdmaker-<version>-win-x64.zip        (Windows)
        bdmaker-<version>-linux-x64.tar.gz   (Linux; executables keep their execute bit)

    The archive root holds bdmaker(.exe), BluRayMakerPro9000(.exe), the appsettings*.json files, the
    StudioDatabasePartials/ SQL files the database commands deploy, and scripts/. With -Msi (Windows only) it also
    builds the installer with the same version: BluRayMakerPro9000-<version>-Setup.msi.

    Runs with PowerShell 7 (pwsh) on Windows and Linux. Run from anywhere; paths are relative to the repository.

.PARAMETER Version
    The release version (SemVer, without a leading v). Default: <Version> from Directory.Build.props.

.PARAMETER Runtime
    win-x64 or linux-x64. Default: the current OS. Self-contained publishing for the other OS works too, but the tar
    execute bits are only set correctly when packing on Linux.

.PARAMETER OutputDirectory
    Where the archives go. Default: artifacts/ in the repository (git-ignored).

.PARAMETER Msi
    Also build the MSI (Windows only; WiX comes from NuGet through the WixToolset.Sdk project SDK).

.PARAMETER SmokeTest
    Run "bdmaker --version" and "bdmaker --help" from the staged folder before packing.

.EXAMPLE
    pwsh -File eng/package.ps1 -SmokeTest
    pwsh -File eng/package.ps1 -Version 0.2.0 -Runtime win-x64 -Msi
#>
[CmdletBinding()]
param(
    [string] $Version,
    [ValidateSet('win-x64', 'linux-x64')] [string] $Runtime,
    [string] $OutputDirectory,
    [switch] $Msi,
    [switch] $SmokeTest
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repo = Split-Path -Parent $PSScriptRoot
if (-not $Version) {
    $Version = ([xml](Get-Content -LiteralPath (Join-Path $repo 'Directory.Build.props') -Raw)).Project.PropertyGroup.Version | Select-Object -First 1
}
$Version = $Version.Trim().TrimStart('v')
if ($Version -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$') { throw "Version '$Version' is not a SemVer version (for example 1.2.3 or 1.2.3-beta.1)." }
# File and MSI versions are numeric: drop any pre-release suffix.
$fileVersion = ($Version -split '-')[0] + '.0'
if (-not $Runtime) { $Runtime = if ($IsWindows) { 'win-x64' } else { 'linux-x64' } }
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $repo 'artifacts' }
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
$isWindowsRuntime = $Runtime -like 'win-*'
$exe = if ($isWindowsRuntime) { '.exe' } else { '' }

$name = "bdmaker-$Version-$Runtime"
$stage = Join-Path $OutputDirectory "stage/$name"
Write-Host "Packaging $name (file version $fileVersion) into $OutputDirectory"
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage | Out-Null

$versionProperties = @("-p:Version=$Version", "-p:FileVersion=$fileVersion", "-p:InformationalVersion=$Version")
foreach ($project in 'BluRayMakerPro9000/BluRayMakerPro9000.csproj', 'BluRayMakerPro9000.Cli/BluRayMakerPro9000.Cli.csproj') {
    & dotnet publish (Join-Path $repo $project) -c Release -r $Runtime --self-contained true -o $stage -nologo @versionProperties
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish $project failed ($LASTEXITCODE)." }
}

# Both apps share the folder; the command line's appsettings.json is the superset (it adds the Tools section).
Copy-Item -LiteralPath (Join-Path $repo 'BluRayMakerPro9000.Cli/appsettings.json') -Destination $stage -Force
Get-ChildItem -LiteralPath $stage -Recurse -Filter '*.pdb' | Remove-Item -Force

$scripts = New-Item -ItemType Directory -Force -Path (Join-Path $stage 'scripts')
Copy-Item -Path (Join-Path $repo 'scripts/disc/*') -Destination $scripts -Force
foreach ($file in 'LICENSE', 'README.md', 'CHANGELOG.md') {
    $path = Join-Path $repo $file
    if (Test-Path -LiteralPath $path) { Copy-Item -LiteralPath $path -Destination $stage -Force }
}

foreach ($required in "bdmaker$exe", "BluRayMakerPro9000$exe", 'appsettings.json', 'StudioDatabasePartials', 'scripts/make-udf-iso.ps1') {
    if (-not (Test-Path -LiteralPath (Join-Path $stage $required))) { throw "The staged folder lacks $required." }
}

if (-not $isWindowsRuntime -and -not $IsWindows) {
    & chmod +x (Join-Path $stage 'bdmaker') (Join-Path $stage 'BluRayMakerPro9000')
    Get-ChildItem -LiteralPath $scripts -Filter '*.sh' | ForEach-Object { & chmod +x $_.FullName }
}

if ($SmokeTest) {
    $canRun = ($isWindowsRuntime -and $IsWindows) -or (-not $isWindowsRuntime -and -not $IsWindows)
    if ($canRun) {
        $previous = $env:DOTNET_ENVIRONMENT
        $env:DOTNET_ENVIRONMENT = 'Production'
        try {
            foreach ($arguments in @('--version'), @('--help')) {
                $output = & (Join-Path $stage "bdmaker$exe") @arguments 2>&1
                if ($LASTEXITCODE -ne 0) { throw "bdmaker $arguments exited $LASTEXITCODE`n$output" }
                Write-Host "bdmaker $arguments -> $(($output | Select-Object -First 1))"
            }
        } finally {
            $env:DOTNET_ENVIRONMENT = $previous
        }
    } else {
        Write-Warning "Smoke test skipped: $Runtime does not run on this OS."
    }
}

$archive = if ($isWindowsRuntime) { Join-Path $OutputDirectory "$name.zip" } else { Join-Path $OutputDirectory "$name.tar.gz" }
if (Test-Path -LiteralPath $archive) { Remove-Item -LiteralPath $archive -Force }
if ($isWindowsRuntime) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($stage, $archive, [IO.Compression.CompressionLevel]::Optimal, $false)
} else {
    & tar -czf $archive -C $stage .
    if ($LASTEXITCODE -ne 0) { throw "tar failed ($LASTEXITCODE)." }
}
Write-Host "archive: $archive ($([math]::Round((Get-Item -LiteralPath $archive).Length / 1MB, 1)) MB)"

if ($Msi) {
    if (-not $IsWindows) { throw '-Msi needs Windows.' }
    & dotnet build (Join-Path $repo 'BluRayMakerPro9000.Installer/BluRayMakerPro9000.Installer.wixproj') -c Release -nologo @versionProperties
    if ($LASTEXITCODE -ne 0) { throw "The MSI build failed ($LASTEXITCODE)." }
    $built = Join-Path $repo 'BluRayMakerPro9000.Installer/bin/Release/BluRayMakerPro9000-Setup.msi'
    if (-not (Test-Path -LiteralPath $built)) { $built = (Get-ChildItem -Path (Join-Path $repo 'BluRayMakerPro9000.Installer/bin') -Recurse -Filter 'BluRayMakerPro9000-Setup.msi' | Sort-Object LastWriteTime | Select-Object -Last 1).FullName }
    $msiPath = Join-Path $OutputDirectory "BluRayMakerPro9000-$Version-Setup.msi"
    Copy-Item -LiteralPath $built -Destination $msiPath -Force
    Write-Host "msi: $msiPath"
}
