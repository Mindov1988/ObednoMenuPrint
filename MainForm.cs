using System.ComponentModel;
using System.Drawing.Printing;

namespace ObednoMenuPrint;

public class MainForm : Form
{
    readonly ComboBox _menuType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
    readonly Button _load = new() { Text = "Зареди от сайта", AutoSize = true };
    readonly DateTimePicker _date = new() { Format = DateTimePickerFormat.Long, Width = 230 };
    readonly Button _print = new() { Text = "Печат…", AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
    readonly Button _bigPreview = new() { Text = "Голям преглед", AutoSize = true };
    readonly Button _email = new() { Text = "Изпрати по имейл…", AutoSize = true };
    readonly Label _status = new() { AutoSize = true, Padding = new Padding(10, 8, 0, 0) };
    readonly DataGridView _grid = new() { Dock = DockStyle.Fill };
    readonly PrintPreviewControl _preview = new() { Dock = DockStyle.Fill, AutoZoom = true, Columns = 1, Rows = 1 };
    readonly PrintDocument _doc = new() { DocumentName = "Обедно меню" };
    readonly BindingList<MenuItemRow> _items = new() { AllowNew = true, AllowRemove = true };
    readonly Image _logo = MenuRenderer.LoadLogo();

    public MainForm()
    {
        Text = "Обедно меню – Старата Къща";
        Width = 1400; Height = 900;
        WindowState = FormWindowState.Maximized;
        StartPosition = FormStartPosition.CenterScreen;
        Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        Font = new Font("Segoe UI", 10f);

        _menuType.Items.AddRange(["Обедно меню", "Уикенд обедно меню"]);
        _menuType.SelectedIndex = 0;

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6), WrapContents = false };
        top.Controls.AddRange([_menuType, _load, new Label { Text = "Дата:", AutoSize = true, Padding = new Padding(12, 8, 0, 0) },
                               _date, _print, _email, _bigPreview, _status]);

        SetupGrid();

        var split = new SplitContainer { Dock = DockStyle.Fill };
        split.Panel1.Controls.Add(_grid);
        split.Panel1.Controls.Add(new Label
        {
            Dock = DockStyle.Top, Height = 26, ForeColor = Color.DimGray,
            Text = "Махни отметката, за да не се печата ястие. Името, цената и секцията се редактират."
        });
        split.Panel2.Controls.Add(_preview);
        Controls.Add(split);
        Controls.Add(top);

        // A4, портрет, черно-бяло, полета 2 см
        var ps = _doc.DefaultPageSettings;
        ps.PaperSize = _doc.PrinterSettings.PaperSizes.Cast<PaperSize>().FirstOrDefault(p => p.Kind == PaperKind.A4)
                       ?? new PaperSize("A4", 827, 1169);
        ps.Landscape = false;
        ps.Color = false;
        ps.Margins = new Margins(79, 79, 79, 79);
        _doc.PrintPage += (_, e) =>
        {
            MenuRenderer.Draw(e.Graphics!, e.MarginBounds, MenuTitle, _date.Value, _items.ToList(), _logo);
            e.HasMorePages = false;
        };
        _preview.Document = _doc;

        _load.Click += async (_, _) => await LoadMenuAsync();
        _menuType.SelectedIndexChanged += async (_, _) => await LoadMenuAsync();
        _date.ValueChanged += (_, _) => RefreshPreview();
        _print.Click += (_, _) => Print();
        _email.Click += (_, _) => SendEmail();
        _bigPreview.Click += (_, _) =>
        {
            using var dlg = new PrintPreviewDialog { Document = _doc, Width = 1000, Height = 1100 };
            ((Form)dlg).StartPosition = FormStartPosition.CenterParent;
            dlg.ShowDialog(this);
        };
        Shown += async (_, _) =>
        {
            split.SplitterDistance = split.Width * 45 / 100; // таблица вляво, преглед вдясно
            await LoadMenuAsync();
        };
    }

    /// <summary>Скрито меню: Ctrl+Shift+M отваря имейл настройките.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Shift | Keys.M))
        {
            OpenMailSettings();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    void OpenMailSettings()
    {
        using var dlg = new MailSettingsForm(MailSettings.Load());
        if (dlg.ShowDialog(this) == DialogResult.OK) _status.Text = "Имейл настройките са запазени";
    }

    void SendEmail()
    {
        _grid.EndEdit();
        var settings = MailSettings.Load();
        if (!settings.IsConfigured)
        {
            MessageBox.Show(this, "Изпращането по имейл още не е настроено.\nОбърни се към човека, който поддържа програмата.",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var fileName = $"Obedno-menu-{_date.Value:yyyy-MM-dd}.pdf";
        var items = _items.ToList();
        var date = _date.Value;
        using var dlg = new SendMailForm(settings, MenuTitle, date, fileName,
            () => PdfExporter.Create(MenuTitle, date, items, _logo));
        if (dlg.ShowDialog(this) == DialogResult.OK)
            _status.Text = $"Изпратено по имейл до {dlg.Recipients} ({DateTime.Now:HH:mm})";
    }

    string MenuTitle => _menuType.SelectedIndex == 1 ? "Уикенд обедно меню" : "Обедно меню";

    void SetupGrid()
    {
        _grid.AutoGenerateColumns = false;
        _grid.AllowUserToAddRows = true;
        _grid.AllowUserToDeleteRows = true;
        _grid.RowHeadersWidth = 28;
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { DataPropertyName = nameof(MenuItemRow.Print), HeaderText = "Печат", Width = 55 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(MenuItemRow.Section), HeaderText = "Секция", Width = 170 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(MenuItemRow.Name), HeaderText = "Ястие", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(MenuItemRow.Price), HeaderText = "Цена €", Width = 80,
            DefaultCellStyle = { Format = "0.00", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _grid.DataSource = _items;

        // отметката да се отразява веднага
        _grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_grid.CurrentCell is DataGridViewCheckBoxCell) _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        _grid.DataError += (_, e) => { MessageBox.Show(this, "Невалидна стойност (цена: напр. 4,80).", Text); e.Cancel = true; };
        _items.ListChanged += (_, _) => RefreshPreview();
        _grid.CellEndEdit += (_, _) => RefreshPreview();
    }

    void RefreshPreview() => _preview.InvalidatePreview();

    async Task LoadMenuAsync()
    {
        _load.Enabled = _print.Enabled = false;
        _status.Text = "Зареждане от сайта…";
        try
        {
            var rows = await MenuService.LoadAsync(MenuTitle);
            _items.RaiseListChangedEvents = false;
            _items.Clear();
            foreach (var r in rows) _items.Add(r);
            _items.RaiseListChangedEvents = true;
            _items.ResetBindings();
            _status.Text = $"Заредени {rows.Count} активни ястия ({DateTime.Now:HH:mm})";
        }
        catch (Exception ex)
        {
            _status.Text = "Грешка при зареждане";
            MessageBox.Show(this, "Неуспешно зареждане от сайта:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _load.Enabled = _print.Enabled = true;
        }
    }

    void Print()
    {
        _grid.EndEdit();
        using var dlg = new PrintDialog { Document = _doc, UseEXDialog = true, AllowSomePages = false };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            _doc.Print();
            _status.Text = $"Изпратено за печат ({DateTime.Now:HH:mm})";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Грешка при печат:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
