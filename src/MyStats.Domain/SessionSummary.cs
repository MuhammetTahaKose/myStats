namespace MyStats.Domain;

/// <summary>
/// Biten bir seansın sonucu. Oluşturulduktan sonra değişmez (immutable),
/// ekran bu yüzden özeti istediği kadar yeniden çizebilir.
/// </summary>
/// <param name="Worked">Çalışılan süre, duraklamalar düşülmüş.</param>
/// <param name="IsCompleted">Seçilen sürenin tamamı çalışıldı mı?</param>
/// <param name="FocusXp">Çalışılan dakikaların XP'si.</param>
/// <param name="StreakXp">Günün ilk XP veren seansıysa seri XP'si, değilse 0.</param>
/// <param name="TaskXp">Seansın görevi özetteyken tamamlandıysa onun XP'si, değilse 0.</param>
/// <param name="Before">Seanstan önceki seviye.</param>
/// <param name="After">Seanstan ve görevden sonraki seviye.</param>
public record SessionSummary(
    TimeSpan Worked,
    bool IsCompleted,
    int FocusXp,
    int StreakXp,
    int TaskXp,
    LevelProgress Before,
    LevelProgress After)
{
    public int GainedXp => FocusXp + StreakXp + TaskXp;

    public bool IsLevelUp => After.Level > Before.Level;

    /// <summary>Şu anki seviye çubuğunun seanstan önce dolu olan kısmı. Yeni seviyede her şey yenidir, 0 olur.</summary>
    public double OldRatio => IsLevelUp ? 0 : Before.Ratio;

    /// <param name="session">Biten seans.</param>
    /// <param name="totalXpBefore">Seans kaydedilmeden önceki toplam XP.</param>
    /// <param name="totalXpAfter">Kaydedildikten sonra veritabanından yeniden okunan toplam XP.</param>
    public static SessionSummary Create(FocusSession session, int totalXpBefore, int totalXpAfter)
    {
        DateTimeOffset endedAt = session.EndedAt
            ?? throw new ArgumentException("Bitmemiş seansın özeti olmaz.", nameof(session));

        TimeSpan worked = session.GetWorked(endedAt);
        int focusXp = XpRules.GetFocusXp(worked);

        return new SessionSummary(
            worked,
            IsCompleted: session.IsFinished(endedAt),
            focusXp,
            StreakXp: totalXpAfter - totalXpBefore - focusXp,
            TaskXp: 0,
            LevelProgress.FromTotalXp(totalXpBefore),
            LevelProgress.FromTotalXp(totalXpAfter));
    }

    /// <summary>Görev tamamlanınca veya geri alınınca özetin yeni hali. Eski özet değişmez.</summary>
    /// <param name="taskXp">Görevin XP'si, geri alındıysa 0.</param>
    /// <param name="totalXp">Görev kaydedildikten sonra veritabanından yeniden okunan toplam XP.</param>
    public SessionSummary WithTaskXp(int taskXp, int totalXp) =>
        this with { TaskXp = taskXp, After = LevelProgress.FromTotalXp(totalXp) };
}
