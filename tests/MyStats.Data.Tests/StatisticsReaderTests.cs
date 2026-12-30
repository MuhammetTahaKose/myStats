using MyStats.Domain;

namespace MyStats.Data.Tests;

public class StatisticsReaderTests : IDisposable
{
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    private static readonly DateOnly Today = new(2026, 1, 8);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "myStats-test-" + Guid.NewGuid());
    private readonly FocusSessionRepository _sessions;

    public StatisticsReaderTests()
    {
        Database database = new(Path.Combine(_folder, "test.db"));
        database.Prepare();
        _sessions = new FocusSessionRepository(database);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Get_ReadsOnlyThe26Weeks()
    {
        DateOnly first = FocusStatistics.GetFirstDay(Today);
        Add(first.AddDays(-1), new TimeOnly(23, 59));
        Add(first, new TimeOnly(0, 0));
        Add(Today, new TimeOnly(23, 59));
        Add(Today.AddDays(1), new TimeOnly(0, 0));

        FocusStatistics statistics = new StatisticsReader(_sessions, Istanbul).Get(Today);

        Assert.Equal([first, Today], statistics.Days.Keys.Order());
        Assert.Equal(TimeSpan.FromMinutes(25), statistics.GetDay(Today));
    }

    private void Add(DateOnly day, TimeOnly time)
    {
        DateTimeOffset start = new(day.ToDateTime(time), TimeSpan.FromHours(3));
        FocusSession session = new(TimeSpan.FromMinutes(25), start);
        _sessions.Add(session, start);
        session.End(start.AddMinutes(25));
        _sessions.Update(session, start.AddMinutes(25));
    }
}
