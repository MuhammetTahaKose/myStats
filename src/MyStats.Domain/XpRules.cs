namespace MyStats.Domain;

/// <summary>
/// Hangi işin kaç XP verdiği. Buradaki metotlar saf fonksiyondur (pure function):
/// sonuç yalnızca verilen değere bağlıdır, saat okunmaz ve hiçbir şey değiştirilmez.
/// </summary>
public static class XpRules
{
    public const int FocusXpPerMinute = 3;

    /// <summary>Günün serisini sürdürmenin XP'si. Bir günde kaç seans yapılırsa yapılsın bir kez verilir.</summary>
    public const int StreakXp = 10;

    /// <summary>Bir seansın XP vermesi için gereken en kısa çalışma.</summary>
    public static readonly TimeSpan MinWorkedForXp = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Çalışılan sürenin XP'si. Yarım kalan dakika sayılmaz.
    /// Seansın tamamlanması gerekmez, duraklamalar süreden önceden düşülmüş olmalıdır.
    /// </summary>
    public static int GetFocusXp(TimeSpan worked)
    {
        if (worked < MinWorkedForXp)
        {
            return 0;
        }

        // Tam sayı bölmesi kalanı atar: 24 dakika 59 saniye, 24 dakika sayılır.
        int fullMinutes = (int)(worked.Ticks / TimeSpan.TicksPerMinute);

        return fullMinutes * FocusXpPerMinute;
    }

    /// <summary>Tamamlanan görevin XP'si.</summary>
    public static int GetTaskXp(TaskSize size) => size switch
    {
        TaskSize.Small => 10,
        TaskSize.Medium => 25,
        TaskSize.Large => 60,
        _ => throw new ArgumentOutOfRangeException(nameof(size)),
    };

    /// <summary>Verilen XP'yi tek seansta kazandıran en kısa çalışma, dakika olarak.</summary>
    public static int GetMinutesForXp(int xp)
    {
        // Yukarı yuvarlanır: 280 XP için 93 dakika yetmez, 94 gerekir.
        int minutes = (xp + FocusXpPerMinute - 1) / FocusXpPerMinute;

        return Math.Max(minutes, (int)MinWorkedForXp.TotalMinutes);
    }
}
