using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;

namespace ObednoMenuPrint;

/// <summary>
/// Шаблонът на менюто: рисува една A4 страница в черно-бяло.
/// Координатите са в 1/100 инча (единицата на принтера в WinForms).
/// Ако ястията са много, всичко се смалява пропорционално, за да се събере на една страница.
/// </summary>
public static class MenuRenderer
{
    const string FontName = "Georgia";
    static readonly CultureInfo Bg = new("bg-BG");
    static readonly StringFormat Fmt = CreateFormat();

    static StringFormat CreateFormat()
    {
        var f = (StringFormat)StringFormat.GenericTypographic.Clone();
        f.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
        return f;
    }

    public static Image LoadLogo()
    {
        using var s = typeof(MenuRenderer).Assembly.GetManifestResourceStream("logo.png")!;
        return Image.FromStream(s);
    }

    public static void Draw(Graphics g, RectangleF area, string title, DateTime date,
                            IReadOnlyList<MenuItemRow> items, Image logo)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;

        var sections = items.Where(i => i.Print && !string.IsNullOrWhiteSpace(i.Name))
                            .GroupBy(i => i.Section.Trim().ToUpper(Bg))
                            .ToList();

        // Намираме най-големия мащаб, при който менюто се побира
        var scale = 1f;
        while (scale > 0.55f && Layout(g, area, scale, title, date, sections, logo, draw: false) > area.Height)
            scale -= 0.025f;

        Layout(g, area, scale, title, date, sections, logo, draw: true);
    }

    static float Layout(Graphics g, RectangleF a, float s, string title, DateTime date,
                        List<IGrouping<string, MenuItemRow>> sections, Image logo, bool draw)
    {
        using var fCity = new Font(FontName, 11 * s, FontStyle.Italic, GraphicsUnit.Point);
        using var fTitle = new Font(FontName, 20 * s, FontStyle.Regular, GraphicsUnit.Point);
        using var fDate = new Font(FontName, 11 * s, FontStyle.Regular, GraphicsUnit.Point);
        using var fSection = new Font(FontName, 14 * s, FontStyle.Bold, GraphicsUnit.Point);
        using var fItem = new Font(FontName, 12 * s, FontStyle.Regular, GraphicsUnit.Point);
        using var fPrice = new Font(FontName, 12 * s, FontStyle.Bold, GraphicsUnit.Point);
        using var fFooter = new Font(FontName, 11 * s, FontStyle.Italic, GraphicsUnit.Point);
        using var thin = new Pen(Color.Black, 1f);
        using var thick = new Pen(Color.Black, 2f);
        var ink = Brushes.Black;

        float y = a.Top;

        void Center(string text, Font f, float after)
        {
            var w = g.MeasureString(text, f, PointF.Empty, Fmt).Width;
            if (draw) g.DrawString(text, f, ink, a.Left + (a.Width - w) / 2, y, Fmt);
            y += f.GetHeight(g) + after;
        }

        // Лого
        var lw = a.Width * 0.62f * s;
        var lh = lw * logo.Height / logo.Width;
        if (draw) g.DrawImage(logo, a.Left + (a.Width - lw) / 2, y, lw, lh);
        y += lh + 6 * s;

        Center("Панагюрище", fCity, 14 * s);
        Center(Spaced(title.ToUpper(Bg)), fTitle, 2 * s);
        Center(date.ToString("dddd, d MMMM yyyy 'г.'", Bg), fDate, 8 * s);

        // двойна линия
        if (draw)
        {
            g.DrawLine(thin, a.Left, y, a.Right, y);
            g.DrawLine(thin, a.Left, y + 4, a.Right, y + 4);
        }
        y += 12 * s;

        var dotStep = g.MeasureString(". ", fItem, PointF.Empty, Fmt).Width;
        var priceCol = g.MeasureString("000,00 €", fPrice, PointF.Empty, Fmt).Width;

        foreach (var section in sections)
        {
            y += 14 * s;
            if (draw) g.DrawString(section.Key, fSection, ink, a.Left, y, Fmt);
            y += fSection.GetHeight(g) + 1;
            if (draw) g.DrawLine(thin, a.Left, y, a.Right, y);
            y += 6 * s;

            var lineH = fItem.GetHeight(g) * 1.3f;
            foreach (var item in section)
            {
                var price = FormatPrice(item.Price);
                var pw = g.MeasureString(price, fPrice, PointF.Empty, Fmt).Width;
                var maxName = a.Width - priceCol - dotStep * 3;
                var name = item.Name.Trim();
                var nw = g.MeasureString(name, fItem, PointF.Empty, Fmt).Width;

                // твърде дълго име -> по-малък мащаб (докато е възможно), иначе съкращаваме
                if (nw > maxName)
                {
                    if (!draw && s > 0.56f) return float.MaxValue;
                    while (name.Length > 3 && g.MeasureString(name + "…", fItem, PointF.Empty, Fmt).Width > maxName)
                        name = name[..^1];
                    name += "…";
                    nw = g.MeasureString(name, fItem, PointF.Empty, Fmt).Width;
                }

                if (draw)
                {
                    g.DrawString(name, fItem, ink, a.Left, y, Fmt);
                    g.DrawString(price, fPrice, ink, a.Right - pw, y, Fmt);
                    // точки, подравнени в обща мрежа, за да са в колони
                    var from = a.Left + nw + dotStep * 0.6f;
                    var to = a.Right - pw - dotStep * 0.8f;
                    var x = a.Left + MathF.Ceiling((from - a.Left) / dotStep) * dotStep;
                    for (; x <= to; x += dotStep)
                        g.DrawString(".", fItem, ink, x, y, Fmt);
                }
                y += lineH;
            }
        }

        // Футър
        y += 18 * s;
        if (draw) g.DrawLine(thin, a.Left + a.Width * 0.3f, y, a.Right - a.Width * 0.3f, y);
        y += 6 * s;
        Center("Добър апетит!", fFooter, 0);

        return y - a.Top;
    }

    public static string FormatPrice(decimal p) => p.ToString("0.00", Bg) + " €";

    static string Spaced(string s) => string.Join(" ", s.Select(c => c == ' ' ? "  " : c.ToString()));
}
