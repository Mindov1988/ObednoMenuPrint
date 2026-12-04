namespace ObednoMenuPrint;

/// <summary>Скритият прозорец с имейл настройките (отваря се с Ctrl+Shift+M).</summary>
public class MailSettingsForm : Form
{
    readonly ComboBox _preset = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    readonly TextBox _host = new() { Width = 260 };
    readonly NumericUpDown _port = new() { Minimum = 1, Maximum = 65535, Width = 90 };
    readonly ComboBox _security = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    readonly TextBox _user = new() { Width = 360 };
    readonly TextBox _password = new() { Width = 360, UseSystemPasswordChar = true };
    readonly TextBox _fromAddress = new() { Width = 360 };
    readonly TextBox _fromName = new() { Width = 360 };
    readonly TextBox _to = new() { Width = 460, Height = 60, Multiline = true, ScrollBars = ScrollBars.Vertical };
    readonly TextBox _cc = new() { Width = 460 };
    readonly TextBox _subject = new() { Width = 460 };
    readonly TextBox _body = new() { Width = 460, Height = 120, Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true };
    readonly Button _test = new() { Text = "Изпрати тестов имейл", AutoSize = true };
    readonly Button _save = new() { Text = "Запази", AutoSize = true };
    readonly Button _cancel = new() { Text = "Отказ", AutoSize = true, DialogResult = DialogResult.Cancel };

    static readonly (string Name, string Value)[] SecurityOptions =
    [
        ("Автоматично", "Auto"), ("STARTTLS (порт 587)", "StartTls"), ("SSL/TLS (порт 465)", "SslOnConnect"), ("Без криптиране", "None"),
    ];
    static readonly (string Name, string Host, int Port, string Security)[] Presets =
    [
        ("— избери доставчик —", "", 0, ""),
        ("Gmail", "smtp.gmail.com", 587, "StartTls"),
        ("Outlook / Hotmail / Office 365", "smtp.office365.com", 587, "StartTls"),
        ("ABV.bg", "smtp.abv.bg", 465, "SslOnConnect"),
        ("Yahoo", "smtp.mail.yahoo.com", 465, "SslOnConnect"),
    ];

    public MailSettingsForm(MailSettings s)
    {
        Text = "Имейл настройки";
        Font = new Font("Segoe UI", 10f);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
        CancelButton = _cancel;

        _preset.Items.AddRange(Presets.Select(p => (object)p.Name).ToArray());
        _preset.SelectedIndex = 0;
        _preset.SelectedIndexChanged += (_, _) =>
        {
            var p = Presets[_preset.SelectedIndex];
            if (p.Port == 0) return;
            _host.Text = p.Host; _port.Value = p.Port;
            _security.SelectedIndex = Array.FindIndex(SecurityOptions, o => o.Value == p.Security);
        };
        _security.Items.AddRange(SecurityOptions.Select(o => (object)o.Name).ToArray());

        var t = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Padding = new Padding(12), Dock = DockStyle.Fill };
        void Row(string label, Control c, string? hint = null)
        {
            t.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left | AnchorStyles.Top, Padding = new Padding(0, 6, 10, 0) });
            if (hint == null) { t.Controls.Add(c); return; }
            var f = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, Margin = Padding.Empty };
            f.Controls.Add(c);
            f.Controls.Add(new Label { Text = hint, AutoSize = true, ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8.5f), MaximumSize = new Size(470, 0) });
            t.Controls.Add(f);
        }
        void Header(string text)
        {
            var l = new Label { Text = text, AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold), Padding = new Padding(0, 10, 0, 2) };
            t.Controls.Add(l); t.SetColumnSpan(l, 2);
        }

        Header("Пощенски сървър (SMTP)");
        Row("Доставчик:", _preset, "Попълва сървъра и порта. При Gmail паролата трябва да е „парола за приложение“ (App password), не обикновената.");
        Row("Сървър:", _host);
        Row("Порт:", _port);
        Row("Защита:", _security);
        Row("Потребител:", _user, "Обикновено целият имейл адрес.");
        Row("Парола:", _password, "Пази се криптирана само за този потребител на Windows.");
        Header("Подател");
        Row("Имейл:", _fromAddress);
        Row("Име:", _fromName);
        Header("Писмо по подразбиране");
        Row("До:", _to, "Няколко адреса – разделени със запетая или на нов ред.");
        Row("Копие (CC):", _cc);
        Row("Тема:", _subject, "{меню} и {дата} се заместват автоматично.");
        Row("Текст:", _body);

        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, Margin = new Padding(0, 10, 0, 0) };
        buttons.Controls.AddRange([_cancel, _save, _test]);
        t.Controls.Add(new Label()); t.Controls.Add(buttons);
        Controls.Add(t);

        // стойности
        _host.Text = s.Host; _port.Value = Math.Clamp(s.Port, 1, 65535);
        _security.SelectedIndex = Math.Max(0, Array.FindIndex(SecurityOptions, o => o.Value == s.Security));
        _user.Text = s.UserName; _password.Text = s.GetPassword();
        _fromAddress.Text = s.FromAddress; _fromName.Text = s.FromName;
        _to.Text = s.To.Replace(", ", "\r\n"); _cc.Text = s.Cc; _subject.Text = s.Subject; _body.Text = s.Body;

        _save.Click += (_, _) =>
        {
            if (!CheckInput(out var msg)) { MessageBox.Show(this, msg, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            Collect().Save();
            DialogResult = DialogResult.OK;
        };
        _test.Click += async (_, _) =>
        {
            if (!CheckInput(out var msg)) { MessageBox.Show(this, msg, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            var cfg = Collect();
            var to = string.IsNullOrWhiteSpace(cfg.To) ? cfg.FromAddress : cfg.To;
            _test.Enabled = false; UseWaitCursor = true;
            try
            {
                await MailService.SendAsync(cfg, to, "", "Тест – Обедно меню", "Имейл настройките работят.");
                MessageBox.Show(this, $"Тестовият имейл е изпратен до:\n{to}", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Неуспешно изпращане:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { _test.Enabled = true; UseWaitCursor = false; }
        };
    }

    bool CheckInput(out string message)
    {
        message = "";
        if (string.IsNullOrWhiteSpace(_host.Text)) message = "Попълни сървъра.";
        else if (string.IsNullOrWhiteSpace(_fromAddress.Text)) message = "Попълни имейла на подателя.";
        return message == "";
    }

    MailSettings Collect()
    {
        var s = new MailSettings
        {
            Host = _host.Text.Trim(), Port = (int)_port.Value,
            Security = SecurityOptions[Math.Max(0, _security.SelectedIndex)].Value,
            UserName = _user.Text.Trim(),
            FromAddress = _fromAddress.Text.Trim(), FromName = _fromName.Text.Trim(),
            To = string.Join(", ", _to.Text.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)),
            Cc = _cc.Text.Trim(), Subject = _subject.Text, Body = _body.Text,
        };
        s.SetPassword(_password.Text);
        return s;
    }
}

/// <summary>Прозорецът „Изпрати по имейл“: получатели, тема и текст (попълнени от настройките), прикачен PDF.</summary>
public class SendMailForm : Form
{
    readonly TextBox _to = new() { Width = 520 };
    readonly TextBox _cc = new() { Width = 520 };
    readonly TextBox _subject = new() { Width = 520 };
    readonly TextBox _body = new() { Width = 520, Height = 160, Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true };
    readonly Button _send = new() { Text = "Изпрати", AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
    readonly Button _cancel = new() { Text = "Отказ", AutoSize = true, DialogResult = DialogResult.Cancel };

    public SendMailForm(MailSettings s, string menuTitle, DateTime date, string attachmentName, Func<byte[]> makePdf)
    {
        Text = "Изпрати менюто по имейл";
        Font = new Font("Segoe UI", 10f);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
        CancelButton = _cancel; AcceptButton = _send;

        var t = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Padding = new Padding(12) };
        void Row(string label, Control c)
        {
            t.Controls.Add(new Label { Text = label, AutoSize = true, Padding = new Padding(0, 6, 10, 0) });
            t.Controls.Add(c);
        }
        Row("До:", _to);
        Row("Копие:", _cc);
        Row("Тема:", _subject);
        Row("Текст:", _body);
        Row("Прикачен:", new Label { Text = attachmentName + "  (PDF, A4)", AutoSize = true, Padding = new Padding(0, 6, 0, 0) });
        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, Margin = new Padding(0, 10, 0, 0) };
        buttons.Controls.AddRange([_cancel, _send]);
        t.Controls.Add(new Label()); t.Controls.Add(buttons);
        Controls.Add(t);

        _to.Text = s.To; _cc.Text = s.Cc;
        _subject.Text = MailSettings.Fill(s.Subject, menuTitle, date);
        _body.Text = MailSettings.Fill(s.Body, menuTitle, date);

        _send.Click += async (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_to.Text) && string.IsNullOrWhiteSpace(_cc.Text))
            {
                MessageBox.Show(this, "Въведи поне един получател.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _send.Enabled = false; _send.Text = "Изпращане…"; UseWaitCursor = true;
            try
            {
                var pdf = makePdf();
                await MailService.SendAsync(s, _to.Text, _cc.Text, _subject.Text, _body.Text, attachmentName, pdf);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Неуспешно изпращане:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                _send.Enabled = true; _send.Text = "Изпрати";
            }
            finally { UseWaitCursor = false; }
        };
    }

    public string Recipients => _to.Text;
}
