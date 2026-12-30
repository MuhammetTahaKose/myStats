namespace MyStats.Domain;

/// <summary>
/// Toplam XP'nin karşılığı olan seviye ve o seviyenin içindeki ilerleme.
/// Saklanmaz, her seferinde toplam XP'den yeniden hesaplanır.
/// </summary>
/// <param name="Level">Seviye, en az 1.</param>
/// <param name="XpIntoLevel">Bu seviyenin başından beri kazanılan XP.</param>
/// <param name="XpToNextLevel">Sonraki seviyeye kalan XP, en az 1.</param>
public record LevelProgress(int Level, int XpIntoLevel, int XpToNextLevel)
{
    /// <summary>Seviyenin ne kadarının geçtiği: başında 0, yarısında 0.5. Seviye atlanınca 0'a döner.</summary>
    public double Ratio => (double)XpIntoLevel / (XpIntoLevel + XpToNextLevel);

    public static LevelProgress FromTotalXp(int totalXp)
    {
        if (totalXp < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalXp), "Toplam XP eksi olamaz.");
        }

        int level = 1;

        while (GetTotalXpForLevel(level + 1) <= totalXp)
        {
            level++;
        }

        return new LevelProgress(
            level,
            XpIntoLevel: totalXp - GetTotalXpForLevel(level),
            XpToNextLevel: GetTotalXpForLevel(level + 1) - totalXp);
    }

    /// <summary>Verilen seviyeye ulaşmak için gereken toplam XP: 25 x N x (N - 1).</summary>
    public static int GetTotalXpForLevel(int level)
    {
        if (level < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(level), "Seviye en az 1 olmalı.");
        }

        // checked: sonuç int'e sığmazsa yanlış bir sayı dönmek yerine hata verir.
        return checked(25 * level * (level - 1));
    }
}
