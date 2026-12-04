# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project uses [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Versions 1.0.0–1.0.2 were built before the code moved to GitHub, so only 1.1.0 and later have tags and releases.

## [Unreleased]

### Added
- `CONTRIBUTING.md` with development setup, how to check changes by hand, coding guidelines and the release steps.

## [1.2.0] - 2026-12-04

The app itself works the same as in 1.1.0. This release adds automated builds, documentation and a license.

### Added
- GitHub Actions workflow that builds the single-file installer on every push and pull request to `main` and uploads it as an artifact.
- Automatic GitHub releases: pushing a `v*` tag checks it against `<Version>`, builds the installer and creates the release with `ObednoMenu-Setup.exe` attached.
- English README (the Bulgarian version is now `README.bg.md`), an app screenshot, a sample printed menu and badges.
- MIT license. The restaurant's name and logo are excluded.

### Changed
- `System.Security.Cryptography.ProtectedData` is pinned to `9.0.23` (was `9.0.*`), so every build uses the same version.

## [1.1.0] - 2026-12-04

### Added
- **Send by email**: the *Изпрати по имейл…* button emails the menu as a one-page A4 PDF to one or more recipients, with an editable subject and body.
- Hidden email settings window (**Ctrl+Shift+M**) with SMTP server, port, security, sender and default recipients, plus presets for Gmail, Outlook / Office 365, ABV.bg and Yahoo and a *send test email* button.
- The SMTP password is stored encrypted with Windows DPAPI, for the current user only.
- Command-line helpers `--pdf <file>` and `--send-test`.

## [1.0.2] - 2026-12-04

### Removed
- The made-up *ПРЕДЛОЖЕНИЯ НА ДЕНЯ* (suggestions of the day) section. Dishes placed directly in the lunch-menu category, without a subcategory, now go to the main dishes section.

## [1.0.1] - 2026-11-29

### Fixed
- Creating shortcuts failed on PCs where Windows Script Host is disabled. Shortcuts are now created with the built-in Windows `ShellLink` API.
- Because the shortcut step failed, the app was never registered in *Installed apps* and could not be uninstalled. Registration now runs first, and each install step reports its own warning instead of stopping the install.
- Running the setup file again asked to reinstall every time. It now opens the installed app when the same or a newer version is already installed, and asks only to update to a newer version.
- Uninstalling now closes the running app first and retries deleting its folder.

## [1.0.0] - 2026-11-26

### Added
- Windows app (.NET 9, WinForms) that loads the active dishes from the *ОБЕДНО МЕНЮ* (lunch menu) and *УИКЕНД ОБЕДНО МЕНЮ* (weekend lunch menu) categories of staratakushta.mymenu.bg.
- A4 black-and-white menu template with the tavern's logo: soups, salads, main dishes and desserts, with dot leaders. Text shrinks automatically so the menu fits on one page.
- Editable dish table (print checkbox, section, name, price) with a live print preview.
- Printing on A4 portrait in black and white.
- Selection rule: desserts are ticked only if they cost under €4 and are not *Сладолед топка* (ice-cream scoop).
- Self-installing single-file `.exe`, with no .NET or admin rights needed: desktop and Start menu shortcuts, an *Installed apps* entry and uninstall.

[Unreleased]: https://github.com/Mindov1988/ObednoMenuPrint/compare/v1.2.0...HEAD
[1.2.0]: https://github.com/Mindov1988/ObednoMenuPrint/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/Mindov1988/ObednoMenuPrint/releases/tag/v1.1.0
