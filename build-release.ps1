param(
    [string]$Dotnet = "dotnet",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$sourceRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$releaseRoot = Join-Path $sourceRoot "Release"
$publishRoot = Join-Path $sourceRoot "publish4"
$portableRoot = Join-Path $releaseRoot "Portable"
$installerRoot = Join-Path $releaseRoot "Installer"
$launcherProject = Join-Path $sourceRoot "ZavClient\ZavClient.csproj"
$installerProject = Join-Path $sourceRoot "ZavClientInstaller\ZavClientInstaller.csproj"

Remove-Item $publishRoot, $portableRoot, $installerRoot -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $publishRoot, $portableRoot, $installerRoot | Out-Null

Write-Host "Publishing launcher..."
& $Dotnet publish $launcherProject -c $Configuration -r win-x64 --self-contained true -p:PublishSingleFile=true -o $publishRoot --nologo -v:minimal
if ($LASTEXITCODE -ne 0) { throw "Launcher publish failed." }

Copy-Item (Join-Path $publishRoot "ZavClient.exe") (Join-Path $portableRoot "ZavClient.exe") -Force
Copy-Item (Join-Path $sourceRoot "README.md") (Join-Path $portableRoot "README-ZavClient.txt") -Force
Compress-Archive -Path (Join-Path $portableRoot "*") -DestinationPath (Join-Path $releaseRoot "ZavClient-Portable.zip") -Force

Write-Host "Building installer..."
& $Dotnet publish $installerProject -c $Configuration -r win-x64 --self-contained true -p:PublishSingleFile=true -o $installerRoot --nologo -v:minimal
if ($LASTEXITCODE -ne 0) { throw "Installer publish failed." }

Get-ChildItem $releaseRoot -Recurse -File | ForEach-Object {
    $hash = Get-FileHash $_.FullName -Algorithm SHA256
    "{0}`t{1}" -f $_.FullName.Substring($releaseRoot.Length + 1), $hash.Hash
}
