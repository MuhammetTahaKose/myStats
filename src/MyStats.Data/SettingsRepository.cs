using System.Globalization;
using Microsoft.Data.Sqlite;
using MyStats.Domain;

namespace MyStats.Data;

/// <summary>Ayarları veritabanına yazar ve oradan okur. settings tablosunun SQL'i buradadır.</summary>
public class SettingsRepository(Database database)
{
    private const string DailyGoal = "daily_goal_minutes";
    private const string Break = "break_minutes";
    private const string Notifications = "show_notifications";
    private const string MiniTimer = "show_mini_timer";
    private const string Shortcut = "use_shortcut";

    private const string AutomaticBreak = "auto";

    /// <summary>
    /// Kayıtlı ayarlar. Yazılmamış veya anlaşılmayan bir ayarın varsayılanı gelir:
    /// yanlış bir tercih yüzünden seanslara ulaşılamaması, tercihin unutulmasından kötüdür.
    /// </summary>
    public Settings Get()
    {
        Dictionary<string, string> values = ReadValues();
        Settings defaults = new();

        return new Settings
        {
            DailyGoalMinutes = ReadNumber(values, DailyGoal) is { } goal && Settings.IsValidDailyGoal(goal)
                ? goal
                : defaults.DailyGoalMinutes,
            BreakMinutes = ReadNumber(values, Break) is { } minutes && Settings.BreakChoices.Contains(minutes)
                ? minutes
                : defaults.BreakMinutes,
            ShowNotifications = ReadSwitch(values, Notifications) ?? defaults.ShowNotifications,
            ShowMiniTimer = ReadSwitch(values, MiniTimer) ?? defaults.ShowMiniTimer,
            UseShortcut = ReadSwitch(values, Shortcut) ?? defaults.UseShortcut,
        };
    }

    /// <summary>Bütün ayarları yazar. Değeri değişmeyen satıra dokunulmaz.</summary>
    public void Save(Settings settings, DateTimeOffset now)
    {
        // Upsert: anahtar yoksa satır eklenir, varsa güncellenir. excluded, eklenmek istenen satırdır.
        const string sql =
            """
            INSERT INTO settings (id, key, value, created_at, updated_at)
            VALUES ($id, $key, $value, $now, $now)
            ON CONFLICT (key) DO UPDATE
            SET value = excluded.value, updated_at = excluded.updated_at
            WHERE value <> excluded.value
            """;

        Dictionary<string, string> values = new()
        {
            [DailyGoal] = FromNumber(settings.DailyGoalMinutes),
            [Break] = settings.BreakMinutes is { } minutes ? FromNumber(minutes) : AutomaticBreak,
            [Notifications] = FromSwitch(settings.ShowNotifications),
            [MiniTimer] = FromSwitch(settings.ShowMiniTimer),
            [Shortcut] = FromSwitch(settings.UseShortcut),
        };

        using SqliteConnection connection = database.OpenConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();

        foreach ((string key, string value) in values)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            command.Parameters.AddWithValue("$id", Guid.NewGuid().ToString());
            command.Parameters.AddWithValue("$key", key);
            command.Parameters.AddWithValue("$value", value);
            command.Parameters.AddWithValue("$now", SqlText.FromMoment(now));
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    private Dictionary<string, string> ReadValues()
    {
        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT key, value FROM settings WHERE deleted_at IS NULL";

        using SqliteDataReader reader = command.ExecuteReader();
        Dictionary<string, string> values = [];

        while (reader.Read())
        {
            values[reader.GetString(0)] = reader.GetString(1);
        }

        return values;
    }

    private static int? ReadNumber(Dictionary<string, string> values, string key) =>
        values.TryGetValue(key, out string? text)
        && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int number)
            ? number
            : null;

    private static bool? ReadSwitch(Dictionary<string, string> values, string key) =>
        values.GetValueOrDefault(key) switch
        {
            "on" => true,
            "off" => false,
            _ => null,
        };

    private static string FromNumber(int number) => number.ToString(CultureInfo.InvariantCulture);

    private static string FromSwitch(bool isOn) => isOn ? "on" : "off";
}
