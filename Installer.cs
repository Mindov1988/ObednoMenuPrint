using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using Microsoft.Win32;

namespace ObednoMenuPrint;

/// <summary>
/// Самоинсталиране: когато публикуваният .exe (напр. ObednoMenu-Setup.exe) се пусне от друго място,
/// той се копира в %LOCALAPPDATA%\Programs\ObednoMenuPrint, регистрира се в „Инсталирани приложения“
/// и прави преки пътища на работния плот и в менюто „Старт“. Не изисква администраторски права.
/// </summary>
static class Installer
{
    const string AppName = "Обедно меню – Старата Къща";
    const string ExeName = "ObednoMenuPrint.exe";
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\ObednoMenuPrint";

    static string InstallDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "ObednoMenuPrint");
    static string InstalledExe => Path.Combine(InstallDir, ExeName);
    static string DesktopLink => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk");
    static string StartMenuLink => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk");

    static bool _quiet;

    static DialogResult Ask(string text, string caption, MessageBoxButtons buttons) =>
        _quiet ? DialogResult.Yes : MessageBox.Show(text, caption, buttons, MessageBoxIcon.Question);

    static void Info(string text, string caption, MessageBoxIcon icon = MessageBoxIcon.Information)
    {
        if (!_quiet) MessageBox.Show(text, caption, MessageBoxButtons.OK, icon);
    }

    static string CurrentExe => Environment.ProcessPath!;
    static Version CurrentVersion => typeof(Installer).Assembly.GetName().Version ?? new Version(1, 0, 0);

    static Version? InstalledVersion()
    {
        if (!File.Exists(InstalledExe)) return null;
        var v = FileVersionInfo.GetVersionInfo(InstalledExe).FileVersion;
        return System.Version.TryParse(v, out var parsed) ? parsed : new Version(0, 0);
    }

    static bool IsRegistered()
    {
        using var key = Registry.CurrentUser.OpenSubKey(UninstallKey);
        return key != null;
    }

    /// <summary>
    /// Извиква се при стартиране. Връща true, ако тази програма трябва да спре
    /// (инсталирала се е / пуснала е инсталираното копие / деинсталирала се е).
    /// </summary>
    public static bool HandleStartup(string[] args)
    {
        _quiet = args.Contains("--quiet"); // без диалози (за автоматично инсталиране)
        if (args.Contains("--uninstall")) { Uninstall(); return true; }

        // Само публикуваният единичен .exe се самоинсталира (не и при работа от Visual Studio)
#pragma warning disable IL3000 // празен Location = единичен .exe – точно това проверяваме
        var isSingleFile = string.IsNullOrEmpty(typeof(Installer).Assembly.Location);
#pragma warning restore IL3000
        if (!isSingleFile || args.Contains("--portable")) return false;
        if (string.Equals(Path.GetFullPath(CurrentExe), Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase))
            return false; // работи инсталираното копие – просто отваряме програмата

        var installed = InstalledVersion();

        // Вече е инсталирана същата или по-нова версия (и инсталацията е завършена) -> отваряме нея, без въпроси
        if (installed != null && installed >= CurrentVersion && IsRegistered() && !_quiet)
        {
            Launch();
            return true;
        }

        var question = installed == null
            ? $"Да се инсталира ли „{AppName}“ на този компютър?\n\nЩе бъдат създадени преки пътища на работния плот и в менюто „Старт“."
            : $"„{AppName}“ вече е инсталирано.\n\nДа се обнови ли до версия {CurrentVersion.ToString(3)}?";
        var answer = Ask(question, "Инсталиране", MessageBoxButtons.YesNoCancel);
        if (answer == DialogResult.Cancel) return true;
        if (answer == DialogResult.No) return false; // пускаме без инсталиране

        try
        {
            var warnings = Install();
            var msg = $"Готово! „{AppName}“ е {(installed == null ? "инсталирано" : "обновено")}.";
            if (warnings.Count > 0)
                msg += "\n\nВнимание:\n• " + string.Join("\n• ", warnings) +
                       "\n\nПрограмата е инсталирана и може да се отвори от менюто „Старт“ или като пуснеш този файл отново.";
            else
                msg += "\n\nОтваряй го от иконата на работния плот.";
            Info(msg, "Инсталиране", warnings.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            if (!_quiet) Launch();
        }
        catch (Exception ex)
        {
            Info("Инсталирането не успя:\n" + ex.Message, "Инсталиране", MessageBoxIcon.Error);
            Environment.ExitCode = 1;
        }
        return true;
    }

    static void Launch() =>
        Process.Start(new ProcessStartInfo(InstalledExe) { UseShellExecute = true, WorkingDirectory = InstallDir });

    /// <summary>Инсталира. Хвърля грешка само ако не може да копира програмата; останалото връща като предупреждения.</summary>
    static List<string> Install()
    {
        var warnings = new List<string>();

        CloseRunningInstalled();

        Directory.CreateDirectory(InstallDir);
        File.Copy(CurrentExe, InstalledExe, overwrite: true);

        // 1) Регистрация в „Инсталирани приложения“ – първо, за да може винаги да се деинсталира
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(UninstallKey);
            key.SetValue("DisplayName", AppName);
            key.SetValue("DisplayVersion", CurrentVersion.ToString(3));
            key.SetValue("Publisher", "Старата Къща");
            key.SetValue("DisplayIcon", InstalledExe + ",0");
            key.SetValue("InstallLocation", InstallDir);
            key.SetValue("InstallDate", DateTime.Today.ToString("yyyyMMdd"));
            key.SetValue("UninstallString", $"\"{InstalledExe}\" --uninstall");
            key.SetValue("QuietUninstallString", $"\"{InstalledExe}\" --uninstall --quiet");
            key.SetValue("EstimatedSize", (int)(new FileInfo(InstalledExe).Length / 1024), RegistryValueKind.DWord);
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
        catch (Exception ex) { warnings.Add("не можа да се регистрира в „Инсталирани приложения“: " + ex.Message); }

        // 2) Преки пътища – всеки поотделно, грешка в единия не спира другия
        foreach (var (link, where) in new[] { (StartMenuLink, "менюто „Старт“"), (DesktopLink, "работния плот") })
        {
            try { CreateShortcut(link); }
            catch (Exception ex) { warnings.Add($"не можа да се създаде пряк път в {where}: {ex.Message}"); }
        }
        return warnings;
    }

    /// <summary>Затваря инсталираното копие, ако е отворено (за да може да се презапише/изтрие).</summary>
    static void CloseRunningInstalled()
    {
        foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(ExeName)))
        {
            if (p.Id == Environment.ProcessId) continue;
            try
            {
                if (string.Equals(p.MainModule?.FileName, InstalledExe, StringComparison.OrdinalIgnoreCase))
                {
                    p.CloseMainWindow();
                    if (!p.WaitForExit(5000)) p.Kill();
                    p.WaitForExit(3000);
                }
            }
            catch { /* нямаме достъп до процеса */ }
        }
    }

    static void Uninstall()
    {
        if (Ask($"Да се премахне ли „{AppName}“ от този компютър?", "Премахване", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

        CloseRunningInstalled();
        foreach (var link in new[] { DesktopLink, StartMenuLink })
            try { if (File.Exists(link)) File.Delete(link); } catch { }
        try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, throwOnMissingSubKey: false); } catch { }

        Info($"„{AppName}“ е премахнато.", "Премахване");

        // Работещият .exe не може да изтрие сам себе си – cmd изтрива папката, след като програмата излезе
        // (опитва до 15 пъти през 1 секунда, ако файлът е още зает)
        var d = InstallDir;
        Process.Start(new ProcessStartInfo("cmd.exe",
            $"/c for /l %i in (1,1,15) do (ping -n 2 127.0.0.1 >nul & rmdir /s /q \"{d}\" 2>nul & if not exist \"{d}\" exit /b 0)")
        {
            CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath()
        });
    }

    // ---------- Пряк път (.lnk) чрез вградения в Windows ShellLink (без Windows Script Host) ----------

    static void CreateShortcut(string linkPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(linkPath)!);
        var link = (IShellLinkW)new ShellLink();
        try
        {
            link.SetPath(InstalledExe);
            link.SetWorkingDirectory(InstallDir);
            link.SetIconLocation(InstalledExe, 0);
            link.SetDescription("Печат на обедното меню");
            ((IPersistFile)link).Save(linkPath, true);
        }
        finally
        {
            Marshal.FinalReleaseComObject(link);
        }
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    class ShellLink { }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cch, IntPtr pfd, int fFlags);
        void GetIDList(out IntPtr ppidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cch);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cch);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cch);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
        void GetHotkey(out short pwHotkey);
        void SetHotkey(short wHotkey);
        void GetShowCmd(out int piShowCmd);
        void SetShowCmd(int iShowCmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cch, out int piIcon);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);
        void Resolve(IntPtr hwnd, int fFlags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }
}
