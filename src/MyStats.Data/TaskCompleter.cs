using Microsoft.Data.Sqlite;
using MyStats.Domain;

namespace MyStats.Data;

/// <summary>
/// Görevi tamamlar veya geri alır ve XP'sini yazar. İkisi aynı transaction içindedir: ya ikisi de yazılır ya hiçbiri.
/// </summary>
/// <param name="timeZone">XP'nin hangi yerel güne yazılacağını belirler.</param>
public class TaskCompleter(Database database, TimeZoneInfo timeZone)
{
    /// <summary>Görevi tamamlar ve büyüklüğü kadar XP yazar. Tekrarlanırsa ikinci kez XP vermez.</summary>
    /// <returns>Tamamlanmış görev.</returns>
    public UserTask Complete(UserTask task, DateTimeOffset now)
    {
        UserTask completed = task.Complete(now);
        DateOnly day = LocalDay.Of(completed.CompletedAt!.Value, timeZone);
        Save(completed, now, day, XpRules.GetTaskXp(completed.Size));

        return completed;
    }

    /// <summary>Görevi yeniden açar ve XP'sini eksi değerli satırla geri alır.</summary>
    /// <returns>Yeniden açılmış görev.</returns>
    public UserTask Reopen(UserTask task, DateTimeOffset now)
    {
        UserTask reopened = task.Reopen();
        Save(reopened, now, rewardDay: null, xp: 0);

        return reopened;
    }

    private void Save(UserTask task, DateTimeOffset now, DateOnly? rewardDay, int xp)
    {
        XpSource source = XpSource.ForTask(task.Id);
        using SqliteConnection connection = database.OpenConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();

        TaskRepository.Update(transaction, task, now);

        // Pazartesi tamamlanıp salı geri alınan görevin XP'si pazartesiden düşülür.
        // Yalnızca bugüne bakılsaydı eski ödül kalır, yeniden tamamlanınca ikincisi eklenirdi.
        foreach (DateOnly day in XpRepository.GetDaysWithNet(transaction, source).Where(day => day != rewardDay))
        {
            XpRepository.SetNet(transaction, source, day, 0, now);
        }

        if (rewardDay != null)
        {
            XpRepository.SetNet(transaction, source, rewardDay.Value, xp, now);
        }

        transaction.Commit();
    }
}
