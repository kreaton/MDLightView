# Markdown View

[![Release](https://img.shields.io/github/v/release/kreaton/MarkdownView)](https://github.com/kreaton/MarkdownView/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
![Windows](https://img.shields.io/badge/platform-Windows-lightgrey)
![.NET 10](https://img.shields.io/badge/.NET-10-lightgrey)
![WPF](https://img.shields.io/badge/UI-WPF-lightgrey)
[![GitHub stars](https://img.shields.io/github/stars/kreaton/MarkdownView?style=flat&logo=github&color=yellow)](https://github.com/kreaton/MarkdownView/stargazers)

⭐ If Markdown View earns a place on your machine, [star it on GitHub](https://github.com/kreaton/MarkdownView) — it's free, made by one developer, and stars are how other people find it. I'd also be grateful if you <a href="https://www.buymeacoffee.com/phejndorf"><img src="https://img.shields.io/badge/buy%20me%20a%20coffee-FFDD00?style=flat&logo=buymeacoffee&logoColor=black" alt="buy me a coffee ☕" align="top"></a> to show your appreciation.

⬇️ **[Download the installer](https://github.com/kreaton/MarkdownView/releases/latest/download/MarkdownView-win-Setup.exe)** · [How to install](#install)

![Markdown View showing a recipe with a table, a flow diagram, a task list and code, with two more documents in tabs](images/screenshot.png)

**A light, tabbed Markdown viewer for Windows.**

Open as many Markdown files as you like, each in its own tab, by double-clicking them, dragging them onto the window or choosing **Open**. Documents render with tables, task lists, code highlighting and Mermaid diagrams, and they reload by themselves when the file changes on disk. Edit them in the built-in editor beside the preview or in your own editor, paste Markdown from the clipboard to start a new document, and print them or save them as PDF.

Markdown View is based on [MDViewer](https://github.com/n-car/MDViewer) by Nicola Carpanese. His rendering pipeline, HTML sanitizing, Mermaid support and local link handling are the foundation of this app.

## Install

**[Download the installer](https://github.com/kreaton/MarkdownView/releases/latest/download/MarkdownView-win-Setup.exe)** and run it. If your PC doesn't have the .NET 10 Desktop Runtime yet, the installer adds it. The app also needs the Microsoft Edge WebView2 Runtime, which Windows 11 already has.

The installer isn't code-signed and not many people have downloaded it yet, so expect warnings along the way.

The [illustrated install guide](https://kreaton.github.io/WindowsApps/#install) shows each step, and also covers [other blockers](https://kreaton.github.io/WindowsApps/#blocked) such as Smart App Control, antivirus and work PCs.

**You only need to install it once: the app updates itself.** It checks for a newer version each time it starts, downloads it in the background and installs it when you close the app.

On first start the app asks whether it should open `.md` files when you double-click them. That's optional. You can switch it on or off later under **Settings → Markdown files**. If another app is already the default for `.md` files, Windows lets only you change that, so the app opens Windows' Default apps page for you.

Uninstalling the app also removes the `.md` association.

## What it does

- Tabs: open many documents, reorder tabs by dragging, close with the × button, middle-click or Ctrl+W, reopen with Ctrl+Shift+T
- Drag and drop files or folders onto the window (or onto a preview) to open them in new tabs
- Local rendering with Markdig, or GitHub-Flavored Markdown through the GitHub API (asks before sending text to GitHub)
- Mermaid diagrams and code highlighting, bundled for offline use, with copy buttons on code blocks
- Links to other Markdown files open in a new tab; relative links and local images are resolved from the document's folder
- Web links open in your default browser
- Print and PDF export, with light diagrams even from a dark preview
- Built-in editor (pane button, Ctrl+Shift+E) that slides out beside the preview: the preview follows as you type, Ctrl+S saves and keeps the file's line endings and encoding, Ctrl+Shift+S saves as. Unsaved tabs are marked •, and the app asks before closing them
- Paste Markdown (clipboard button, Ctrl+V) to open it as a new, unsaved document; Save suggests a file name from its first heading. Markdown files copied in File Explorer open as tabs
- External editor button and F4 open the document in another program: Notepad by default, any program and arguments under **Settings → External editor**
- Auto-reload when a file changes on disk, keeping the scroll position
- Recent files, session restore (closing the window asks which tabs to keep for next time), one window for all files
- Light, dark or Windows theme (Fluent), interface in ten languages with flags in the language list; **Restart now** switches language and keeps your tabs
- Settings and About pages as tabs

## Keyboard shortcuts

| Key | Action |
| --- | --- |
| Ctrl+O | Open files |
| Ctrl+W, Ctrl+F4 | Close tab |
| Ctrl+Shift+W | Close other tabs or all tabs (asks which) |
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

The strings are not Windows resource files. Each language is one JSON file in `MarkdownView/Languages`, named by its language code, that maps a key to its text. All files in that folder are built into the exe.

1. Copy `en.json` to `xx.json`, where `xx` is the language code Windows uses (`CultureInfo.TwoLetterISOLanguageName`, for example `fi` for Finnish), and translate the values. Keep `{0}`, `{1:F1}` and `{file}` as they are, and keep the `|` separators in the file-dialog filters. A key you leave out falls back to English.
2. Add the language to `LanguagePreference` in `Services/Settings.cs`. The name is stored in `settings.json`, so never rename an existing one.
3. Add a line to `Loc.Languages` in `Services/Loc.cs` with the code and the language's own name. Set `AiTranslated: true` if no native speaker has checked it.
4. Add the flag to `Views/Flags.cs`. Stripes take one line; see Danish or the Union Jack for crosses.

The tests in `MarkdownView.Tests/LanguageTests.cs` fail if a file is missing a key, has one English doesn't, changes a placeholder, or has no flag.

## Good to know

- The grey bar at the top holds the tools: **Open**, **Recent** and **Reload**; then the editor pane, **Paste**, **Save** and the external editor (pencil); then **Print** and **PDF**. At its right are the renderer, **Settings** and **About**. The open documents are tabs in the strip below it.
- Markdig rendering stays on your PC. GitHub API rendering sends the document's text to GitHub, and the app asks before it does.
- Images from the internet load by default; switch that off in Settings to keep documents from contacting web servers when they open.
- The only other network traffic is the update check against this repository's releases. The app reads the clipboard only when you paste.
- Settings, the GitHub cache and WebView2's data are kept in `%LOCALAPPDATA%\MarkdownView`.
- The version is shown in **About**, with the build time and commit.

## Credits

Made by Per Hejndorf, with Claude (Anthropic). **About** lists the libraries too.

- [MDViewer](https://github.com/n-car/MDViewer) by Nicola Carpanese (MIT): the rendering pipeline, HTML sanitizing, Mermaid support and local link handling this app is built on
- [Markdig](https://github.com/xoofx/markdig) by Alexandre Mutel (BSD-2-Clause), for local rendering
- [Html Agility Pack](https://github.com/zzzprojects/html-agility-pack) (MIT), for sanitizing the HTML
- [Mermaid](https://github.com/mermaid-js/mermaid) (MIT) and [highlight.js](https://github.com/highlightjs/highlight.js) (BSD-3-Clause), bundled for offline use
- WebView2 by Microsoft, for the preview
- [Velopack](https://velopack.io), for installs and updates

© 2026 Per Hejndorf

---

## For developers

The app is built with WPF on .NET 10. The preview is WebView2, Markdown is rendered with Markdig (or the GitHub API), and installs and updates use Velopack.

| Folder | What's there |
|---|---|
| `MainWindow` | Title bar with the tools, tab strip, keyboard shortcuts, session restore, paste |
| `Views/DocumentView` | One tab: the preview, the built-in editor pane, save, reload, back and forward |
| `Views/SettingsView`, `AboutView` | The Settings and About tabs |
| `Views/TabChip`, `Flags`, `Icons` | Tab headers, the flags in the language list, the save icon |
| `Rendering/` | Markdig and GitHub rendering with its cache, HTML sanitizing, the page template and the local server the preview loads from |
| `Preview/` | The preview page's CSS and script: code highlighting, copy buttons, Mermaid, links |
| `Services/` | Settings, languages (`Loc`), theme, recent files, the external editor, file association, single instance, background updates |
| `Languages/` | One JSON file per interface language, built into the exe |
| `Assets/` | Mermaid and highlight.js, bundled |
| `MarkdownView.Tests` | xUnit tests: rendering, languages, file names |
| `tools/logomd.svg`, `tools/logomd.ico` | The app icon; `Resources/app.ico` and `Resources/app-512.png` are made from them |

### Build and run

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). You can also open `MarkdownView.slnx` in a Visual Studio version that supports .NET 10.

```powershell
dotnet build MarkdownView.slnx
```

```powershell
dotnet test MarkdownView.Tests
```

### Releases

Every push to `main` builds, tests and publishes the next version as a GitHub release (`.github/workflows/release.yml`, which runs `MarkdownView/BuildRelease.ps1` with [Velopack](https://velopack.io)). To push without releasing, add `[skip ci]` to the commit message. To build an installer locally without publishing, run `MarkdownView\BuildRelease.ps1 -LocalOnly`. It needs the vpk tool at the same version as the Velopack package:

```powershell
dotnet tool install -g vpk --version 1.3.39-g8d2844f
```

The repository must stay public, because the update check reads its releases without logging in.

### Versioning

`BuildRelease.ps1` continues from the latest GitHub release and passes the version to the build; local builds are 1.0.0. The .NET SDK adds the git commit, and [`Directory.Build.props`](Directory.Build.props) stamps the build time.

## Changelog

See [CHANGELOG.md](https://github.com/kreaton/MarkdownView/blob/changelog/CHANGELOG.md) for what changed in each release. It is rebuilt from the commit history after every release (`.github/workflows/changelog.yml`).

## License & Authorship

This project is distributed under the terms of the [MIT License](LICENSE). MDViewer is © 2025 Nicola Carpanese, also MIT; its notice is kept in [LICENSE](LICENSE).

**AI authorship note:** Most of the source code in this repository was generated with AI coding agents (Claude Code), under my direction and review. Purely AI-generated material may not be eligible for copyright protection in some jurisdictions. To the extent any part of this project is protected by copyright, it is licensed under the MIT License, and the license's warranty and liability disclaimers apply to the project as a whole.

<!-- notices:start -->
### Independent development

Markdown View is an independent, personal project developed by Per Hejndorf. It is not affiliated with, endorsed by or sponsored by Microsoft, GitHub or any other rights holder. Product names and logos are trademarks of their respective owners and are used only to identify the services and tools the project works with.

### Third-party notices and asset provenance

[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) lists every third-party library and service the project uses, with version, licence, source and whether it was modified. It also records where the icon and images came from and how they are licensed.
<!-- notices:end -->
