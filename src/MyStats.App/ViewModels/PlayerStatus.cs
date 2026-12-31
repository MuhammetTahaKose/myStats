using System.Globalization;
using MyStats.Data;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>
/// Panodaki seviye, seri, bugün ve sıradaki adım: kayıtları ekranda okunacak yazılara çevirir (view model).
/// </summary>
/// <remarks>MainWindow.xaml bu özellikleri adlarıyla okur: {Binding LevelText} gibi.</remarks>
public class PlayerStatus
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <param name="totals">Bugünün toplamları.</param>
    /// <param name="goalMinutes">Günlük odak hedefi.</param>
    /// <param name="summary">Seans yeni bittiyse sonucu, yoksa null.</param>
    public PlayerStatus(XpSnapshot xp, DateOnly today, DayTotals totals, int goalMinutes, SessionSummary? summary)
    {
        LevelProgress level = LevelProgress.FromTotalXp(xp.TotalXp);
        Streak streak = Streak.FromWorkedDays(xp.WorkedDays, today);

        LevelText = $"Seviye {level.Level}";
        XpText = $"{level.XpIntoLevel} / {level.XpIntoLevel + level.XpToNextLevel} XP";
        LevelRatio = summary?.OldRatio ?? level.Ratio;
        StreakText = $"{streak.Days} gün";
        StreakNote = DescribeStreak(streak, isTodayWorked: xp.WorkedDays.Contains(today));
        TodayFocusText = DurationText.Format(totals.Focus);
        GoalRatio = Math.Min(1, totals.Focus.TotalMinutes / goalMinutes);
        GoalText = DescribeGoal(totals.Focus, goalMinutes);
        TodayTasksText = totals.CompletedTasks.ToString(CultureInfo.InvariantCulture);
        NextStepText = DescribeNextStep(level, xp.TotalXp);
        RewardText = summary == null ? "" : DescribeReward(summary);
        LevelUpText = summary is { IsLevelUp: true } ? $"{level.Level}. seviyeye ulaştın" : "";
    }

    public string LevelText { get; }

    public string XpText { get; }

    /// <summary>
    /// Seviye çubuğunun beyaz kısmı, 0 ile 1 arası. Özet gösterilirken yalnızca eski XP'dir, yenisi kırmızı çizilir.
    /// </summary>
    public double LevelRatio { get; }

    public string StreakText { get; }

    /// <summary>Serinin altındaki açıklama. Söylenecek bir şey yoksa boştur.</summary>
    public string StreakNote { get; }

    /// <summary>Bugün biten seansların toplam süresi.</summary>
    public string TodayFocusText { get; }

    /// <summary>Günlük hedefin ne kadarı doldu, 0 ile 1 arası.</summary>
    public double GoalRatio { get; }

    /// <summary>Günlük hedefe kalan süre.</summary>
    public string GoalText { get; }

    /// <summary>Bugün tamamlanan görev sayısı.</summary>
    public string TodayTasksText { get; }

    public string NextStepText { get; }

    /// <summary>Kazanılan XP'nin nereden geldiği. Özet yoksa boştur.</summary>
    public string RewardText { get; }

    /// <summary>Seviye atlandıysa yeni seviye, atlanmadıysa boş.</summary>
    public string LevelUpText { get; }

    private static string DescribeGoal(TimeSpan focus, int goalMinutes)
    {
        // Ekrandaki süre tam dakikadır. Kalan da ondan hesaplanır ki ikisinin toplamı hedefi versin.
        int left = goalMinutes - (int)focus.TotalMinutes;
        string goal = DurationText.Format(TimeSpan.FromMinutes(goalMinutes));

        if (left == goalMinutes)
        {
            return $"Hedef {goal}";
        }

        return left > 0
            ? $"Hedef {goal}, {DurationText.Format(TimeSpan.FromMinutes(left))} kaldı"
            : $"Hedef {goal}, tamam";
    }

    private static string DescribeReward(SessionSummary summary)
    {
        if (summary.GainedXp == 0)
        {
            return $"XP için en az {XpRules.MinWorkedForXp.TotalMinutes} dakika çalışmak gerekir";
        }

        List<string> parts = [];

        if (summary.FocusXp > 0)
        {
            parts.Add($"odak {summary.FocusXp}");
        }

        if (summary.StreakXp > 0)
        {
            parts.Add($"günün serisi {summary.StreakXp}");
        }

        if (summary.TaskXp > 0)
        {
            parts.Add($"görev {summary.TaskXp}");
        }

        string text = string.Join(", ", parts);

        return char.ToUpper(text[0], Turkish) + text[1..];
    }

    private static string DescribeStreak(Streak streak, bool isTodayWorked)
    {
        // Biten seri için suçlayan bir şey yazılmaz, yalnızca yapılabilecek olan söylenir.
        if (streak.Days == 0)
        {
            return "Yeni seri bugün başlayabilir";
        }

        return (isTodayWorked, streak.IsRestDayUsed) switch
        {
            (true, true) => "Bugün tamam, dinlenme kullanıldı",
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
