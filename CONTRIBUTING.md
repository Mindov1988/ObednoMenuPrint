# Contributing

Thanks for your interest in improving **ObednoMenuPrint**. This app prints and emails the daily lunch menu
of one specific restaurant, so changes should keep it simple for the staff who use it every day.

## Reporting a problem or idea

[Open an issue](https://github.com/Mindov1988/ObednoMenuPrint/issues/new) and include:

- what you did, what you expected, and what happened instead;
- the app version (*Settings → Apps → Installed apps*, or the release you downloaded);
- for print or layout problems, a photo or screenshot of the page;
- for email problems, the error message. **Never post your SMTP password.**

Issues and pull requests can be in English or Bulgarian.

## Development setup

You need Windows and the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0). Visual Studio 2022 or VS Code is optional.

```powershell
git clone https://github.com/Mindov1988/ObednoMenuPrint.git
cd ObednoMenuPrint
dotnet build
dotnet run
```

A debug build never tries to install itself. Only the published single-file `.exe` does that.

### Checking your change

The project has no automated tests yet, so check changes by hand:

| What changed | How to check it |
|---|---|
| Loading dishes or selection rules (`MenuService.cs`) | Run the app and compare the table with [staratakushta.mymenu.bg](https://staratakushta.mymenu.bg/) |
| Page layout (`MenuRenderer.cs`) | `dotnet run -- --png menu.png` and open the image. Also try a long menu: it must still fit on one A4 page |
| PDF (`PdfExporter.cs`) | `dotnet run -- --pdf menu.pdf` and open it in a PDF viewer |
| Email (`MailService.cs`, `MailForms.cs`) | Use a test mailbox or a local SMTP catcher such as [smtp4dev](https://github.com/rnwood/smtp4dev). Set it up with **Ctrl+Shift+M**, then use *Send test email* or `--send-test` |
| Installer (`Installer.cs`) | `dotnet publish -c Release -o publish`, run `publish\ObednoMenuPrint.exe`, then check the shortcuts, the *Installed apps* entry, the update from an older version and the uninstall |

Printing needs a real printer, or the built-in *Microsoft Print to PDF* printer.

## Coding guidelines

- **Target**: .NET 9, WinForms, Windows only. Use nullable reference types and implicit usings, as the project already does.
- **Language**:
  - The user interface, the menu text and the messages are in **Bulgarian**, because the staff use the app in Bulgarian.
  - Code comments are mostly in Bulgarian. English is fine for new comments.
  - Identifiers (class, method and variable names) are in English.
- **Keep it small**:
  - Add a NuGet package only when it clearly saves work. `MailKit` is the only third-party dependency today.
  - Pin package versions exactly. Don't use wildcards like `9.0.*`, so every build uses the same versions.
- **The menu must fit on one A4 page** and print well in black and white.
- **No secrets in the repository.** Email settings live only in `%APPDATA%\ObednoMenuPrint\mail.json`, outside the repo.
- **Logo and name**: the restaurant's name and logo are not covered by the MIT license (see [LICENSE](LICENSE) and the README). Don't use them for anything other than this app.

## Pull requests

1. Fork the repository and create a branch from `main`, for example `fix/long-dish-names`.
2. Keep each pull request focused on one change.
3. Add a line under `## [Unreleased]` in [CHANGELOG.md](CHANGELOG.md), in the right group: *Added*, *Changed*, *Fixed* or *Removed*.
4. Update the README (both [English](README.md) and [Bulgarian](README.bg.md)) if the change affects how the app is used.
5. Make sure the **Build** check passes. GitHub Actions builds every pull request and attaches the installer as an artifact, so reviewers can try your change.
6. Include a screenshot for any change to the window or the printed page.

## Releases (maintainers)

1. Raise `<Version>` in `ObednoMenuPrint.csproj`. The installer compares versions to decide whether to update, so every release needs a higher number.
2. In `CHANGELOG.md`, move the `Unreleased` entries under a new `## [x.y.z] - YYYY-MM-DD` heading and update the links at the bottom.
3. Commit, then tag and push:

   ```powershell
   git tag -a vX.Y.Z -m "Обедно меню X.Y.Z"
   git push origin main vX.Y.Z
   ```

4. The workflow checks that the tag matches `<Version>`, builds `ObednoMenu-Setup.exe` and publishes the GitHub release.

## License

By contributing, you agree that your contributions are licensed under the [MIT License](LICENSE).
