using System.Drawing.Imaging;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;

namespace ObednoMenuPrint;

/// <summary>
/// Прави едностраничен A4 PDF от менюто: страницата се рисува със същия шаблон като при печат
/// (MenuRenderer) в 300 dpi, сиво-бяло, и се записва като изображение без загуба на качество.
/// </summary>
public static class PdfExporter
{
    const int Dpi = 300;
    const int WidthPx = 2480, HeightPx = 3508;   // A4 при 300 dpi
    const float WidthPt = 595.28f, HeightPt = 841.89f;

    public static byte[] Create(string title, DateTime date, IReadOnlyList<MenuItemRow> items, Image logo)
    {
        using var bmp = new Bitmap(WidthPx, HeightPx, PixelFormat.Format32bppArgb);
        bmp.SetResolution(Dpi, Dpi);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            g.PageUnit = GraphicsUnit.Inch;
            g.PageScale = 0.01f; // 1/100 инча, като при принтера
            MenuRenderer.Draw(g, new RectangleF(79, 79, 827 - 158, 1169 - 158), title, date, items, logo);
        }
        return BuildPdf(ToGrayDeflated(bmp));
    }

    /// <summary>Пикселите -> 8-битово сиво, компресирано (zlib = FlateDecode в PDF).</summary>
    static byte[] ToGrayDeflated(Bitmap bmp)
    {
        var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var row = new byte[data.Stride];
            var gray = new byte[bmp.Width];
            using var ms = new MemoryStream();
            using (var z = new ZLibStream(ms, CompressionLevel.SmallestSize, leaveOpen: true))
            {
                for (var y = 0; y < bmp.Height; y++)
                {
                    Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, data.Stride);
                    for (var x = 0; x < bmp.Width; x++)
                    {
                        int i = x * 4; // BGRA
                        gray[x] = (byte)((row[i] * 29 + row[i + 1] * 150 + row[i + 2] * 77) >> 8);
                    }
                    z.Write(gray, 0, gray.Length);
                }
            }
            return ms.ToArray();
        }
        finally { bmp.UnlockBits(data); }
    }

    static byte[] BuildPdf(byte[] image)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var content = Encoding.ASCII.GetBytes(string.Format(inv, "q {0:0.##} 0 0 {1:0.##} 0 0 cm /Im0 Do Q", WidthPt, HeightPt));

        using var ms = new MemoryStream();
        var offsets = new List<long>();
        void W(string s) { var b = Encoding.Latin1.GetBytes(s); ms.Write(b, 0, b.Length); }
        void Obj(string header, byte[]? stream = null)
        {
            offsets.Add(ms.Position);
            W($"{offsets.Count} 0 obj\n{header}\n");
            if (stream != null) { W("stream\n"); ms.Write(stream); W("\nendstream\n"); }
            W("endobj\n");
        }

        W("%PDF-1.4\n%âãÏÓ\n");
        Obj("<< /Type /Catalog /Pages 2 0 R >>");
        Obj("<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        Obj(string.Format(inv, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {0:0.##} {1:0.##}] " +
                               "/Resources << /XObject << /Im0 4 0 R >> >> /Contents 5 0 R >>", WidthPt, HeightPt));
        Obj($"<< /Type /XObject /Subtype /Image /Width {WidthPx} /Height {HeightPx} /ColorSpace /DeviceGray " +
            $"/BitsPerComponent 8 /Filter /FlateDecode /Length {image.Length} >>", image);
        Obj($"<< /Length {content.Length} >>", content);
        Obj("<< /Title (Obedno menu) /Producer (ObednoMenuPrint) >>");

        var xref = ms.Position;
        W($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) W($"{o:D10} 00000 n \n");
        W($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R /Info {offsets.Count} 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return ms.ToArray();
    }
}
