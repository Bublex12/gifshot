param([string]$FfmpegPath, [switch]$FrameworkDependent, [switch]$PublicPackage)
$ErrorActionPreference = 'Stop'
$projectRoot = $PSScriptRoot
$env:DOTNET_CLI_HOME = Join-Path $projectRoot '.dotnet'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
if (-not $PublicPackage -and -not $FfmpegPath) {
    $localFfmpeg = Join-Path $projectRoot 'tools/ffmpeg.exe'
    if (Test-Path -LiteralPath $localFfmpeg) { $FfmpegPath = $localFfmpeg }
    else { $FfmpegPath = (Get-Command ffmpeg -ErrorAction Stop).Source }
}
if (-not $PublicPackage -and -not (Test-Path -LiteralPath $FfmpegPath -PathType Leaf)) { throw 'FFmpeg executable not found.' }
$destination = Join-Path $projectRoot $(if ($PublicPackage) { 'dist/GifShot-Public' } else { 'dist/GifShot-Windows' })
dotnet publish (Join-Path $projectRoot 'src/GifShot/GifShot.csproj') -c Release -r win-x64 --self-contained (-not $FrameworkDependent).ToString().ToLowerInvariant() -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugSymbols=false -p:DebugType=None -p:NuGetAudit=false -o $destination
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
if (-not $PublicPackage) { Copy-Item -LiteralPath $FfmpegPath -Destination (Join-Path $destination 'ffmpeg.exe') -Force }
Copy-Item -LiteralPath (Join-Path $projectRoot 'README.md') -Destination $destination -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'THIRD-PARTY-NOTICES.md') -Destination $destination -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'LICENSE') -Destination $destination -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'Install-Autostart.ps1') -Destination $destination -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'Setup.ps1') -Destination $destination -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'Setup.cmd') -Destination $destination -Force
$licenses = Join-Path $destination 'licenses'
New-Item -ItemType Directory -Force -Path $licenses | Out-Null
Copy-Item -LiteralPath (Join-Path $projectRoot 'assets/runeicons/LICENSE') -Destination (Join-Path $licenses 'Runeicons-LICENSE.txt') -Force
$dotnetRoot = Split-Path (Get-Command dotnet).Source
Copy-Item -LiteralPath (Join-Path $dotnetRoot 'LICENSE.txt') -Destination (Join-Path $licenses 'DotNet-LICENSE.txt') -Force
Copy-Item -LiteralPath (Join-Path $dotnetRoot 'ThirdPartyNotices.txt') -Destination (Join-Path $licenses 'DotNet-ThirdPartyNotices.txt') -Force
if (-not $PublicPackage) {
    $ffmpegLicense = Join-Path (Split-Path (Split-Path $FfmpegPath)) 'LICENSE'
    if (Test-Path -LiteralPath $ffmpegLicense) { Copy-Item -LiteralPath $ffmpegLicense -Destination (Join-Path $licenses 'FFmpeg-LICENSE.txt') -Force }
}
$archive = Join-Path $projectRoot 'dist/GifShot-Windows-x64.zip'
$documentationImages = Join-Path $destination 'docs/images'
New-Item -ItemType Directory -Force -Path $documentationImages | Out-Null
Get-ChildItem -LiteralPath (Join-Path $projectRoot 'docs/images') -File | Copy-Item -Destination $documentationImages -Force
$packageItems = @(Get-ChildItem -LiteralPath $destination | Where-Object { $_.Name -notlike '*.pdb' })
if ($PublicPackage -and (Test-Path -LiteralPath (Join-Path $destination 'ffmpeg.exe'))) { throw 'Public package must not contain FFmpeg binaries.' }
Compress-Archive -LiteralPath $packageItems.FullName -DestinationPath $archive -Force -CompressionLevel Optimal
Write-Host "Ready: $destination/GifShot.exe"
Write-Host "Archive: $archive"
