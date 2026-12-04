# Обедно меню – Старата Къща

[English](README.md) | **Български**

<p align="center"><img src="docs/sample-menu.png" alt="Примерно отпечатано обедно меню" width="420"></p>

Windows приложение (.NET 9, WinForms), което:

- чете активните ястия от категория „ОБЕДНО МЕНЮ“ (или „УИКЕНД ОБЕДНО МЕНЮ“) на staratakushta.mymenu.bg;
- подрежда ги в шаблон с логото: Супи, Салати, Основни ястия, Десерти;
- позволява редакция преди печат (отметка, име, цена, секция);
- печата на A4, портрет, черно-бяло;
- изпраща менюто като PDF по имейл.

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

## Помощни команди
- `ObednoMenuPrint.exe --pdf menu.pdf` – записва днешното меню като PDF
- `ObednoMenuPrint.exe --png menu.png` – записва картинка на менюто
- `ObednoMenuPrint.exe --send-test` – изпраща менюто със запазените имейл настройки
- `ObednoMenuPrint.exe --portable` – пуска програмата без инсталиране
