# Third-party notices

**Markdown View** is © 2026 Per Hejndorf and is licensed under the [MIT License](LICENSE), except where stated below. This file lists the third-party components and assets it uses, each under its own licence. Licence texts and copyright notices are kept by the upstream projects at the *Source* links; where a licence requires its notice to travel with binaries, the upstream package already carries it, or the file ships next to the vendored copy.

_Last reviewed: 2026-12-15. Versions are the ones resolved in this repository at that date; Dependabot keeps them current, so check the project files for the exact version of a given release._

## Based on

| Project | Licence | Source | Modified |
|---|---|---|---|
| MDViewer, by Nicola Carpanese | MIT | [n-car/MDViewer](https://github.com/n-car/MDViewer) | Yes: rewritten for .NET 10 with tabs; its copyright notice is kept in [LICENSE](LICENSE) |

## Libraries included in the application

| Library | Version | Licence | Source | Modified |
|---|---|---|---|---|
| Markdig | 1.6.0 | BSD-2-Clause | [NuGet](https://www.nuget.org/packages/Markdig/1.6.0) · [source](https://github.com/xoofx/markdig) | No |
| Html Agility Pack | 1.13.1 | MIT | [NuGet](https://www.nuget.org/packages/HtmlAgilityPack/1.13.1) · [source](https://github.com/zzzprojects/html-agility-pack) | No |
| Microsoft.Web.WebView2 | 1.0.4402.50 | BSD-3-Clause-style (Microsoft WebView2 SDK licence) | [NuGet](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4402.50) · [source](https://aka.ms/webview) | No |
| Velopack | 1.3.39-g8d2844f | MIT | [NuGet](https://www.nuget.org/packages/Velopack/1.3.39-g8d2844f) · [source](https://github.com/velopack/velopack) | No |
| Mermaid (vendored in `MarkdownView/Assets/Mermaid`) | 12.4.1 | MIT | [mermaid-js/mermaid](https://github.com/mermaid-js/mermaid) | No |
| highlight.js (vendored in `MarkdownView/Assets/HighlightJs`) | 11.12.0 | BSD-3-Clause | [highlightjs/highlight.js](https://github.com/highlightjs/highlight.js) | No |

## Assets

| Asset | Licence | Notes |
|---|---|---|
| App icon (`MarkdownView/Resources/app.ico`) | MIT, as this repository | Made for this project, from `tools/logomd.svg` |
| Buy Me a Coffee button (`MarkdownView/Resources/bmc-button.png`) | Buy Me a Coffee brand asset | Used as a link to the author's page |

## Runtime requirements, not included

| Component | Licence | Source |
|---|---|---|
| .NET 10 Desktop Runtime | MIT | [dotnet.microsoft.com](https://dotnet.microsoft.com/download/dotnet/10.0); the installer adds it when missing |
| Microsoft Edge WebView2 Runtime | Microsoft software licence | [developer.microsoft.com](https://developer.microsoft.com/microsoft-edge/webview2/); part of Windows 11 |
