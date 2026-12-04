# Lunch Menu – Starata Kashta

[![Build](https://github.com/Mindov1988/ObednoMenuPrint/actions/workflows/build.yml/badge.svg)](https://github.com/Mindov1988/ObednoMenuPrint/actions/workflows/build.yml)
[![Latest release](https://img.shields.io/github/v/release/Mindov1988/ObednoMenuPrint?label=release)](https://github.com/Mindov1988/ObednoMenuPrint/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/Mindov1988/ObednoMenuPrint/total)](https://github.com/Mindov1988/ObednoMenuPrint/releases)
[![License: MIT](https://img.shields.io/github/license/Mindov1988/ObednoMenuPrint)](LICENSE)
[![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download/dotnet/9.0)
[![Platform: Windows](https://img.shields.io/badge/platform-Windows-0078D6?logo=windows&logoColor=white)](#installation)
[![Last commit](https://img.shields.io/github/last-commit/Mindov1988/ObednoMenuPrint)](https://github.com/Mindov1988/ObednoMenuPrint/commits/main)

**English** | [Български](README.bg.md)

A small Windows desktop app (.NET 9, WinForms) that prints and emails the daily lunch menu of
**Mehana "Starata Kashta"** (The Old House tavern) in Panagyurishte, Bulgaria.

It reads the active dishes straight from the restaurant's online menu
([staratakushta.mymenu.bg](https://staratakushta.mymenu.bg/), a WooCommerce shop),
lays them out on an A4 page with the tavern's logo, and lets staff print it or send it as a PDF.

![The app: dish table on the left, live A4 preview on the right](docs/app-screenshot.png)

## Features

- **Live data**: loads the in-stock dishes from the *ОБЕДНО МЕНЮ* (lunch menu) or *УИКЕНД ОБЕДНО МЕНЮ* (weekend lunch menu) category.
- **Ready-made layout**: soups, salads, main dishes and desserts, with dot leaders and prices; the text shrinks automatically so the menu always fits on one A4 page.
- **Edit before printing**: untick a dish, or change its name, price or section in the table. The preview updates immediately.
- **Print**: A4, portrait, black and white.
- **Email**: sends the same page as a PDF attachment to one or more recipients.
- **Self-installing**: a single `.exe`. It doesn't need .NET or admin rights.

<p align="center"><img src="docs/sample-menu.png" alt="Sample printed lunch menu" width="420"><br><em>The printed page (also the PDF that is emailed)</em></p>

### Selection rules

- Desserts are ticked only if they cost **under €4** and are not *Сладолед топка* (ice-cream scoop). See `MenuService.ApplySelectionRules`.
- A dish placed directly in the lunch-menu category, without a subcategory, goes to the main dishes section.

## Installation

1. Download `ObednoMenu-Setup.exe` from the [latest release](https://github.com/Mindov1988/ObednoMenuPrint/releases/latest).
2. Run it and answer **Yes** when asked to install.
3. The app is copied to `%LOCALAPPDATA%\Programs\ObednoMenuPrint`. You get shortcuts on the desktop and in the Start menu, and an entry in **Settings → Apps → Installed apps**, where you can uninstall it.

Running a newer `ObednoMenu-Setup.exe` offers to update the installed copy. Running the same version again just opens the app.

> The executable is not code-signed. If Windows SmartScreen shows *"Windows protected your PC"*, click **More info → Run anyway**.

## Email settings

The email settings window is hidden from regular users. Open it with **Ctrl+Shift+M** in the main window.

- Quick presets for Gmail, Outlook / Office 365, ABV.bg and Yahoo.
- Default recipients, CC, subject and body. `{меню}` (menu) and `{дата}` (date) are replaced automatically.
- A **Send test email** button.
- Settings are stored in `%APPDATA%\ObednoMenuPrint\mail.json`. The password is encrypted with Windows DPAPI for the current user only.

For Gmail, use an [app password](https://support.google.com/accounts/answer/185833), not your normal password.

## Building

Requires the [.NET 9 SDK](https://dotnet.microsoft.com/download) on Windows.

```powershell
dotnet build
dotnet run
```

Create the self-contained installer (a single file of about 50 MB):

```powershell
dotnet publish -c Release -o ..\Setup
```

The published `ObednoMenuPrint.exe` is the installer, so you can rename it to `ObednoMenu-Setup.exe`. Raise `<Version>` in `ObednoMenuPrint.csproj` for every release, because the installer uses it to decide whether to update.

### Continuous integration

[GitHub Actions](.github/workflows/build.yml) builds the installer on every push and pull request to `main`. Each run attaches `ObednoMenu-Setup.exe` as a downloadable artifact.

To publish a release, raise `<Version>`, commit, and push a matching tag:

```powershell
git tag v1.2.0
git push origin v1.2.0
```

The workflow checks that the tag matches `<Version>`, builds the installer and creates the GitHub release with `ObednoMenu-Setup.exe` attached.

## Command-line helpers

| Command | What it does |
|---|---|
| `ObednoMenuPrint.exe --pdf menu.pdf` | Saves today's lunch menu as a PDF |
| `ObednoMenuPrint.exe --png menu.png` | Saves today's lunch menu as an image |
| `ObednoMenuPrint.exe --send-test` | Emails today's menu using the saved settings |
| `ObednoMenuPrint.exe --portable` | Runs without installing |
| `ObednoMenuPrint.exe --uninstall` | Removes the installed app |

## Project structure

| File | Purpose |
|---|---|
| `MenuService.cs` | Reads categories and products from the WooCommerce Store API and applies the selection rules |
| `MenuRenderer.cs` | Draws the A4 menu template (used for preview, printing, PDF and PNG) |
| `MainForm.cs` | Main window: dish table, live preview, print and email buttons, hidden-settings shortcut |
| `PdfExporter.cs` | Writes the page as a one-page PDF, without third-party libraries |
| `MailService.cs` | Email settings (DPAPI-protected password) and sending via [MailKit](https://github.com/jstedfast/MailKit) |
| `MailForms.cs` | The email settings and *send by email* windows |
| `Installer.cs` | Self-install, update, shortcuts and uninstall, per user and without admin rights |

The menu text, categories and UI are in Bulgarian, because the app is made for the restaurant's staff.

## Changelog

See [CHANGELOG.md](CHANGELOG.md) for what changed in each version.

## Contributing

Bug reports, ideas and pull requests are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md) for how to set up, check and submit a change.

## License

The source code is released under the [MIT License](LICENSE).

The **Mehana "Starata Kashta" name and logo** (`logo.png`, `app.ico`, and the logo in `docs/sample-menu.png`) belong to the restaurant. The MIT License does not cover them. If you reuse this project for another venue, replace them with your own.
