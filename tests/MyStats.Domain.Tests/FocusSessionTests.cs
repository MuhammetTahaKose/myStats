namespace MyStats.Domain.Tests;

public class FocusSessionTests
{
    // Testler gerçek saati kullanmaz. Hepsi bu sabit andan başlar.
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public void NewSession_HasFullDurationRemaining()
    {
        FocusSession session = CreateSession();

        Assert.Equal(TimeSpan.FromMinutes(25), session.GetRemaining(Start));
        Assert.False(session.IsPaused);
        Assert.False(session.IsFinished(Start));
    }

    [Fact]
    public void RunningSession_RemainingDecreasesWithTime()
    {
        FocusSession session = CreateSession();

        Assert.Equal(TimeSpan.FromMinutes(15), session.GetRemaining(At(10)));
    }

    [Fact]
    public void PausedSession_RemainingStaysTheSame()
    {
        FocusSession session = CreateSession();

        session.Pause(At(10));

        Assert.True(session.IsPaused);
        Assert.Equal(TimeSpan.FromMinutes(15), session.GetRemaining(At(10)));
        Assert.Equal(TimeSpan.FromMinutes(15), session.GetRemaining(At(60)));
    }

    [Fact]
    public void SessionPausedSeveralTimes_CountsOnlyWorkedTime()
    {
        FocusSession session = CreateSession();

        session.Pause(At(5));
        session.Resume(At(10));
        session.Pause(At(15));
        session.Resume(At(18));

        // 20 dakika geçti, 5 + 3 dakikası duraklamaydı: 12 dakika çalışıldı.
        Assert.False(session.IsPaused);
        Assert.Equal(TimeSpan.FromMinutes(13), session.GetRemaining(At(20)));
    }

    [Fact]
    public void ExpiredSession_RemainingIsZeroNotNegative()
    {
        FocusSession session = CreateSession();

        Assert.False(session.IsFinished(At(24)));
        Assert.True(session.IsFinished(At(25)));
        Assert.Equal(TimeSpan.Zero, session.GetRemaining(At(40)));
    }

    [Fact]
    public void PausingTwice_KeepsFirstPauseTime()
    {
        FocusSession session = CreateSession();

        session.Pause(At(5));
        session.Pause(At(10));
        session.Resume(At(15));

        // Duraklama 5. dakikadan 15. dakikaya kadar sürdü.
        Assert.Equal(TimeSpan.FromMinutes(20), session.GetRemaining(At(15)));
    }

    [Theory]
    [InlineData(0, 0.0)]
    [InlineData(10, 0.4)]
    [InlineData(25, 1.0)]
    [InlineData(40, 1.0)]
    public void Progress_GoesFromZeroToOne(int minutes, double expected)
    {
        FocusSession session = CreateSession();

        // Ondalıklı sayılarda küçük yuvarlama farkı olur, 6 basamağa kadar karşılaştırılır.
        Assert.Equal(expected, session.GetProgress(At(minutes)), precision: 6);
    }

    [Fact]
    public void PausedSession_ProgressStaysTheSame()
    {
        FocusSession session = CreateSession();

        session.Pause(At(10));

        Assert.Equal(0.4, session.GetProgress(At(60)), precision: 6);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void NonPositiveDuration_IsRejected(int minutes)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new FocusSession(TimeSpan.FromMinutes(minutes), Start));
    }

    private static FocusSession CreateSession() => new(TimeSpan.FromMinutes(25), Start);

    private static DateTimeOffset At(int minutes) => Start.AddMinutes(minutes);
}
