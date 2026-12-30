namespace MyStats.Domain;

/// <summary>
/// Tek bir odak seansı. Kalan süreyi saymaz, zaman damgalarından hesaplar.
/// Zamanı kendisi okumaz: "şimdi" her metoda dışarıdan verilir.
/// </summary>
public class FocusSession
{
    private readonly DateTimeOffset _startedAt;
    private readonly TimeSpan _duration;

    // Bitmiş duraklamaların toplamı. Süren duraklama burada yer almaz.
    private TimeSpan _totalPaused = TimeSpan.Zero;

    // Duraklatıldığı an. Seans çalışıyorsa null olur.
    private DateTimeOffset? _pausedAt;

    public FocusSession(TimeSpan duration, DateTimeOffset now)
    {
        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Seans süresi sıfırdan büyük olmalı.");
        }

        _duration = duration;
        _startedAt = now;
    }

    public bool IsPaused => _pausedAt != null;

    public void Pause(DateTimeOffset now)
    {
        // Zaten duraklatılmışsa ilk duraklatma anı korunur.
        if (IsPaused)
        {
            return;
        }

        _pausedAt = now;
    }

    public void Resume(DateTimeOffset now)
    {
        if (_pausedAt == null)
        {
            return;
        }

        _totalPaused += now - _pausedAt.Value;
        _pausedAt = null;
    }

    public TimeSpan GetRemaining(DateTimeOffset now)
    {
        // Duraklatılmış seansta süre, duraklatma anında donar.
        DateTimeOffset end = _pausedAt ?? now;
        TimeSpan worked = end - _startedAt - _totalPaused;
        TimeSpan remaining = _duration - worked;

        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    /// <summary>Seansın ne kadarının geçtiği: başta 0, yarısında 0.5, bitince 1.</summary>
    public double GetProgress(DateTimeOffset now) => 1 - GetRemaining(now) / _duration;

    public bool IsFinished(DateTimeOffset now) => GetRemaining(now) == TimeSpan.Zero;
}
