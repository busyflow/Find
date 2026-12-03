# Find for Windows

A small, fast, quiet native Windows x64 + WebView2 web browser (originally inspired by [driceroland/Search](https://github.com/driceroland/Search) for macOS).

## Highlights

- **Ultra-lightweight native Windows app:** Built with native WPF + Windows WebView2 — zero bundled Chromium or Electron bloat.
- **Native Blank New Tab (`warmBlank`):** Opens with ~10–30 MB RAM, a theme-tinted plush **FIND** wordmark, and zero background browser processes until you actually load a page.
- **Calm, distraction-free UI:** Vertical or horizontal tabs, floating `Ctrl+L` / `Ctrl+T` address bar with Site Search chips, per-workspace folders, Private Workspaces (`Ctrl+Shift+N`), Split View, Peek previews, and a toggleable Home button.
- **Built-in Find Shield:** High-speed O(1) ad, tracker, popunder, clickjack overlay, and redirect blocker — keeps YouTube fast and OAuth sign-ins working.
- **Themeable Chrome:** Solid colour & Gradient Home backgrounds spread cleanly across the sidebar, top bar, and New Tab wordmark, plus a toggle between **macOS Traffic Lights (Left)** and **Windows (`— □ ×`, Right)** buttons.
- **Built-in Downloads Manager:** Dedicated `Ctrl+J` Downloads panel with live progress bars, persistent history, click-to-open, and Show in Explorer.
- **Smart Memory Governor:** Automatically sleeps idle tabs and trims background WebView2 memory while keeping active sites fast.

## Download & Install

1. Download **`Find-Setup.exe`** from the [Latest Release](https://github.com/busyflow/Find/releases/latest).
2. Run `Find-Setup.exe` — it installs to `%LOCALAPPDATA%\Programs\Find`, upgrades any previous Search installation cleanly (preserving your settings, bookmarks, and saved passwords), and adds Start Menu & Desktop shortcuts.
3. **Windows SmartScreen note:** Because this free open-source installer is not signed with a paid code-signing certificate, Windows may show *"Windows protected your PC"*. Click **More info → Run anyway**, or inspect the full source code here and build it yourself with `.\build.ps1`.

## Building from Source

Requires Windows 10/11 with .NET Framework 4.x (`csc.exe`, built into Windows) and the Microsoft Edge WebView2 Runtime:

```powershell
.\build.ps1
```

## License

Released under the [MIT License](LICENSE), preserving the original MIT license and copyright notice (`Copyright (c) 2026 Office Commun`).
