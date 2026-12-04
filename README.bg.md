# Обедно меню – Старата Къща

[![Build](https://github.com/Mindov1988/ObednoMenuPrint/actions/workflows/build.yml/badge.svg)](https://github.com/Mindov1988/ObednoMenuPrint/actions/workflows/build.yml)
[![Последна версия](https://img.shields.io/github/v/release/Mindov1988/ObednoMenuPrint?label=%D0%B2%D0%B5%D1%80%D1%81%D0%B8%D1%8F)](https://github.com/Mindov1988/ObednoMenuPrint/releases/latest)
[![Изтегляния](https://img.shields.io/github/downloads/Mindov1988/ObednoMenuPrint/total?label=%D0%B8%D0%B7%D1%82%D0%B5%D0%B3%D0%BB%D1%8F%D0%BD%D0%B8%D1%8F)](https://github.com/Mindov1988/ObednoMenuPrint/releases)
[![Лиценз: MIT](https://img.shields.io/github/license/Mindov1988/ObednoMenuPrint?label=%D0%BB%D0%B8%D1%86%D0%B5%D0%BD%D0%B7)](LICENSE)
[![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download/dotnet/9.0)
[![Платформа: Windows](https://img.shields.io/badge/%D0%BF%D0%BB%D0%B0%D1%82%D1%84%D0%BE%D1%80%D0%BC%D0%B0-Windows-0078D6?logo=windows&logoColor=white)](#компилиране-и-инсталатор)
[![Последен комит](https://img.shields.io/github/last-commit/Mindov1988/ObednoMenuPrint?label=%D0%BF%D0%BE%D1%81%D0%BB%D0%B5%D0%B4%D0%B5%D0%BD%20%D0%BA%D0%BE%D0%BC%D0%B8%D1%82)](https://github.com/Mindov1988/ObednoMenuPrint/commits/main)

[English](README.md) | **Български**

![Приложението: таблица с ястията вляво, преглед на A4 листа вдясно](docs/app-screenshot.png)

Windows приложение (.NET 9, WinForms), което:

- чете активните ястия от категория „ОБЕДНО МЕНЮ“ (или „УИКЕНД ОБЕДНО МЕНЮ“) на staratakushta.mymenu.bg;
- подрежда ги в шаблон с логото: Супи, Салати, Основни ястия, Десерти;
- позволява редакция преди печат (отметка, име, цена, секция);
- печата на A4, портрет, черно-бяло;
- изпраща менюто като PDF по имейл.

<p align="center"><img src="docs/sample-menu.png" alt="Примерно отпечатано обедно меню" width="420"><br><em>Отпечатаният лист (същият е и PDF-ът, който се праща по имейл)</em></p>

## Правила за избор
- Десертите се отмятат само ако са под 4 € и не са „Сладолед топка“ (`MenuService.ApplySelectionRules`).
- Ястие без подкатегория отива в „Основни ястия“.

## Имейл настройки
Скрит прозорец: **Ctrl+Shift+M** в главния прозорец. Настройките се пазят в
`%APPDATA%\ObednoMenuPrint\mail.json`, паролата е криптирана (DPAPI, само за текущия потребител).

## Компилиране и инсталатор
```powershell
dotnet build
dotnet publish -c Release -o ..\Setup
```
Публикуваният `ObednoMenuPrint.exe` е самостоятелен (не изисква .NET) и се инсталира сам
в `%LOCALAPPDATA%\Programs\ObednoMenuPrint` с преки пътища и запис в „Инсталирани приложения“.
При нова версия вдигни `<Version>` в `ObednoMenuPrint.csproj`.

### Автоматичен build (GitHub Actions)
При всеки push и pull request към `main` [GitHub Actions](.github/workflows/build.yml) компилира програмата
и прикача `ObednoMenu-Setup.exe` към изпълнението (Actions → изпълнението → Artifacts).

Нов release: вдигни `<Version>`, комитни и качи таг със същия номер:
```powershell
git tag v1.2.0
git push origin v1.2.0
```
Workflow-ът проверява, че тагът съвпада с `<Version>`, прави Setup файла и създава release-а с него.

## Помощни команди
- `ObednoMenuPrint.exe --pdf menu.pdf` – записва днешното меню като PDF
- `ObednoMenuPrint.exe --png menu.png` – записва картинка на менюто
- `ObednoMenuPrint.exe --send-test` – изпраща менюто със запазените имейл настройки
- `ObednoMenuPrint.exe --portable` – пуска програмата без инсталиране

## Промени по версии
Какво е променено във всяка версия: [CHANGELOG.md](CHANGELOG.md) (на английски).

## Принос
Сигнали за проблеми, идеи и pull request-и са добре дошли, на български или английски.
Как се настройва, проверява и изпраща промяна: [CONTRIBUTING.md](CONTRIBUTING.md) (на английски).

## Лиценз
Кодът е с [лиценз MIT](LICENSE).

Името и логото на **Механа „Старата Къща“** (`logo.png`, `app.ico` и логото в `docs/sample-menu.png`) са собственост на ресторанта.
Лицензът MIT не важи за тях. Ако ползваш проекта за друго заведение, смени ги със свои.
