namespace MyStats.Domain;

/// <summary>
/// Tek bir odak seansı. Kalan süreyi saymaz, zaman damgalarından hesaplar.
/// Zamanı kendisi okumaz: "şimdi" her metoda dışarıdan verilir.
/// </summary>
/// <remarks>
/// Hep doğru kalan kurallar (invariant):
/// seans aynı anda hem duraklatılmış hem bitmiş olamaz,
/// çalışılan süre sıfırdan küçük ve seansın süresinden büyük olamaz.
/// </remarks>
public class FocusSession
{
    /// <summary>Bir seansın geçmişe girmesi için gereken en kısa çalışma.</summary>
    public static readonly TimeSpan MinWorkedForHistory = TimeSpan.FromMinutes(1);

    public FocusSession(TimeSpan duration, DateTimeOffset now)
    {
        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Seans süresi sıfırdan büyük olmalı.");
        }

        Duration = duration;
        StartedAt = now;
    }

    public TimeSpan Duration { get; }

    public DateTimeOffset StartedAt { get; }

    /// <summary>Bitmiş duraklamaların toplamı. Süren duraklama burada yer almaz.</summary>
    public TimeSpan TotalPaused { get; private set; } = TimeSpan.Zero;

    /// <summary>Duraklatıldığı an. Seans duraklatılmış değilse null olur.</summary>
    public DateTimeOffset? PausedAt { get; private set; }

    /// <summary>Bittiği an. End çağrılana kadar null olur.</summary>
    public DateTimeOffset? EndedAt { get; private set; }

    public bool IsPaused => PausedAt != null;

    /// <summary>Seans bittiyse ve yeterince uzun çalışıldıysa doğru olur.</summary>
    public bool BelongsInHistory => EndedAt != null && GetWorked(EndedAt.Value) >= MinWorkedForHistory;

    public void Pause(DateTimeOffset now)
    {
        // Zaten duraklatılmışsa ilk duraklatma anı korunur. Bitmiş veya süresi dolmuş seans duraklatılamaz.
        if (IsPaused || EndedAt != null || IsFinished(now))
        {
            return;
        }

        PausedAt = GetMomentAfterWorking(GetWorked(now));
    }

    public void Resume(DateTimeOffset now)
    {
        if (PausedAt == null)
        {
            return;
        }

        TimeSpan pause = now - PausedAt.Value;

        // Duraklama sırasında bilgisayarın saati geri alınırsa fark eksi çıkar, o zaman eklenmez.
        if (pause > TimeSpan.Zero)
        {
            TotalPaused += pause;
        }

        PausedAt = null;
    }

    /// <summary>
    /// Seansı bitirir. Süre daha önce dolduysa bitiş anı "şimdi" değil, sürenin dolduğu andır.
    /// </summary>
    public void End(DateTimeOffset now)
    {
        // Zaten bittiyse ilk bitiş anı korunur.
        if (EndedAt != null)
        {
            return;
        }

        // Sıra önemli: Resume duraklamayı kapatmadan önce çalışılan süre alınır.
        TimeSpan worked = GetWorked(now);
        Resume(now);
        EndedAt = GetMomentAfterWorking(worked);
    }

    /// <summary>Duraklamalar düşülerek hesaplanan çalışma süresi. Seansın süresini geçmez.</summary>
    public TimeSpan GetWorked(DateTimeOffset now)
    {
        // Bitmiş seansta süre bitiş anında, duraklatılmış seansta duraklatma anında donar.
        DateTimeOffset stop = EndedAt ?? PausedAt ?? now;
        TimeSpan worked = stop - StartedAt - TotalPaused;

        if (worked < TimeSpan.Zero)
        {
            return TimeSpan.Zero;
        }

        return worked < Duration ? worked : Duration;
    }

    public TimeSpan GetRemaining(DateTimeOffset now) => Duration - GetWorked(now);

    /// <summary>Seansın ne kadarının geçtiği: başta 0, yarısında 0.5, bitince 1.</summary>
    public double GetProgress(DateTimeOffset now) => GetWorked(now) / Duration;

    /// <summary>Sürenin tamamı doldu mu? Erken bitirilen seansta yanlış kalır.</summary>
    public bool IsFinished(DateTimeOffset now) => GetRemaining(now) == TimeSpan.Zero;

    // Verilen çalışma süresinin tamamlandığı an: başlangıç + duraklamalar + çalışma.
    private DateTimeOffset GetMomentAfterWorking(TimeSpan worked) => StartedAt + TotalPaused + worked;
}
