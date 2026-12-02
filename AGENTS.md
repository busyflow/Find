# Search for Windows — Project Context (`AGENTS.md`)

An unofficial, ultra-lightweight native Windows x64 + WebView2 port of [driceroland/Search](https://github.com/driceroland/Search) (macOS).
Public repo: `https://github.com/busyflow/Search-Browser`

## Tech Stack & Compiler Rules
- **Language / UI:** C# + WPF (`.NET Framework 4.x`, compiled via `build.ps1` using `csc.exe`).
- **CRITICAL:** `csc.exe` uses **C# 5 syntax ONLY** — never use `?.`, `$"..."`, `out var`, `is Type var`, or `when`!
- **Web Engine:** Microsoft Edge WebView2 (`AreBrowserExtensionsEnabled = true`, `BackForwardCache` & `Prerender2` enabled).
- **Upstream Reference:** Shallow clone at `C:\Users\jacqu\AppData\Local\Temp\official-search` (if present).

## Key Files (`C:\Users\jacqu\SearchBrowser\`)
- `src/MainWindow.cs` — Main window, 36px notch-friendly top strip, traffic lights / Windows buttons, sidebar tabs & folders, `Ctrl+L`/`Ctrl+T` omnibox, native WPF Blank New Tab (`warmBlank`), live Download Card, `Ctrl+J` Downloads Manager, Vault drawer, `ApplyChromeThemeBrush()`, `RefreshChromeIconBrushes()`.
- `src/InternalPagesHtml.cs` — `search://settings` HTML/CSS/JS (General, Appearance, Themes + Atmosphere Presets, Tabs, Browsing, Spaces & Pins, Passwords, Privacy, Extensions, Keyboard & Mouse, About).
- `src/SetupWizardHtml.cs` — Optional Ardia-style 7-step onboarding (`search://setup`) with live mini-browser previews.
- `src/BrowserTab.cs` — WebView2 lifecycle, `NewWindowRequested` (OAuth popups vs. anti-popunder/ad-redirect blocking vs. download popups), `DownloadStarting`.
- `src/Shield.cs` — Ad, tracker, popunder, and anti-redirect blocker (keeps YouTube untouched/fast).
- `src/Palette.cs` — Dark mode (`#1C1C1C` / `#131313`) & Cool Blue-Slate Light mode (`#FCFCFE` / `#DFE4EC`) tokens.
- `src/Models.cs` — `AppPreferences`, `VaultLogin` (Windows DPAPI), `Store`.
- `src/Program.cs` — Per-user single-instance `Mutex` + named pipe (`OPEN <url>` / `ACTIVATE`) so external links open in the existing window.
- `src/CrxInstaller.cs` — Chrome Web Store `.crx` installer.
- `src/CleanLinkAndImporter.cs` — Tracking-param cleaner + 7-browser bookmark importer (Arc, Ardia, Opera GX, Chrome, Edge, Zen, Firefox, Brave, Opera).
- `InstallerSetup.cs` & `build.ps1` — Builds `Search.exe`, `Search-Portable.zip`, and `Search-Setup.exe`.

## Version Bump, Test & Release Workflow
Whenever shipping a change (current version: `0.0052`):
1. **Bump version** in all 3 files:
   - `src/MainWindow.cs` (`const string currentVersion = "0.00XX";`)
   - `src/InternalPagesHtml.cs` (`Search for Windows — v0.00XX`)
   - `InstallerSetup.cs` (`(v0.00XX)`)
2. **Build & Smoke Test:**
   ```powershell
   powershell -ExecutionPolicy Bypass -File "C:\Users\jacqu\SearchBrowser\smoke_test.ps1" -ExpectedVersion "0.00XX"
   ```
3. **Deploy locally:**
   - Stop `Search.exe`, copy `Search.exe` → `%LOCALAPPDATA%\Programs\Search\Search.exe`
   - Copy `Search-Setup.exe` & `Search-Portable.zip` → `C:\Users\jacqu\OneDrive\Desktop\`
4. **Git & GitHub Release:**
   - Commit & push to `main`, tag `v0.00XX`, and publish GitHub Release `v0.00XX` with both `Search-Setup.exe` and `Search-Portable.zip` (using token silently from `git credential fill` — never print tokens).
5. **Relaunch** `%LOCALAPPDATA%\Programs\Search\Search.exe`.
