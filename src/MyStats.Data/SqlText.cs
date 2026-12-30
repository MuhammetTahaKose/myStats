using System.Globalization;

namespace MyStats.Data;

/// <summary>An ve günün veritabanındaki yazılışı. SQLite'ta tarih türü olmadığı için metin kullanılır.</summary>
internal static class SqlText
{
    private const string DayFormat = "yyyy-MM-dd";

    // "O" biçimi bir tick bile yuvarlamaz: 2026-01-01T14:00:00.0000000+00:00
    // Hepsi UTC ve aynı uzunlukta olduğu için metin sırası zaman sırasıyla aynıdır, ORDER BY doğru çalışır.
    public static string FromMoment(DateTimeOffset moment) =>
        moment.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    // SQL'deki NULL'ın C# karşılığı null değil, DBNull.Value'dur.
    public static object FromMomentOrNull(DateTimeOffset? moment) =>
        moment == null ? DBNull.Value : FromMoment(moment.Value);

    public static DateTimeOffset ToMoment(string text) =>
        DateTimeOffset.ParseExact(text, "O", CultureInfo.InvariantCulture);

    public static string FromDay(DateOnly day) => day.ToString(DayFormat, CultureInfo.InvariantCulture);

    public static DateOnly ToDay(string text) =>
        DateOnly.ParseExact(text, DayFormat, CultureInfo.InvariantCulture);
}
