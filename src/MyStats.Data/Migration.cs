using System.Globalization;
using System.Reflection;

namespace MyStats.Data;

/// <summary>Veritabanının yapısını bir adım ileri götüren numaralı SQL.</summary>
public record Migration(int Number, string Sql)
{
    /// <summary>
    /// Migrations klasöründeki dosyaları numara sırasıyla okur. Numara, dosya adının başındadır:
    /// "001_create_focus_sessions.sql" dosyasının numarası 1'dir.
    /// </summary>
    public static IReadOnlyList<Migration> LoadAll()
    {
        // Dosyalar diskte değil, derlenen .dll'in içindedir (embedded resource).
        Assembly assembly = typeof(Migration).Assembly;
        List<Migration> migrations = [];

        foreach (string name in assembly.GetManifestResourceNames().Where(name => name.EndsWith(".sql")))
        {
            using Stream stream = assembly.GetManifestResourceStream(name)!;
            using StreamReader reader = new(stream);

            int number = int.Parse(name.Split('_')[0], CultureInfo.InvariantCulture);
            migrations.Add(new Migration(number, reader.ReadToEnd()));
        }

        return migrations.OrderBy(migration => migration.Number).ToList();
    }
}
