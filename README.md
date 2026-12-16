# MD LightView

[![Release](https://img.shields.io/github/v/release/kreaton/MDLightView)](https://github.com/kreaton/MDLightView/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
![Windows](https://img.shields.io/badge/platform-Windows-lightgrey)
![.NET 10](https://img.shields.io/badge/.NET-10-lightgrey)
![WPF](https://img.shields.io/badge/UI-WPF-lightgrey)
[![GitHub stars](https://img.shields.io/github/stars/kreaton/MDLightView?style=flat&logo=github&color=yellow)](https://github.com/kreaton/MDLightView/stargazers)

⭐ If MD LightView earns a place on your machine, [star it on GitHub](https://github.com/kreaton/MDLightView). It's free, made by one developer, and stars are how other people find it.

**A light, tabbed Markdown viewer for Windows.**

Open as many Markdown files as you like, each in its own tab, by double-clicking them, dragging them onto the window or choosing **Open**. Documents render with tables, task lists, code highlighting and Mermaid diagrams, and they reload by themselves when the file changes on disk. Edit them in the built-in editor beside the preview or in your own editor, paste Markdown from the clipboard to start a new document, and print them or save them as PDF.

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
- Built-in editor (pencil button, Ctrl+Shift+E) that slides out beside the preview: the preview follows as you type, Ctrl+S saves and keeps the file's line endings and encoding, Ctrl+Shift+S saves as. Unsaved tabs are marked •, and the app asks before closing them
- Paste Markdown (clipboard button, Ctrl+V) to open it as a new, unsaved document; Save suggests a file name from its first heading. Markdown files copied in File Explorer open as tabs
- External editor button and F4 open the document in another program: Notepad by default, any program and arguments under **Settings → External editor**
- Auto-reload when a file changes on disk, keeping the scroll position
- Recent files, session restore, one window for all files
- Light, dark or Windows theme (Fluent), interface in ten languages with flags in the language list; **Restart now** switches language and keeps your tabs
- Settings and About pages as tabs

| Key | Action |
| --- | --- |
| Ctrl+O | Open files |
| Ctrl+W, Ctrl+F4 | Close tab |
| Ctrl+Shift+T | Reopen closed tab |
| Ctrl+V | New document from the clipboard |
| Ctrl+S, Ctrl+Shift+S | Save, save as |
| Ctrl+Shift+E | Show or hide the editor |
| Ctrl+Tab, Ctrl+PgDn / PgUp | Next / previous tab |
| Ctrl+1 … 9 | Go to tab |
| F5, Ctrl+R | Reload |
| Alt+Left / Right | Back / forward within a tab |
| F4 | Edit in external editor |
| Ctrl+P | Print |
| Ctrl+E | Export PDF |
| Ctrl+, | Settings |
| F1 | About |

## Languages

The interface is in English, Danish and Italian, plus German, Spanish, French, Dutch, Norwegian, Polish and Swedish. Those seven were translated by AI and are marked **AI** in the language list; corrections from native speakers are welcome. **Use Windows language** picks the one that matches Windows' display language, or English.

### Adding a language

The strings are not Windows resource files. Each language is one JSON file in `MDLightView/Languages`, named by its language code, that maps a key to its text. All files in that folder are built into the exe.

1. Copy `en.json` to `xx.json`, where `xx` is the language code Windows uses (`CultureInfo.TwoLetterISOLanguageName`, for example `fi` for Finnish), and translate the values. Keep `{0}`, `{1:F1}` and `{file}` as they are, and keep the `|` separators in the file-dialog filters. A key you leave out falls back to English.
2. Add the language to `LanguagePreference` in `Services/Settings.cs`. The name is stored in `settings.json`, so never rename an existing one.
3. Add a line to `Loc.Languages` in `Services/Loc.cs` with the code and the language's own name. Set `AiTranslated: true` if no native speaker has checked it.
4. Add the flag to `Views/Flags.cs`. Stripes take one line; see Danish or the Union Jack for crosses.

The tests in `MDLightView.Tests/LanguageTests.cs` fail if a file is missing a key, has one English doesn't, changes a placeholder, or has no flag.

## Privacy

Markdig rendering stays on your PC. GitHub API rendering sends the document's text to GitHub, and the app asks before it does. Images from the internet load by default; switch that off in Settings to keep documents from contacting web servers when they open. The only other network traffic is the update check against this repository's releases. The app reads the clipboard only when you paste.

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
