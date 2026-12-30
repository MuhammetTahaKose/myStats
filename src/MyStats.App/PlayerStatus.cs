using MyStats.Data;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>
/// Panodaki seviye, seri ve sıradaki adım: kayıtları ekranda okunacak yazılara çevirir (view model).
/// </summary>
/// <remarks>MainWindow.xaml bu özellikleri adlarıyla okur: {Binding LevelText} gibi.</remarks>
public class PlayerStatus
{
    public PlayerStatus(XpSnapshot xp, DateOnly today)
    {
        LevelProgress level = LevelProgress.FromTotalXp(xp.TotalXp);
        Streak streak = Streak.FromWorkedDays(xp.WorkedDays, today);

        LevelText = $"Seviye {level.Level}";
        XpText = $"{level.XpIntoLevel} / {level.XpIntoLevel + level.XpToNextLevel} XP";
        LevelRatio = level.Ratio;
        StreakText = $"{streak.Days} gün";
        StreakNote = DescribeStreak(streak, isTodayWorked: xp.WorkedDays.Contains(today));
        NextStepText = DescribeNextStep(level, xp.TotalXp);
    }

    public string LevelText { get; }

    public string XpText { get; }

    /// <summary>Seviye çubuğunun dolu kısmı, 0 ile 1 arası.</summary>
    public double LevelRatio { get; }

    public string StreakText { get; }

    /// <summary>Serinin altındaki açıklama. Söylenecek bir şey yoksa boştur.</summary>
    public string StreakNote { get; }

    public string NextStepText { get; }

    private static string DescribeStreak(Streak streak, bool isTodayWorked)
    {
        // Biten seri için suçlayan bir şey yazılmaz, yalnızca yapılabilecek olan söylenir.
        if (streak.Days == 0)
        {
            return "Yeni seri bugün başlayabilir";
        }

        return (isTodayWorked, streak.IsRestDayUsed) switch
        {
            (true, true) => "Bugün tamam, bu haftanın dinlenmesi kullanıldı",
            (true, false) => "Bugün tamam",
            (false, true) => "Bu haftanın dinlenmesi kullanıldı",
            (false, false) => "",
        };
    }

    private static string DescribeNextStep(LevelProgress level, int totalXp)
    {
        int nextLevel = level.Level + 1;
        int minutes = XpRules.GetMinutesForXp(level.XpToNextLevel);

        return totalXp == 0
            ? $"İlk adım: {minutes} dakikalık odak seni {nextLevel}. seviyeye taşır"
            : $"{nextLevel}. seviyeye {level.XpToNextLevel} XP kaldı: {minutes} dakikalık odak";
    }
}
