namespace ObednoMenuPrint;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        // Помощен режим без прозорец: ObednoMenuPrint.exe --png menu.png  -> записва A4 картинка на менюто
        if (args.Length == 2 && args[0] == "--png")
        {
            ExportPngAsync(args[1]).GetAwaiter().GetResult();
            return;
        }
        // ObednoMenuPrint.exe --pdf menu.pdf  -> записва менюто като PDF (същия файл, който се праща по имейл)
        if (args.Length == 2 && args[0] == "--pdf")
        {
            var items = MenuService.LoadAsync("Обедно меню").GetAwaiter().GetResult();
            using var logo = MenuRenderer.LoadLogo();
            File.WriteAllBytes(args[1], PdfExporter.Create("Обедно меню", DateTime.Today, items, logo));
            return;
        }
        // ObednoMenuPrint.exe --send-test  -> изпраща менюто по имейл със запазените настройки (за проверка)
        if (args.Length == 1 && args[0] == "--send-test")
        {
            try
            {
                var s = MailSettings.Load();
                var items = MenuService.LoadAsync("Обедно меню").GetAwaiter().GetResult();
                using var logo = MenuRenderer.LoadLogo();
                var pdf = PdfExporter.Create("Обедно меню", DateTime.Today, items, logo);
                MailService.SendAsync(s, s.To, s.Cc, MailSettings.Fill(s.Subject, "Обедно меню", DateTime.Today),
                    MailSettings.Fill(s.Body, "Обедно меню", DateTime.Today), $"Obedno-menu-{DateTime.Today:yyyy-MM-dd}.pdf", pdf)
                    .GetAwaiter().GetResult();
            }
            catch (Exception ex) { Environment.ExitCode = 1; File.WriteAllText(Path.Combine(Path.GetTempPath(), "ObednoMenuPrint-send-error.txt"), ex.ToString()); }
            return;
        }

        ApplicationConfiguration.Initialize();
        if (Installer.HandleStartup(args)) return;
        Application.Run(new MainForm());
    }

    static async Task ExportPngAsync(string path)
    {
        var items = await MenuService.LoadAsync("Обедно меню");
        using var bmp = new Bitmap(1654, 2339); // A4 при 200 dpi
        bmp.SetResolution(200, 200);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.White);
        g.PageUnit = GraphicsUnit.Inch;
        g.PageScale = 0.01f; // 1/100 инча, като при принтера
        using var logo = MenuRenderer.LoadLogo();
        MenuRenderer.Draw(g, new RectangleF(79, 79, 827 - 158, 1169 - 158), "Обедно меню", DateTime.Today, items, logo);
        bmp.Save(path);
    }
}
