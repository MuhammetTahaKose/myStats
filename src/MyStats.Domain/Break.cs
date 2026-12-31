namespace MyStats.Domain;

/// <summary>
/// Seanstan sonraki mola. Kaydedilmez ve XP vermez. Kalan süre burada da sayılmaz, başlangıç anından hesaplanır.
/// </summary>
public record Break(TimeSpan Duration, DateTimeOffset StartedAt)
{
    /// <summary>Çalışılan süreye göre önerilen mola: 50 dakikadan az 5, 90 dakikadan az 10, daha fazlası 15 dakika.</summary>
    public static TimeSpan GetSuggestedDuration(TimeSpan worked) => worked.TotalMinutes switch
    {
        < 50 => TimeSpan.FromMinutes(5),
        < 90 => TimeSpan.FromMinutes(10),
        _ => TimeSpan.FromMinutes(15),
    };

    public TimeSpan GetRemaining(DateTimeOffset now)
    {
        TimeSpan passed = now - StartedAt;

        // Bilgisayarın saati geri alınırsa geçen süre eksi çıkar, kalan süre o zaman molanın kendisinden uzun olmaz.
        if (passed < TimeSpan.Zero)
        {
            return Duration;
        }

        return passed < Duration ? Duration - passed : TimeSpan.Zero;
    }

    /// <summary>Molanın ne kadarının geçtiği: başta 0, bitince 1.</summary>
    public double GetProgress(DateTimeOffset now) => 1 - GetRemaining(now) / Duration;

    public bool IsFinished(DateTimeOffset now) => GetRemaining(now) == TimeSpan.Zero;
}
