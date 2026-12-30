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
}
