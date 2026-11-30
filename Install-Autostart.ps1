param([string]$SourceDirectory = (Join-Path $PSScriptRoot 'dist/GifShot-Windows'))
$ErrorActionPreference = 'Stop'
$source = (Resolve-Path -LiteralPath $SourceDirectory).Path
$sourceExecutable = Join-Path $source 'GifShot.exe'
if (-not (Test-Path -LiteralPath $sourceExecutable -PathType Leaf)) { throw 'Build GifShot first with ./build.ps1.' }
if (-not (Test-Path -LiteralPath (Join-Path $source 'ffmpeg.exe') -PathType Leaf)) { throw 'ffmpeg.exe is missing from the package.' }
$installDirectory = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs/GifShot'
New-Item -ItemType Directory -Force -Path $installDirectory | Out-Null
$executable = Join-Path $installDirectory 'GifShot.exe'
# Stop only GifShot instances from this checkout or this install, so files/hotkeys can be updated.
$checkoutPrefix = [IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\') + '\'
foreach ($running in (Get-Process GifShot -ErrorAction SilentlyContinue)) {
    $runningPath = $running.Path
    if ($runningPath -and ($runningPath.Equals($executable, [StringComparison]::OrdinalIgnoreCase) -or $runningPath.StartsWith($checkoutPrefix, [StringComparison]::OrdinalIgnoreCase))) {
        Stop-Process -Id $running.Id -ErrorAction Stop
        $running.WaitForExit()
    }
}
Get-ChildItem -LiteralPath $source | Where-Object { $_.Name -notlike '*.pdb' } | Copy-Item -Destination $installDirectory -Recurse -Force
$startupDirectory = [Environment]::GetFolderPath('Startup')
$shortcutPath = Join-Path $startupDirectory 'GifShot.lnk'
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $executable
$shortcut.Arguments = '--tray'
$shortcut.WorkingDirectory = $installDirectory
$shortcut.Description = 'GifShot — запись GIF по Ctrl + Shift + G'
$shortcut.Save()
Start-Process -FilePath $executable -ArgumentList '--tray' -WindowStyle Hidden
Write-Host "Installed: $executable"
Write-Host "Autostart: $shortcutPath"
