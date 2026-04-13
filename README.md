# ExplorerMax

A feature-rich UWP file manager for Windows 10/11, built with C# and XAML.

## Features

- **File browsing** — Navigate the full file system with breadcrumb path bar
- **File operations** — Copy, move, rename, delete with progress tracking
- **File preview** — Preview images, documents (Excel, PPT), and more
- **Hash calculator** — Compute file hashes (MD5, SHA, etc.)
- **WiFi sharing** — Share files over local network via built-in HTTP server and QR code
- **Files Locker** — Lock and protect files with a password
- **Search** — Fast indexed file search
- **Zip support** — Browse and extract archives
- **Multi-language** — English, Chinese (Simplified), Japanese, Arabic, Spanish

## Requirements

- Windows 10 version 1803 (build 17134) or later
- Visual Studio 2017+ with UWP workload
- Windows 10 SDK 17763

## Build

1. Open `ExplorerMax.sln` in Visual Studio
2. Restore NuGet packages
3. Build and deploy to your device or emulator

## Tech Stack

- UWP (Universal Windows Platform)
- C# / XAML
- [Windows Community Toolkit](https://github.com/CommunityToolkit/WindowsCommunityToolkit)
- [Restup](https://github.com/tkoopman/restup) — embedded HTTP server
- DocumentFormat.OpenXml — Office document support
- QRCoder — QR code generation

## License

MIT
