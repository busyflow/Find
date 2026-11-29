# Search for Windows (Unofficial Port)

An **unofficial, independent Windows port** of the [Search browser for macOS](https://github.com/driceroland/Search) by **driceroland / Office Commun**.

> **Disclaimer:** This project is an independent community port for Windows and is **not** affiliated with, endorsed by, or officially maintained by Office Commun or the original Search authors. All credit for the original design, philosophy, and macOS browser goes to [driceroland/Search](https://github.com/driceroland/Search).

## Highlights

- **Ultra-lightweight native Windows app (~290 KB):** Built with native WPF + Windows WebView2 — zero bundled Chromium or Electron bloat.
- **Native Blank New Tab (`warmBlank`):** Opens to ~17–30 MB RAM with zero background browser processes until you actually load a page.
- **Calm, distraction-free UI:** Vertical or horizontal tabs, floating `Ctrl+L` / `Ctrl+T` address bar with Site Search chips, Spaces, Split View, Peek previews, and Site Card controls.
- **Themeable Chrome:** Solid colour & Gradient Home backgrounds spread cleanly across the sidebar and top bar in a distinctive shade, plus a toggle between **macOS Traffic Lights (Left)** and **Windows (`— □ ×`, Right)** buttons.
- **Built-in Downloads Manager:** Dedicated `Ctrl+J` Downloads panel with live progress bars, persistent history, click-to-open, and Show in Explorer.
- **Smart Memory Governor:** Automatically sleeps idle tabs and trims background WebView2 memory while keeping active sites fast.

## Download & Install

1. Download **`Search-Setup.exe`** from the [Latest Release](https://github.com/busyflow/Search-Browser/releases/latest).
2. Run `Search-Setup.exe` — it installs to `%LOCALAPPDATA%\Programs\Search` and adds a Start Menu / Desktop shortcut.
3. **Windows SmartScreen note:** Because this free open-source installer is not signed with a paid code-signing certificate, Windows may show *"Windows protected your PC"*. Click **More info → Run anyway**, or inspect the full source code here and build it yourself with `.\build.ps1`.

## Building from Source

Requires Windows 10/11 with .NET Framework 4.x (`csc.exe`, built into Windows) and the Microsoft Edge WebView2 Runtime:

```powershell
.\build.ps1
```

## License

Released under the [MIT License](LICENSE), preserving the original MIT license and copyright notice from [driceroland/Search](https://github.com/driceroland/Search) (`Copyright (c) 2026 Office Commun`).
