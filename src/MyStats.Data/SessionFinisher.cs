using Microsoft.Data.Sqlite;
using MyStats.Domain;

namespace MyStats.Data;

/// <summary>
/// Biten seansı XP'siyle birlikte kaydeder. İki tabloya da aynı transaction içinde yazılır:
/// biri yazılamazsa diğeri de geri alınır.
/// </summary>
/// <param name="timeZone">Seansın hangi yerel güne yazılacağını belirler.</param>
public class SessionFinisher(Database database, TimeZoneInfo timeZone)
{
    /// <summary>Seansın bitişini, XP'sini ve günün ilk ödülüyse seri XP'sini yazar. Tekrar çağrılabilir.</summary>
    public void Finish(FocusSession session, DateTimeOffset now)
    {
        using SqliteConnection connection = database.OpenConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();

        FocusSessionRepository.Update(transaction, session, now);
        Award(transaction, session, now);

        transaction.Commit();
    }

    /// <summary>
    /// Hiç XP satırı olmayan biten seansların XP'sini yazar. v0.2.0 ile yapılmış seanslar böyle tamamlanır.
    /// Her açılışta çağrılabilir. XP'si geri alınmış seansın satırları olduğu için ona yeniden XP verilmez.
    /// </summary>
    public void AwardMissing(DateTimeOffset now)
    {
        using SqliteConnection connection = database.OpenConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();

        foreach (FocusSession session in FocusSessionRepository.GetFinishedWithoutXp(transaction))
        {
            Award(transaction, session, now);
        }

        transaction.Commit();
    }

    private void Award(SqliteTransaction transaction, FocusSession session, DateTimeOffset now)
    {
        DateTimeOffset endedAt = session.EndedAt
            ?? throw new ArgumentException("Bitmemiş seans XP alamaz.", nameof(session));

        XpSource source = XpSource.ForSession(session.Id);

        // Bilgisayarın saat dilimi sonradan değişse de seans ilk yazıldığı günde kalır.
        // Yoksa aynı seans ikinci bir güne ikinci kez XP yazardı.
        DateOnly day = XpRepository.FindDay(transaction, source) ?? LocalDay.Of(session, timeZone);

        XpRepository.SetNet(transaction, source, day, XpRules.GetFocusXp(session.GetWorked(endedAt)), now);

        // Seri ödülü "ilk seans mı" diye değil "o gün XP veren seans var mı" diye sorularak verilir.
        bool isDayWorked = XpRepository.GetFocusXpOfDay(transaction, day) > 0;
        XpRepository.SetNet(transaction, XpSource.ForStreak(day), day, isDayWorked ? XpRules.StreakXp : 0, now);
    }
}
