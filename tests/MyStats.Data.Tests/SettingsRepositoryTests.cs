using System.Globalization;
using Microsoft.Data.Sqlite;
using MyStats.Domain;

namespace MyStats.Data.Tests;

public sealed class SettingsRepositoryTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 14, 0, 0, TimeSpan.Zero);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "myStats-test-" + Guid.NewGuid());
    private readonly Database _database;
    private readonly SettingsRepository _repository;

    public SettingsRepositoryTests()
    {
        _database = new Database(Path.Combine(_folder, "test.db"));
        _database.Prepare();
        _repository = new SettingsRepository(_database);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void NothingSaved_GivesDefaults()
    {
        Assert.Equal(new Settings(), _repository.Get());
    }

    [Fact]
    public void SavedSettings_AreReadBackUnchanged()
    {
        Settings settings = new()
        {
            DailyGoalMinutes = 90,
            BreakMinutes = 10,
            ShowNotifications = false,
            ShowMiniTimer = false,
            UseShortcut = false,
        };
        _repository.Save(settings, Now);
        Assert.Equal(settings, _repository.Get());

        _repository.Save(new Settings(), Now);
        Assert.Equal(new Settings(), _repository.Get());
    }

    [Fact]
    public void SavingAgain_UpdatesOnlyChangedRow()
    {
        _repository.Save(new Settings(), Now);
        _repository.Save(new Settings { DailyGoalMinutes = 90 }, Now.AddMinutes(1));

        Assert.Equal(5, Count("1 = 1"));
        Assert.Equal(1, Count("updated_at > created_at"));
    }

    [Theory]
    [InlineData("daily_goal_minutes", "çok")]
    [InlineData("daily_goal_minutes", "0")]
    [InlineData("daily_goal_minutes", "99999999999")]
    [InlineData("break_minutes", "7")]
    [InlineData("use_shortcut", "")]
    [InlineData("gelecekteki_ayar", "1")]
    public void UnreadableSetting_FallsBackToDefault(string key, string value)
    {
        using (SqliteConnection connection = _database.OpenConnection())
        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText =
                "INSERT INTO settings (id, key, value, created_at, updated_at) VALUES ('1', $key, $value, '', '')";
            command.Parameters.AddWithValue("$key", key);
            command.Parameters.AddWithValue("$value", value);
            command.ExecuteNonQuery();
        }

        Assert.Equal(new Settings(), _repository.Get());
    }

    private int Count(string condition)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM settings WHERE {condition}";

        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }
}
