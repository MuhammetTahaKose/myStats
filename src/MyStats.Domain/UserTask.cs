namespace MyStats.Domain;

/// <summary>
/// Yapılacak bir görev. Değişmez (immutable): her değişiklik yeni bir nesne verir, eskisi olduğu gibi kalır.
/// Yeni hali kaydedilemezse elde hâlâ eski ve doğru görev vardır.
/// </summary>
/// <remarks>Adı Task değil, çünkü .NET'te Task arka planda çalışan işin adıdır.</remarks>
public record UserTask
{
    public const int MaxTitleLength = 80;

    private UserTask(Guid id, string title, TaskSize size, DateTimeOffset? completedAt)
    {
        Id = id;
        Title = CleanTitle(title);
        Size = size;
        CompletedAt = completedAt;
    }

    /// <summary>Yeni bir görev oluşturur ve ona yeni bir kimlik verir.</summary>
    /// <exception cref="ArgumentException">Ad boş veya çok uzun.</exception>
    public static UserTask Create(string title, TaskSize size) => new(Guid.NewGuid(), title, size, completedAt: null);

    /// <summary>Daha önce kaydedilmiş görevi değerlerinden yeniden kurar.</summary>
    public static UserTask Restore(Guid id, string title, TaskSize size, DateTimeOffset? completedAt) =>
        new(id, title, size, completedAt);

    public Guid Id { get; }

    public string Title { get; private init; }

    public TaskSize Size { get; private init; }

    /// <summary>Tamamlandığı an. Görev açıksa null olur.</summary>
    public DateTimeOffset? CompletedAt { get; private init; }

    public bool IsCompleted => CompletedAt != null;

    /// <summary>Ad, baştaki ve sondaki boşluklar atılınca dolu ve yeterince kısaysa doğru olur.</summary>
    public static bool IsValidTitle(string title) => title.Trim().Length is > 0 and <= MaxTitleLength;

    /// <summary>Açık görevin adını ve büyüklüğünü değiştirir.</summary>
    /// <exception cref="InvalidOperationException">
    /// Görev tamamlanmış. Büyüklüğü değişseydi verilmiş XP ile görev birbirini tutmazdı.
    /// </exception>
    public UserTask Edit(string title, TaskSize size)
    {
        if (IsCompleted)
        {
            throw new InvalidOperationException("Tamamlanmış görev değiştirilemez, önce geri alınmalı.");
        }

        return this with { Title = CleanTitle(title), Size = size };
    }

    /// <summary>Görevi tamamlar. Zaten tamamlanmışsa ilk tamamlanma anı korunur.</summary>
    public UserTask Complete(DateTimeOffset now) => IsCompleted ? this : this with { CompletedAt = now };

    public UserTask Reopen() => this with { CompletedAt = null };

    private static string CleanTitle(string title) => IsValidTitle(title)
        ? title.Trim()
        : throw new ArgumentException($"Görev adı 1 ile {MaxTitleLength} karakter arasında olmalı.", nameof(title));
}
