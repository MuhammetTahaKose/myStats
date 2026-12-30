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
    public void NewSessions_HaveDifferentIds()
    {
        Assert.NotEqual(CreateSession().Id, CreateSession().Id);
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

    [Fact]
    public void SessionEndedEarly_WorkedTimeExcludesPauses()
    {
        FocusSession session = CreateSession();

        session.Pause(At(5));
        session.Resume(At(10));
        session.End(At(17));

        // 17 dakika geçti, 5 dakikası duraklamaydı.
        Assert.Equal(At(17), session.EndedAt);
        Assert.Equal(TimeSpan.FromMinutes(12), session.GetWorked(At(17)));
        Assert.Equal(TimeSpan.FromMinutes(12), session.GetWorked(At(60)));
    }

    [Fact]
    public void ExpiredSession_EndsWhenTimeRanOutNotWhenNoticed()
    {
        FocusSession session = CreateSession();

        session.Pause(At(5));
        session.Resume(At(10));
        session.End(At(90));

        // 25 dakika çalışma + 5 dakika duraklama: süre 30. dakikada doldu.
        Assert.Equal(At(30), session.EndedAt);
        Assert.Equal(TimeSpan.FromMinutes(25), session.GetWorked(At(90)));
    }

    [Fact]
    public void SessionEndedWhilePaused_LastPauseIsNotCountedAsWork()
    {
        FocusSession session = CreateSession();

        session.Pause(At(10));
        session.End(At(15));

        Assert.False(session.IsPaused);
        Assert.Equal(At(15), session.EndedAt);
        Assert.Equal(TimeSpan.FromMinutes(5), session.TotalPaused);
        Assert.Equal(TimeSpan.FromMinutes(10), session.GetWorked(At(15)));
    }

    [Fact]
    public void EndedSession_DoesNotChangeAnymore()
    {
        FocusSession session = CreateSession();

        session.End(At(10));
        session.End(At(12));
        session.Pause(At(13));
        session.Resume(At(14));

        Assert.Equal(At(10), session.EndedAt);
        Assert.False(session.IsPaused);
        Assert.Equal(TimeSpan.Zero, session.TotalPaused);
    }

    [Fact]
    public void ExpiredSession_CannotBePaused()
    {
        FocusSession session = CreateSession();

        session.Pause(At(30));

        Assert.False(session.IsPaused);
    }

    [Theory]
    [InlineData(59, false)]
    [InlineData(60, true)]
    public void EndedSession_BelongsInHistoryFromOneMinute(int seconds, bool expected)
    {
        FocusSession session = CreateSession();

        session.End(Start.AddSeconds(seconds));

        Assert.Equal(expected, session.BelongsInHistory);
    }

    [Fact]
    public void ShortWorkWithLongPause_DoesNotBelongInHistory()
    {
        FocusSession session = CreateSession();

        session.Pause(Start.AddSeconds(30));
        session.End(At(20));

        Assert.False(session.BelongsInHistory);
    }

    [Fact]
    public void UnendedSession_DoesNotBelongInHistory()
    {
        FocusSession session = CreateSession();

        session.Pause(At(10));

        Assert.False(session.BelongsInHistory);
    }

    [Fact]
    public void ClockMovedBack_WorkedTimeIsNotNegative()
    {
        FocusSession session = CreateSession();

        Assert.Equal(TimeSpan.Zero, session.GetWorked(At(-10)));

        session.End(At(-10));

        Assert.Equal(Start, session.EndedAt);
    }

    [Fact]
    public void ClockMovedBackWhilePaused_KeepsWorkedTime()
    {
        FocusSession session = CreateSession();

        session.Pause(At(10));
        session.End(At(5));

        Assert.Equal(TimeSpan.Zero, session.TotalPaused);
        Assert.Equal(TimeSpan.FromMinutes(10), session.GetWorked(At(5)));
    }

    [Fact]
    public void RestoredRunningSession_HasSameRemaining()
    {
        FocusSession original = CreateSession();
        original.Pause(At(5));
        original.Resume(At(10));

        FocusSession restored = RestoreCopy(original);

        Assert.Equal(original.Id, restored.Id);

        // 20 dakika geçti, 5 dakikası duraklamaydı: 15 dakika çalışıldı.
        Assert.False(restored.IsPaused);
        Assert.Equal(TimeSpan.FromMinutes(10), restored.GetRemaining(At(20)));
        Assert.Equal(original.GetRemaining(At(20)), restored.GetRemaining(At(20)));
    }

    [Fact]
    public void RestoredPausedSession_HasSameRemainingAndCanResume()
    {
        FocusSession original = CreateSession();
        original.Pause(At(10));

        FocusSession restored = RestoreCopy(original);

        Assert.True(restored.IsPaused);
        Assert.Equal(TimeSpan.FromMinutes(15), restored.GetRemaining(At(60)));

        restored.Resume(At(60));

        Assert.Equal(TimeSpan.FromMinutes(14), restored.GetRemaining(At(61)));
    }

    [Fact]
    public void RestoredEndedSession_KeepsEndAndWorkedTime()
    {
        FocusSession original = CreateSession();
        original.End(At(12));

        FocusSession restored = RestoreCopy(original);

        Assert.Equal(At(12), restored.EndedAt);
        Assert.Equal(TimeSpan.FromMinutes(12), restored.GetWorked(At(60)));
        Assert.True(restored.BelongsInHistory);
    }

    [Fact]
    public void SessionExpiredBeforeRestore_EndsWhenTimeRanOut()
    {
        FocusSession restored = RestoreCopy(CreateSession());

        restored.End(At(300));

        Assert.Equal(At(25), restored.EndedAt);
    }

    // Dakika olarak: süre, duraklama toplamı, duraklatma anı, bitiş anı
    [Theory]
    [InlineData(0, 0, null, null)]    // süre sıfır
    [InlineData(25, -1, null, null)]  // duraklama toplamı eksi
    [InlineData(25, 0, 5, 10)]        // hem duraklatılmış hem bitmiş
    [InlineData(25, 0, -5, null)]     // başlamadan duraklatılmış
    [InlineData(25, 0, null, -5)]     // başlamadan bitmiş
    [InlineData(25, 10, null, 5)]     // duraklama, geçen süreden uzun
    [InlineData(25, 0, null, 26)]     // seansın süresinden çok çalışılmış
    public void RestoringInconsistentValues_IsRejected(int duration, int totalPaused, int? pausedAt, int? endedAt)
    {
        // ThrowsAny, ArgumentException'dan türeyen ArgumentOutOfRangeException'ı da kabul eder.
        Assert.ThrowsAny<ArgumentException>(() => FocusSession.Restore(
            Guid.NewGuid(),
            TimeSpan.FromMinutes(duration),
            Start,
            TimeSpan.FromMinutes(totalPaused),
            pausedAt == null ? null : At(pausedAt.Value),
            endedAt == null ? null : At(endedAt.Value)));
    }

    // Kaydedip geri okumayı taklit eder: yeni nesne yalnızca eskisinin değerlerinden kurulur.
    private static FocusSession RestoreCopy(FocusSession session) => FocusSession.Restore(
        session.Id, session.Duration, session.StartedAt, session.TotalPaused, session.PausedAt, session.EndedAt);

    private static FocusSession CreateSession() => new(TimeSpan.FromMinutes(25), Start);

    private static DateTimeOffset At(int minutes) => Start.AddMinutes(minutes);
}
