# Third-party components

## Runeicons — Apache 2.0

The outline artwork in GifShot uses `playback-video` and `code-copy` from [Runeicons](https://github.com/Runeicons/runeicons). Copyright 2026 Rune Icons Team. The original SVGs and upstream license are retained in `assets/runeicons`; runtime WPF geometry is transcribed from those SVGs with application-specific styling. Only icon artwork is used, not the Runeicons website or its UI components.

The release package includes the upstream license in `licenses/Runeicons-LICENSE.txt`.

## FFmpeg — separately downloaded GPLv3 executable

The public GifShot archive does **not** redistribute FFmpeg binaries. On first installation, `Setup.ps1` downloads the unmodified FFmpeg 7.1 essentials Windows archive directly from [GyanD/codexffmpeg](https://github.com/GyanD/codexffmpeg/releases/tag/7.1), verifies its pinned SHA-256 and copies the executable and the vendor's license locally. FFmpeg runs as a separate process; GifShot does not link to its libraries.

- [Official Windows build information, licenses and source references](https://www.gyan.dev/ffmpeg/builds/)
- [FFmpeg 7.1 source](https://ffmpeg.org/releases/ffmpeg-7.1.tar.xz)
- [FFmpeg license information](https://ffmpeg.org/legal.html)

The default local developer build can optionally bundle a user-provided FFmpeg. Public redistributors of such bundles must meet the license terms of their exact FFmpeg build and dependencies, including corresponding-source obligations.

## Microsoft .NET 10

Self-contained GifShot releases include .NET runtime and Windows Desktop runtime components. Microsoft .NET is primarily MIT-licensed with separately licensed third-party components. The release includes the SDK-provided license and third-party notices in `licenses/DotNet-LICENSE.txt` and `licenses/DotNet-ThirdPartyNotices.txt`.

Upstream source: [dotnet/runtime](https://github.com/dotnet/runtime), [dotnet/wpf](https://github.com/dotnet/wpf), [dotnet/winforms](https://github.com/dotnet/winforms).
