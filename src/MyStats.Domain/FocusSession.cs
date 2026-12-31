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

    /// <summary>Yeni bir seans başlatır ve ona yeni bir kimlik verir.</summary>
    /// <param name="taskId">Seansın görevi, görevsizse null.</param>
    public FocusSession(TimeSpan duration, DateTimeOffset now, Guid? taskId = null)
        : this(Guid.NewGuid(), duration, now, taskId)
    {
    }

    // İki yol da buradan geçer: yeni seans yeni kimlikle, geri yüklenen seans eski kimliğiyle.
    private FocusSession(Guid id, TimeSpan duration, DateTimeOffset startedAt, Guid? taskId)
    {
        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Seans süresi sıfırdan büyük olmalı.");
        }

        Id = id;
        Duration = duration;
        StartedAt = startedAt;
        TaskId = taskId;
    }

    /// <summary>
    /// Daha önce kaydedilmiş seansı değerlerinden yeniden kurar.
    /// Değerler birlikte anlamlı değilse seans oluşturmaz, hata verir.
    /// </summary>
    public static FocusSession Restore(
        Guid id,
        TimeSpan duration,
        DateTimeOffset startedAt,
        TimeSpan totalPaused,
        DateTimeOffset? pausedAt,
        DateTimeOffset? endedAt,
        Guid? taskId = null)
    {
        if (totalPaused < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(totalPaused), "Duraklama toplamı eksi olamaz.");
        }

        if (pausedAt != null && endedAt != null)
        {
            throw new ArgumentException("Seans aynı anda hem duraklatılmış hem bitmiş olamaz.");
        }

        // Sürenin donduğu an. Çalışan seansta yoktur, o zaman denetlenecek bir şey de yoktur.
        DateTimeOffset? stop = endedAt ?? pausedAt;

        if (stop != null)
        {
            TimeSpan worked = stop.Value - startedAt - totalPaused;

            if (worked < TimeSpan.Zero || worked > duration)
            {
                throw new ArgumentException("Çalışılan süre sıfır ile seansın süresi arasında olmalı.");
            }
        }

        // Sürenin sıfırdan büyük olduğunu constructor denetler.
        return new FocusSession(id, duration, startedAt, taskId)
        {
            TotalPaused = totalPaused,
            PausedAt = pausedAt,
            EndedAt = endedAt,
        };
    }

    /// <summary>Seansı diğerlerinden ayıran kimlik (UUID). Seans boyunca değişmez.</summary>
    public Guid Id { get; }

    public TimeSpan Duration { get; }

    public DateTimeOffset StartedAt { get; }

    /// <summary>Seansın hangi görev için yapıldığı. Görevsiz seansta null olur.</summary>
    public Guid? TaskId { get; }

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
