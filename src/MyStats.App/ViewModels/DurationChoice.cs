namespace MyStats.App;

/// <summary>Seans süresi için sunulan seçenekler. Aynı anda yalnızca biri seçilidir.</summary>
public enum DurationChoice
{
    Short,
    Medium,
    Long,

    /// <summary>Dakikayı kullanıcı yazar.</summary>
    Custom,
}
