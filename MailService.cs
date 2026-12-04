using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace ObednoMenuPrint;

/// <summary>Имейл настройки. Пазят се в %APPDATA%\ObednoMenuPrint\mail.json; паролата е криптирана за текущия потребител на Windows.</summary>
public class MailSettings
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    /// <summary>Auto, StartTls, SslOnConnect, None</summary>
    public string Security { get; set; } = "Auto";
    public string UserName { get; set; } = "";
    public string ProtectedPassword { get; set; } = "";
    public string FromAddress { get; set; } = "";
    public string FromName { get; set; } = "Механа Старата Къща";
    public string To { get; set; } = "";
    public string Cc { get; set; } = "";
    public string Subject { get; set; } = "{меню} – {дата}";
    public string Body { get; set; } = "Здравейте,\r\n\r\nВ прикачения файл е обедното меню за {дата}\r\n\r\nДобър апетит!\r\nМехана „Старата Къща“";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(FromAddress);

    static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ObednoMenuPrint");
    static string FilePath => Path.Combine(Dir, "mail.json");
    static readonly byte[] Entropy = Encoding.UTF8.GetBytes("ObednoMenuPrint.mail");

    public string GetPassword()
    {
        if (string.IsNullOrEmpty(ProtectedPassword)) return "";
        try
        {
            var bytes = ProtectedData.Unprotect(Convert.FromBase64String(ProtectedPassword), Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch { return ""; } // записана от друг потребител/компютър – трябва да се въведе отново
    }

    public void SetPassword(string password) =>
        ProtectedPassword = string.IsNullOrEmpty(password)
            ? ""
            : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(password), Entropy, DataProtectionScope.CurrentUser));

    public static MailSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<MailSettings>(File.ReadAllText(FilePath)) ?? new MailSettings();
        }
        catch { /* повреден файл – започваме на чисто */ }
        return new MailSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>Замества {меню} и {дата} в темата/текста.</summary>
    public static string Fill(string template, string menuTitle, DateTime date) =>
        template.Replace("{меню}", menuTitle, StringComparison.OrdinalIgnoreCase)
                .Replace("{дата}", date.ToString("d MMMM yyyy 'г.'", new CultureInfo("bg-BG")), StringComparison.OrdinalIgnoreCase);
}

public static class MailService
{
    public static async Task SendAsync(MailSettings s, string to, string cc, string subject, string body,
                                       string? attachmentName = null, byte[]? attachment = null, CancellationToken ct = default)
    {
        var msg = new MimeMessage();
        msg.From.Add(new MailboxAddress(s.FromName, s.FromAddress.Trim()));
        AddAll(msg.To, to);
        AddAll(msg.Cc, cc);
        if (msg.To.Count == 0 && msg.Cc.Count == 0) throw new InvalidOperationException("Няма въведен получател.");
        msg.Subject = subject;

        var builder = new BodyBuilder { TextBody = body };
        if (attachment != null && attachmentName != null)
            builder.Attachments.Add(attachmentName, attachment, new ContentType("application", "pdf"));
        msg.Body = builder.ToMessageBody();

        using var client = new SmtpClient { Timeout = 30000 };
        var security = s.Security switch
        {
            "StartTls" => SecureSocketOptions.StartTls,
            "SslOnConnect" => SecureSocketOptions.SslOnConnect,
            "None" => SecureSocketOptions.None,
            _ => SecureSocketOptions.Auto,
        };
        await client.ConnectAsync(s.Host.Trim(), s.Port, security, ct);
        if (!string.IsNullOrWhiteSpace(s.UserName))
            await client.AuthenticateAsync(s.UserName.Trim(), s.GetPassword(), ct);
        await client.SendAsync(new SendRequest(msg), ct);
        await client.DisconnectAsync(true, ct);
    }

    /// <summary>Получатели, разделени със запетая, точка и запетая или нов ред.</summary>
    static void AddAll(InternetAddressList list, string addresses)
    {
        foreach (var a in addresses.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!MailboxAddress.TryParse(a, out var mb))
                throw new FormatException($"Невалиден имейл адрес: {a}");
            list.Add(mb);
        }
    }
}
