param([Parameter(Mandatory = $true)][string]$ValidArchive)
$ErrorActionPreference = 'Stop'
$validArchivePath = (Resolve-Path -LiteralPath $ValidArchive).Path
$setupSource = Join-Path (Split-Path $PSScriptRoot) 'Setup.ps1'
if (-not (Test-Path -LiteralPath $setupSource)) { throw 'Setup.ps1 is missing.' }
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('GifShot-setup-tests-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testRoot | Out-Null
try {
    Copy-Item -LiteralPath $setupSource -Destination $testRoot
    $setup = Join-Path $testRoot 'Setup.ps1'
    $missingExeRejected = $false
    try { & $setup -PrepareOnly -ArchivePath $validArchivePath }
    catch { $missingExeRejected = $_.Exception.Message -like '*GifShot.exe*' }
    if (-not $missingExeRejected) { throw 'Missing application was not rejected.' }
    Write-Host 'PASS: Missing application is rejected before download'

    [IO.File]::WriteAllText((Join-Path $testRoot 'GifShot.exe'), 'Test placeholder; never executed')
    $invalidArchive = Join-Path $testRoot 'invalid.zip'
    [IO.File]::WriteAllText($invalidArchive, 'Not the official archive')
    $checksumRejected = $false
    try { & $setup -PrepareOnly -ArchivePath $invalidArchive }
    catch { $checksumRejected = $_.Exception.Message -like '*checksum*' }
    if (-not $checksumRejected) { throw 'Modified archive was not rejected.' }
    if (Test-Path -LiteralPath (Join-Path $testRoot 'ffmpeg.exe')) { throw 'Failed setup left an executable behind.' }
    Write-Host 'PASS: Modified download is rejected before extracting executable'

    & $setup -PrepareOnly -ArchivePath $validArchivePath
    $engine = Join-Path $testRoot 'ffmpeg.exe'
    if (-not (Test-Path -LiteralPath $engine)) { throw 'FFmpeg was not prepared.' }
    $signature = [IO.File]::ReadAllBytes($engine)
    if ($signature[0] -ne 77 -or $signature[1] -ne 90) { throw 'Extracted engine is not a Windows executable.' }
    if (-not (Test-Path -LiteralPath (Join-Path $testRoot 'licenses/FFmpeg-LICENSE.txt'))) { throw 'Vendor license was not retained.' }
    Write-Host 'PASS: Official archive prepares executable and vendor license'
    # A prepared directory works again without any network request or installation.
    & $setup -PrepareOnly -ArchivePath $invalidArchive
    Write-Host 'PASS: Repeating setup uses the already prepared engine'
}
finally {
    $resolvedTestRoot = [IO.Path]::GetFullPath($testRoot)
    $temporaryPrefix = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
    if (-not $resolvedTestRoot.StartsWith($temporaryPrefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Test cleanup path escaped TEMP.' }
    Remove-Item -LiteralPath $resolvedTestRoot -Recurse -Force
}
