using System.Collections.ObjectModel;
using System.Windows.Input;
using MyStats.Data;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>Görevler ekranının mantığı: ekleme, düzenleme, silme, tamamlama ve geri alma.</summary>
public class TasksViewModel : ObservableObject
{
    private readonly TaskRepository _repository;
    private readonly TaskCompleter _completer;
    private readonly PlayerProgress _progress;
    private readonly SaveGuard _guard;
    private readonly IDialogs _dialogs;
    private readonly TimeProvider _clock;

    // Üstteki form ya yeni görev ekler (null) ya da bu satırı düzenler.
    private TaskItem? _editing;

    public TasksViewModel(
        TaskRepository repository,
        TaskCompleter completer,
        PlayerProgress progress,
        SaveGuard guard,
        IDialogs dialogs,
        TimeProvider clock)
    {
        _repository = repository;
        _completer = completer;
        _progress = progress;
        _guard = guard;
        _dialogs = dialogs;
        _clock = clock;

        SaveCommand = new RelayCommand(Save);
        CancelEditCommand = new RelayCommand(ClearForm);
        EditCommand = new RelayCommand<TaskItem>(BeginEdit);
        ToggleCommand = new RelayCommand<TaskItem>(Toggle);
        DeleteCommand = new RelayCommand<TaskItem>(Delete);
        Reload();
    }

    /// <summary>Bir görev eklenince, değişince veya silinince haber verir. O anda kayıt tamamlanmıştır.</summary>
    public event Action? Changed;

    /// <summary>Formdaki görevi ekler veya düzenlenen görevi kaydeder.</summary>
    public ICommand SaveCommand { get; }

    public ICommand CancelEditCommand { get; }

    public ICommand EditCommand { get; }

    /// <summary>Açık görevi tamamlar, tamamlanmış görevi geri alır.</summary>
    public ICommand ToggleCommand { get; }

    public ICommand DeleteCommand { get; }

    /// <summary>Açık görevler üstte, tamamlananlar altta.</summary>
    public ObservableCollection<TaskItem> Items { get; } = [];

    /// <summary>Formdaki ad. Ekran buraya yazar, bu yüzden geçersiz bir metin de olabilir.</summary>
    public string TitleText
    {
        get;
        set
        {
            if (Set(ref field, value))
            {
                ErrorText = "";
            }
        }
    } = "";

    public TaskSize Size
    {
        get;
        set
        {
            if (Set(ref field, value))
            {
                Notify(nameof(HintText));
            }
        }
    } = TaskSize.Medium;

    public string ErrorText
    {
        get;
        private set
        {
            if (Set(ref field, value))
            {
                Notify(nameof(HasError));
                Notify(nameof(HintText));
            }
        }
    } = "";

    public bool HasError => ErrorText != "";

    /// <summary>Formun altındaki tek satır: hata varsa hata, yoksa seçilen büyüklüğün XP'si.</summary>
    public string HintText => HasError ? ErrorText : $"Tamamlayınca {XpRules.GetTaskXp(Size)} XP";

    public bool IsEditing => _editing != null;

    public string SaveText => IsEditing ? "Kaydet" : "Ekle";

    private DateTimeOffset Now => _clock.GetUtcNow();

    /// <summary>
    /// Listeyi kayıtlardan yeniden okur ve sıralar. Ekran her açıldığında çağrılır.
    /// Tamamlanan görev o ana kadar yerinde durur: liste tıklarken kaymaz ve yanlış basış hemen geri alınabilir.
    /// </summary>
    public void Reload()
    {
        Items.Clear();

        foreach (UserTask task in _repository.GetAll())
        {
            Items.Add(new TaskItem(task));
        }
    }

    private void Save()
    {
        if (!UserTask.IsValidTitle(TitleText))
        {
            ErrorText = string.IsNullOrWhiteSpace(TitleText)
                ? "Görevin adını yazın."
                : $"Ad en fazla {UserTask.MaxTitleLength} karakter olabilir.";
            return;
        }

        if (_editing == null ? TryAdd() : TryChange(_editing))
        {
            ClearForm();
            Changed?.Invoke();
        }
    }

    private bool TryAdd()
    {
        UserTask task = UserTask.Create(TitleText, Size);

        if (!_guard.Try(() => _repository.Add(task, Now)))
        {
            return false;
        }

        Items.Insert(0, new TaskItem(task));
        return true;
    }

    private bool TryChange(TaskItem item)
    {
        UserTask changed = item.Task.Edit(TitleText, Size);

        if (!_guard.Try(() => _repository.Update(changed, Now)))
        {
            return false;
        }

        // Liste bu arada yeniden okunduysa ekrandaki satır başka bir nesnedir, kimliğinden bulunur.
        foreach (TaskItem shown in Items.Where(shown => shown.Task.Id == changed.Id))
        {
            shown.Task = changed;
        }

        return true;
    }

    private void BeginEdit(TaskItem item)
    {
        SetEditing(item);
        TitleText = item.Title;
        Size = item.Task.Size;
    }

    private void ClearForm()
    {
        SetEditing(null);
        TitleText = "";
        ErrorText = "";
    }

    private void SetEditing(TaskItem? item)
    {
        _editing = item;
        Notify(nameof(IsEditing));
        Notify(nameof(SaveText));
    }

    private void Toggle(TaskItem item)
    {
        CancelEditOf(item);

        // Görev ancak kaydedildikten sonra değişir. Kaydedilemezse satır eski halinde kalır.
        bool isSaved = _guard.Try(() =>
        {
            item.Task = item.IsCompleted ? _completer.Reopen(item.Task, Now) : _completer.Complete(item.Task, Now);
            _progress.Reload();
        });

        if (isSaved)
        {
            Changed?.Invoke();
        }
    }

    private void Delete(TaskItem item)
    {
        string question = item.IsCompleted
            ? $"\"{item.Title}\" silinsin mi? Kazandığın XP kalır."
            : $"\"{item.Title}\" silinsin mi?";

        if (_dialogs.Confirm(question) && _guard.Try(() => _repository.Delete(item.Task.Id, Now)))
        {
            CancelEditOf(item);
            Items.Remove(item);
            Changed?.Invoke();
        }
    }

    // Tamamlanan veya silinen görev artık düzenlenemez, formda açıksa form boşalır.
    private void CancelEditOf(TaskItem item)
    {
        if (_editing?.Task.Id == item.Task.Id)
        {
            ClearForm();
        }
    }
}
