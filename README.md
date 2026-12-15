# MD LightView

[![Release](https://img.shields.io/github/v/release/kreaton/MDLightView)](https://github.com/kreaton/MDLightView/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
![Windows](https://img.shields.io/badge/platform-Windows-lightgrey)
![.NET 10](https://img.shields.io/badge/.NET-10-lightgrey)
![WPF](https://img.shields.io/badge/UI-WPF-lightgrey)
[![GitHub stars](https://img.shields.io/github/stars/kreaton/MDLightView?style=flat&logo=github&color=yellow)](https://github.com/kreaton/MDLightView/stargazers)

⭐ If MD LightView earns a place on your machine, [star it on GitHub](https://github.com/kreaton/MDLightView). It's free, made by one developer, and stars are how other people find it.

**A light, tabbed Markdown viewer for Windows.**

Open as many Markdown files as you like, each in its own tab, by double-clicking them, dragging them onto the window or choosing **Open**. Documents render with tables, task lists, code highlighting and Mermaid diagrams, and they reload by themselves when the file changes on disk. Print them or save them as PDF.

MD LightView is based on [MDViewer](https://github.com/n-car/MDViewer) by Nicola Carpanese. His rendering pipeline, HTML sanitizing, Mermaid support and local link handling are the foundation of this app.

## Install

**[Download the installer](https://github.com/kreaton/MDLightView/releases/latest/download/MDLightView-win-Setup.exe)** and run it. If your PC doesn't have the .NET 10 Desktop Runtime yet, the installer adds it. The app also needs the Microsoft Edge WebView2 Runtime, which Windows 11 already has.

The installer isn't code-signed, so Windows may warn you about it. To continue, choose **More info → Run anyway**.

On first start the app asks whether it should open `.md` files when you double-click them. That's optional. You can switch it on or off later under **Settings → Markdown files**. If another app is already the default for `.md` files, Windows lets only you change that, so the app opens Windows' Default apps page for you.

The app checks for a newer version each time it starts, downloads it in the background and installs it when you close the app. To update right away, choose **About → Check for updates**. To remove the app, use **Settings → Apps → Installed apps** in Windows. Uninstalling also removes the `.md` association.

## Features

- Tabs: open many documents, reorder tabs by dragging, close with the × button, middle-click or Ctrl+W, reopen with Ctrl+Shift+T
- Drag and drop files or folders onto the window (or onto a preview) to open them in new tabs
- Local rendering with Markdig, or GitHub-Flavored Markdown through the GitHub API (asks before sending text to GitHub)
- Mermaid diagrams and code highlighting, bundled for offline use, with copy buttons on code blocks
- Links to other Markdown files open in a new tab; relative links and local images are resolved from the document's folder
- Web links open in your default browser
- Print and PDF export, with light diagrams even from a dark preview
- Auto-reload when a file changes on disk, keeping the scroll position
- Recent files, session restore, one window for all files
- Light, dark or Windows theme (Fluent), English, Italian or Danish interface
- Settings and About pages as tabs

| Key | Action |
| --- | --- |
| Ctrl+O | Open files |
| Ctrl+W, Ctrl+F4 | Close tab |
| Ctrl+Shift+T | Reopen closed tab |
| Ctrl+Tab, Ctrl+PgDn / PgUp | Next / previous tab |
| Ctrl+1 … 9 | Go to tab |
| F5, Ctrl+R | Reload |
| Alt+Left / Right | Back / forward within a tab |
| Ctrl+P | Print |
| Ctrl+E | Export PDF |
| Ctrl+, | Settings |
| F1 | About |

## Privacy

Markdig rendering stays on your PC. GitHub API rendering sends the document's text to GitHub, and the app asks before it does. Images from the internet load by default; switch that off in Settings to keep documents from contacting web servers when they open. The only other network traffic is the update check against this repository's releases.

Settings, the GitHub cache and WebView2's data are kept in `%LOCALAPPDATA%\MDLightView`.

## Build

```powershell
dotnet build MDLightView.slnx -c Release
dotnet test MDLightView.Tests
```

Every push to `main` builds, tests and publishes the next version as a GitHub release (`.github/workflows/release.yml`, which runs `MDLightView/BuildRelease.ps1` with [Velopack](https://velopack.io)). To build an installer locally without publishing, run `MDLightView\BuildRelease.ps1 -LocalOnly`. It needs the vpk tool at the same version as the Velopack package:

```powershell
dotnet tool install -g vpk --version 1.3.39-g8d2844f
```

[CHANGELOG.md](https://github.com/kreaton/MDLightView/blob/changelog/CHANGELOG.md) lists the commits in each release.

## Icon

`tools/make_icon.py` (Python with Pillow) regenerates `Resources/app.ico` and `Resources/app-512.png`.

## License

MIT, © 2026 Per Hejndorf. MDViewer is © 2025 Nicola Carpanese, also MIT. Third-party components are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
