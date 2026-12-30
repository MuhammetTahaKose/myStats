namespace MyStats.Domain.Tests;

public class LocalDayTests
{
    // Testler bilgisayarın saat dilimine bağlı kalmasın diye dilim adıyla seçilir.
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    [Fact]
    public void UtcEvening_IsAlreadyNextDayInIstanbul()
    {
        // UTC 22:30, İstanbul'da ertesi gün 01:30.
        DateTimeOffset moment = new(2026, 1, 5, 22, 30, 0, TimeSpan.Zero);

        Assert.Equal(new DateOnly(2026, 1, 6), LocalDay.Of(moment, Istanbul));
        Assert.Equal(new DateOnly(2026, 1, 5), LocalDay.Of(moment, NewYork));
    }

    [Theory]
    [InlineData(20, 59, 59, 5)]
    [InlineData(21, 0, 0, 6)]
    public void LocalMidnight_StartsTheNewDay(int utcHour, int minute, int second, int expectedDay)
    {
        DateTimeOffset moment = new(2026, 1, 5, utcHour, minute, second, TimeSpan.Zero);

        Assert.Equal(new DateOnly(2026, 1, expectedDay), LocalDay.Of(moment, Istanbul));
    }

    [Fact]
    public void SessionPastMidnight_BelongsToTheDayItStarted()
    {
        // İstanbul'da 31 Aralık 23:50'de başlar, 1 Ocak 00:15'te biter.
        DateTimeOffset startedAt = new(2026, 12, 31, 20, 50, 0, TimeSpan.Zero);
        FocusSession session = new(TimeSpan.FromMinutes(25), startedAt);
        session.End(startedAt.AddMinutes(25));

        Assert.Equal(new DateOnly(2026, 12, 31), LocalDay.Of(session, Istanbul));
        Assert.Equal(new DateOnly(2027, 1, 1), LocalDay.Of(session.EndedAt!.Value, Istanbul));
    }
}
