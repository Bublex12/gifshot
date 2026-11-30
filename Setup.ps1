param([switch]$PrepareOnly, [string]$ArchivePath)
$ErrorActionPreference = 'Stop'
$application = Join-Path $PSScriptRoot 'GifShot.exe'
if (-not (Test-Path -LiteralPath $application -PathType Leaf)) { throw 'GifShot.exe is missing. Extract the whole release archive first.' }
$engine = Join-Path $PSScriptRoot 'ffmpeg.exe'
if (-not (Test-Path -LiteralPath $engine -PathType Leaf)) {
    $downloadUrl = 'https://github.com/GyanD/codexffmpeg/releases/download/7.1/ffmpeg-7.1-essentials_build.zip'
    $expectedHash = 'FA7D4D7E795DB0E2503F49F105F46ED5852386F0CFDD819899BE3B65EBDE24FC'
    $temporaryRoot = Join-Path ([IO.Path]::GetTempPath()) ('GifShot-setup-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $temporaryRoot | Out-Null
    try {
        $downloadedArchive = Join-Path $temporaryRoot 'ffmpeg.zip'
        if ($ArchivePath) { $downloadedArchive = (Resolve-Path -LiteralPath $ArchivePath).Path }
        else {
            Write-Host 'Downloading the FFmpeg recording engine from GyanD/codexffmpeg...'
            [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
            Invoke-WebRequest -Uri $downloadUrl -OutFile $downloadedArchive -UseBasicParsing
        }
        if ((Get-FileHash -LiteralPath $downloadedArchive -Algorithm SHA256).Hash -ne $expectedHash) {
            throw 'FFmpeg checksum mismatch. The download was not installed; try downloading again.'
        }
        $unpacked = Join-Path $temporaryRoot 'unpacked'
        Expand-Archive -LiteralPath $downloadedArchive -DestinationPath $unpacked
        $vendorRoot = Join-Path $unpacked 'ffmpeg-7.1-essentials_build'
        $vendorEngine = Join-Path $vendorRoot 'bin/ffmpeg.exe'
        $vendorLicense = Join-Path $vendorRoot 'LICENSE'
        if (-not (Test-Path -LiteralPath $vendorEngine) -or -not (Test-Path -LiteralPath $vendorLicense)) { throw 'The FFmpeg archive is incomplete.' }
        $licenses = Join-Path $PSScriptRoot 'licenses'
        New-Item -ItemType Directory -Force -Path $licenses | Out-Null
        Copy-Item -LiteralPath $vendorLicense -Destination (Join-Path $licenses 'FFmpeg-LICENSE.txt') -Force
        Copy-Item -LiteralPath (Join-Path $vendorRoot 'README.txt') -Destination (Join-Path $licenses 'FFmpeg-README.txt') -Force
        Copy-Item -LiteralPath $vendorEngine -Destination $engine -Force
    }
    finally {
        $resolvedTemporaryRoot = [IO.Path]::GetFullPath($temporaryRoot)
        $temporaryPrefix = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
        if (-not $resolvedTemporaryRoot.StartsWith($temporaryPrefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Setup cleanup path escaped TEMP.' }
        Remove-Item -LiteralPath $resolvedTemporaryRoot -Recurse -Force
    }
}
if ($PrepareOnly) { Write-Host 'GifShot is ready.'; return }
& (Join-Path $PSScriptRoot 'Install-Autostart.ps1') -SourceDirectory $PSScriptRoot
Write-Host 'GifShot is running in the system tray. Press Ctrl + Shift + G to record.'
