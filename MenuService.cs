using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ObednoMenuPrint;

/// <summary>Един ред от менюто (редактируем в таблицата).</summary>
public class MenuItemRow
{
    public bool Print { get; set; } = true;
    public string Section { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    internal int SectionOrder { get; set; }
}

/// <summary>Чете активните артикули от категория „ОБЕДНО МЕНЮ“ на staratakushta.mymenu.bg.</summary>
public static class MenuService
{
    const string BaseUrl = "https://staratakushta.mymenu.bg/wp-json/wc/store/v1";

    static readonly HttpClient Http = CreateClient();
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    static readonly string[] PreferredOrder = ["СУПИ", "САЛАТИ", "ОСНОВНИ", "ЯСТИЯ", "ТРАДИЦИОННИ", "ПОСТНИ", "ДЕСЕРТИ"];

    static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("ObednoMenuPrint/1.0");
        return c;
    }

    public static async Task<List<MenuItemRow>> LoadAsync(string categoryName)
    {
        var categories = await Http.GetFromJsonAsync<List<Category>>($"{BaseUrl}/products/categories?per_page=100", Json) ?? [];
        var root = categories.FirstOrDefault(c => c.Parent == 0 && Norm(c.Name) == Norm(categoryName))
                   ?? throw new InvalidOperationException($"На сайта няма категория „{categoryName}“.");
        var byId = categories.ToDictionary(c => c.Id);

        // секция = пряката подкатегория на root, в която е артикулът
        Category? SectionOf(int id)
        {
            while (byId.TryGetValue(id, out var c))
            {
                if (c.Parent == root.Id) return c;
                if (c.Parent == 0) return null;
                id = c.Parent;
            }
            return null;
        }

        var products = new List<Product>();
        for (var page = 1; ; page++)
        {
            var batch = await Http.GetFromJsonAsync<List<Product>>(
                $"{BaseUrl}/products?category={root.Id}&per_page=100&page={page}", Json) ?? [];
            products.AddRange(batch);
            if (batch.Count < 100) break;
        }

        // Ястие, сложено направо в „ОБЕДНО МЕНЮ“ без подкатегория, отива при основните ястия
        // (подкатегорията, чието име започва с „ОСНОВНИ“). Ако такава няма – при първата подкатегория.
        var subcategories = categories.Where(c => c.Parent == root.Id).ToList();
        var fallback = subcategories.FirstOrDefault(c => Norm(c.Name).StartsWith("ОСНОВНИ"))
                       ?? subcategories.OrderBy(c => OrderOf(Norm(c.Name))).FirstOrDefault();

        // Активни = публикувани (API-то връща само тях) и в наличност
        return products
            .Where(p => p.IsInStock && p.IsPurchasable)
            .Select((p, index) =>
            {
                var section = p.Categories.Select(c => SectionOf(c.Id)).FirstOrDefault(s => s != null) ?? fallback;
                var title = section != null ? Norm(section.Name) : "";
                return (index, row: new MenuItemRow
                {
                    Section = title,
                    SectionOrder = OrderOf(title),
                    Name = CleanName(p.Name),
                    Price = ToPrice(p.Prices),
                });
            })
            .OrderBy(x => x.row.SectionOrder).ThenBy(x => x.row.Section).ThenBy(x => x.index)
            .Select(x => x.row)
            .Select(ApplySelectionRules)
            .ToList();
    }

    /// <summary>Максимална цена на десерт, който се печата (строго под нея).</summary>
    public const decimal MaxDessertPrice = 4.00m;

    /// <summary>
    /// Правила кои ястия да са отметнати за печат по подразбиране.
    /// Ястията, които не минават, остават в таблицата без отметка и могат да се отметнат ръчно.
    /// </summary>
    static MenuItemRow ApplySelectionRules(MenuItemRow row)
    {
        if (row.Section.StartsWith("ДЕСЕРТ"))
        {
            var name = row.Name.ToLowerInvariant();
            var isIceCreamScoop = name.Contains("сладолед") && name.Contains("топка");
            row.Print = row.Price < MaxDessertPrice && !isIceCreamScoop;
        }
        return row;
    }

    static int OrderOf(string name)
    {
        var i = Array.FindIndex(PreferredOrder, k => name.StartsWith(k));
        return i < 0 ? PreferredOrder.Length : i;
    }

    static string Norm(string s) => WebUtility.HtmlDecode(s).Trim().ToUpperInvariant();

    static string CleanName(string html)
    {
        var t = WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", " "));
        t = Regex.Replace(t, @"\s+", " ").Trim();
        return Regex.Replace(t, @"\s+(ОМ|обедно)$", "", RegexOptions.IgnoreCase); // вътрешни маркери на сайта
    }

    static decimal ToPrice(Prices p) =>
        decimal.TryParse(p.Price, NumberStyles.Any, CultureInfo.InvariantCulture, out var raw)
            ? raw / (decimal)Math.Pow(10, p.CurrencyMinorUnit)
            : 0;

    record Category(int Id, string Name, int Parent);
    record CatRef(int Id);
    record Prices(string Price, [property: JsonPropertyName("currency_minor_unit")] int CurrencyMinorUnit);
    record Product(
        string Name,
        Prices Prices,
        List<CatRef> Categories,
        [property: JsonPropertyName("is_in_stock")] bool IsInStock,
        [property: JsonPropertyName("is_purchasable")] bool IsPurchasable);
}
