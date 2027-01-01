using System.Globalization;

namespace MyStats.App;

/// <summary>Tarih aralığının ekrandaki yazılışı. Ay veya yıl, yalnızca iki uçta farklıysa iki kez yazılır.</summary>
public static class DateRangeText
{
    // Windows'un dili ne olursa olsun ay adları Türkçe yazılır.
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>"12-18 Ekim 2026", "28 Aralık 2026 - 3 Ocak 2027"</summary>
    public static string Format(DateOnly first, DateOnly last)
    {
        string start = first.Year != last.Year ? first.ToString("d MMMM yyyy", Turkish) + " - "
            : first.Month != last.Month ? first.ToString("d MMMM", Turkish) + " - "
            : $"{first.Day}-";

        return start + last.ToString("d MMMM yyyy", Turkish);
    }

    /// <summary>Dar yer için yılsız: "12-18 Ekim", "28 Ara - 3 Oca"</summary>
    public static string FormatShort(DateOnly first, DateOnly last) => first.Month == last.Month
        ? $"{first.Day}-{last.ToString("d MMMM", Turkish)}"
        : $"{first.ToString("d MMM", Turkish)} - {last.ToString("d MMM", Turkish)}";
}
