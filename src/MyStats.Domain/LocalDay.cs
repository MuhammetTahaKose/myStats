namespace MyStats.Domain;

/// <summary>
/// Bir anın hangi takvim gününe düştüğü. An (DateTimeOffset) bütün dünyada aynıdır,
/// gün (DateOnly) ise saat dilimine göre değişir. Bu yüzden saat dilimi dışarıdan verilir.
/// </summary>
public static class LocalDay
{
    public static DateOnly Of(DateTimeOffset moment, TimeZoneInfo timeZone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, timeZone).DateTime);

    /// <summary>Seansın yazıldığı gün: gece yarısını geçse bile başladığı gün.</summary>
    public static DateOnly Of(FocusSession session, TimeZoneInfo timeZone) => Of(session.StartedAt, timeZone);

    /// <summary>Günün içinde bulunduğu haftanın ilk günü.</summary>
    // DayOfWeek pazarı 0 sayar. Kaydırınca pazartesi 0, pazar 6 olur.
    public static DateOnly GetMonday(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    /// <summary>Yerel günün başladığı an. Gün, sonraki günün başlangıcında biter.</summary>
    public static DateTimeOffset GetStart(DateOnly day, TimeZoneInfo timeZone)
    {
        DateTime start = day.ToDateTime(TimeOnly.MinValue);

        // Bazı ülkelerde yaz saatine gece yarısı geçilir, o gün 00:00 hiç yaşanmaz ve gün 01:00'da başlar.
        while (timeZone.IsInvalidTime(start))
        {
            start = start.AddMinutes(30);
        }

        return new DateTimeOffset(start, timeZone.GetUtcOffset(start));
    }
}
