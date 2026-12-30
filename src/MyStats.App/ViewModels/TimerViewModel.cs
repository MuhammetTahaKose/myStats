using System.Globalization;
using System.Windows.Input;
using MyStats.Data;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>
/// Sayaç ekranının mantığı: seansı yönetir, kaydeder ve ekranda okunacak değerleri hazırlar (view model).
/// Pencereyi tanımaz, bu yüzden pencere açılmadan test edilir.
/// </summary>
/// <remarks>
/// Seans her değiştiğinde hemen kaydedilir, kapanış beklenmez: zorla kapatılan uygulamada kapanış kodu çalışmaz.
/// </remarks>
public class TimerViewModel : ObservableObject
{
    private const int MinMinutes = 1;
    private const int MaxMinutes = 180;

    private readonly FocusSessionRepository _repository;
    private readonly SessionFinisher _finisher;
    private readonly TaskRepository _tasks;
    private readonly TaskCompleter _completer;
    private readonly PlayerProgress _progress;
    private readonly SettingsStore _settings;
    private readonly SaveGuard _guard;
    private readonly TimeProvider _clock;

    // Ekranın durumu bu ikisinden ve Summary'den çıkar. Üçü de null ise ekran hazırdır, aynı anda en çok biri doludur.
    private FocusSession? _session;
    private Break? _break;

    // Mola kendiliğinden bittiyse hazır ekranı bunu yazar.
    private bool _isBreakOver;

    /// <param name="clock">Saat. Testler buraya ileri alınabilen sahte bir saat verir.</param>
    public TimerViewModel(
        FocusSessionRepository repository,
        SessionFinisher finisher,
        TaskRepository tasks,
        TaskCompleter completer,
        PlayerProgress progress,
        SettingsStore settings,
        SaveGuard guard,
        TimeProvider clock)
    {
        _repository = repository;
        _finisher = finisher;
        _tasks = tasks;
        _completer = completer;
        _progress = progress;
        _settings = settings;
        _guard = guard;
        _clock = clock;

        StartCommand = new RelayCommand(Start);
        PauseCommand = new RelayCommand(Pause);
        ResumeCommand = new RelayCommand(Resume);
        EndCommand = new RelayCommand(End);
        NewSessionCommand = new RelayCommand(StartOver);
        StartBreakCommand = new RelayCommand(StartBreak);
        EndBreakCommand = new RelayCommand(EndBreak);
        ToggleTaskCommand = new RelayCommand(ToggleTask);
        ToggleCommand = new RelayCommand(Toggle);

        // Önceki açılıştan yarım kalan seans, yoksa null.
        _session = repository.GetActive();
        _progress.PropertyChanged += (_, _) => ShowStatus();
        _settings.PropertyChanged += (_, _) =>
        {
            Notify(nameof(BreakText));
            ShowStatus();
        };
        Status = CreateStatus();
        ReloadTasks();
        SelectTask(_session?.TaskId);
        Update();
    }

    /// <summary>Seans bitip kaydedilince, geçmişe girecek kadar uzunsa haber verir. O anda Summary hazırdır.</summary>
    public event Action<FocusSession>? SessionFinished;

    /// <summary>Seansın veya molanın süresi dolunca haber verir. Elle bitirilince vermez, o zaman kullanıcı zaten buradadır.</summary>
    public event Action<TimerNotice>? TimeUp;

    public ICommand StartCommand { get; }

    public ICommand PauseCommand { get; }

    public ICommand ResumeCommand { get; }

    public ICommand EndCommand { get; }

    public ICommand NewSessionCommand { get; }

    /// <summary>Özetten molaya geçer.</summary>
    public ICommand StartBreakCommand { get; }

    public ICommand EndBreakCommand { get; }

    /// <summary>Özetteki görevi tamamlar, tamamlanmışsa geri alır.</summary>
    public ICommand ToggleTaskCommand { get; }

    /// <summary>Pencere görünmeden tek komutla: başlat, duraklat veya sürdür. Adı ToggleText'tedir.</summary>
    public ICommand ToggleCommand { get; }

    public TimerState State
    {
        get;
        private set
        {
            if (Set(ref field, value))
            {
                Notify(nameof(IsReady));
                Notify(nameof(IsRunning));
                Notify(nameof(IsPaused));
                Notify(nameof(IsSummary));
                Notify(nameof(IsOnBreak));
                Notify(nameof(HasSession));
                Notify(nameof(IsActive));
                Notify(nameof(ToggleText));
            }
        }
    }

    public bool IsReady => State == TimerState.Ready;

    public bool IsRunning => State == TimerState.Running;

    public bool IsPaused => State == TimerState.Paused;

    public bool IsSummary => State == TimerState.Summary;

    public bool IsOnBreak => State == TimerState.Break;

    /// <summary>Bitirilebilecek bir seans var mı?</summary>
    public bool HasSession => State is TimerState.Running or TimerState.Paused or TimerState.SaveFailed;

    /// <summary>Seans veya mola var mı? Varsa pencere kapatılınca uygulama tepside çalışmaya devam eder.</summary>
    public bool IsActive => HasSession || IsOnBreak;

    public string ToggleText => State switch
    {
        TimerState.Running => "Duraklat",
        TimerState.Paused => "Sürdür",
        TimerState.SaveFailed => "Bitir",
        _ => "Başlat",
    };

    /// <summary>Tepsi simgesinin üstüne gelince çıkan yazı, örneğin "24:10, Odak".</summary>
    public string TrayText { get; private set => Set(ref field, value); } = "";

    /// <summary>Halkanın ortasındaki büyük yazı: kalan süre, özette çalışılan süre.</summary>
    public string TimeText { get; private set => Set(ref field, value); } = "";

    public string StatusText { get; private set => Set(ref field, value); } = "";

    /// <summary>Halkanın dolu kısmı, 0 ile 1 arası.</summary>
    public double RingProgress { get; private set => Set(ref field, value); }

    /// <summary>Seçilen süre. Seans bitince de korunur.</summary>
    public DurationChoice Duration
    {
        get;
        set
        {
            if (Set(ref field, value))
            {
                Notify(nameof(IsCustomDuration));
                ErrorText = "";
                Update();
            }
        }
    } = DurationChoice.Short;

    public bool IsCustomDuration => Duration == DurationChoice.Custom;

    /// <summary>Özel sürenin kutusundaki metin. Ekran bu özelliğe yazar, bu yüzden geçersiz bir metin de olabilir.</summary>
    public string MinutesText
    {
        get;
        set
        {
            if (Set(ref field, value))
            {
                ErrorText = "";
                Update();
            }
        }
    } = "25";

    public string ErrorText { get; private set => Set(ref field, value); } = "";

    /// <summary>Seçicinin satırları: "Görevsiz" ve açık görevler.</summary>
    public IReadOnlyList<TaskChoice> TaskChoices { get; private set => Set(ref field, value); } = [];

    /// <summary>Sıradaki seansın görevi.</summary>
    public TaskChoice SelectedTask
    {
        get;
        set
        {
            // Liste yenilenirken ComboBox bir an seçimsiz kalır ve null yazar, o an yok sayılır.
            if (value != null)
            {
                Set(ref field, value);
            }
        }
    } = TaskChoice.None;

    /// <summary>Süren seansın görevinin adı, görevsizse boş.</summary>
    public string SessionTaskTitle { get; private set => Set(ref field, value); } = "";

    /// <summary>Özette tamamlanabilecek görev. Görevsiz seansta veya görev seanstan önce bittiyse null.</summary>
    public TaskItem? SummaryTask { get; private set => Set(ref field, value); }

    /// <summary>Seviye, seri ve sıradaki adımın yazıları.</summary>
    public PlayerStatus Status { get; private set => Set(ref field, value); }

    /// <summary>Biten seansın sonucu, özet gösterilmiyorsa null.</summary>
    public SessionSummary? Summary
    {
        get;
        private set
        {
            if (Set(ref field, value))
            {
                Notify(nameof(BreakText));
            }
        }
    }

    /// <summary>Mola düğmesinin yazısı, örneğin "5 dk mola".</summary>
    public string BreakText =>
        Summary == null ? "" : $"{DurationText.Format(_settings.Current.GetBreakDuration(Summary.Worked))} mola";

    private DateTimeOffset Now => _clock.GetUtcNow();

    /// <summary>
    /// Saniyede birkaç kez çağrılır. Süreyi saymaz, zaman damgasından yeniden okur.
    /// Süresi dolan seansı bitirir, uygulama kapalıyken dolduysa da.
    /// </summary>
    public void Tick()
    {
        TimerNotice? notice = null;

        // EndedAt dolunca koşul bir daha sağlanmaz, bu yüzden bitiş yalnızca bir kez yazılır.
        if (_session is { EndedAt: null } && _session.IsFinished(Now))
        {
            EndSession();
            notice = Summary == null
                ? null
                : new TimerNotice("Seans bitti", DescribeResult(Summary));
        }
        else if (_break?.IsFinished(Now) == true)
        {
            _break = null;
            _isBreakOver = true;
            notice = new TimerNotice("Mola bitti", "Sıradaki seansa hazırsın.");
        }

        Update();

        // Ekran yenilendikten sonra: dinleyen pencereyi açarsa eski durumu görmesin.
        if (notice != null)
        {
            TimeUp?.Invoke(notice);
        }
    }

    /// <summary>Uygulama gece yarısından sonra açık kaldıysa seriyi ve bugünün toplamlarını yeniler.</summary>
    public void CheckDay() => _progress.CheckDay();

    /// <summary>
    /// Görevleri yeniden okur. Görevler ekranında bir şey değişince çağrılır:
    /// duraklatılmış seansın görevi silinmiş, özetteki görev orada tamamlanmış olabilir.
    /// </summary>
    public void ReloadTasks()
    {
        IReadOnlyList<UserTask> tasks = _tasks.GetAll();
        Guid? selected = SelectedTask.TaskId;
        TaskChoices = [TaskChoice.None, .. tasks.Where(task => !task.IsCompleted).Select(TaskChoice.For)];
        SelectTask(selected);

        SessionTaskTitle = FindTask(tasks, _session?.TaskId)?.Title ?? "";

        if (Summary != null)
        {
            UserTask? task = FindTask(tasks, SummaryTask?.Task.Id);
            SummaryTask = task == null ? null : new TaskItem(task);

            // Görev silinse de verdiği XP kalır, o zaman dökümdeki sayı değişmez.
            int taskXp = task == null ? Summary.TaskXp : task.IsCompleted ? XpRules.GetTaskXp(task.Size) : 0;
            Summary = Summary.WithTaskXp(taskXp, _progress.Xp.TotalXp);
            ShowStatus();
        }
    }

    private static UserTask? FindTask(IReadOnlyList<UserTask> tasks, Guid? id) =>
        tasks.FirstOrDefault(task => task.Id == id);

    /// <summary>Verilen görevi seçer. Görev artık açık değilse "Görevsiz" seçilir.</summary>
    private void SelectTask(Guid? id)
    {
        SelectedTask = TaskChoices.FirstOrDefault(choice => choice.TaskId == id) ?? TaskChoice.None;

        // Seçim aynı kalsa da haber verilir: listesi yenilenen ComboBox onu yeniden okumalı.
        Notify(nameof(SelectedTask));
    }

    private void ToggleTask()
    {
        if (SummaryTask is not { } item)
        {
            return;
        }

        bool isSaved = _guard.Try(() =>
        {
            item.Task = item.IsCompleted ? _completer.Reopen(item.Task, Now) : _completer.Complete(item.Task, Now);
            _progress.Reload();
        });

        if (isSaved)
        {
            ReloadTasks();

            // Tamamlanınca seçiciden çıkan görev, geri alınınca yeniden seçili olur.
            if (!item.IsCompleted)
            {
                SelectTask(item.Task.Id);
            }
        }
    }

    private void Start()
    {
        if (!IsReady)
        {
            return;
        }

        if (!TryReadMinutes(out int minutes))
        {
            ErrorText = $"{MinMinutes} ile {MaxMinutes} arasında bir tam sayı yazın.";
            return;
        }

        DateTimeOffset now = Now;
        FocusSession session = new(TimeSpan.FromMinutes(minutes), now, SelectedTask.TaskId);

        // Kaydedilemeyen seans başlatılmaz.
        if (_guard.Try(() => _repository.Add(session, now)))
        {
            _session = session;
            _isBreakOver = false;
            SessionTaskTitle = session.TaskId == null ? "" : SelectedTask.Title;
            Update();
        }
    }

    private void Toggle()
    {
        switch (State)
        {
            case TimerState.Running:
                Pause();
                break;
            case TimerState.Paused:
                Resume();
                break;
            case TimerState.SaveFailed:
                End();
                break;
            default:
                // Özet açıksa kapanır, mola sürüyorsa biter.
                _break = null;
                StartOver();
                Start();
                break;
        }
    }

    private void Pause()
    {
        ChangeSession((session, now) => session.Pause(now), _repository.Update);

        // Düğmeye tam süre dolarken basıldıysa seans duraklamaz, biter.
        Tick();
    }

    private void Resume()
    {
        ChangeSession((session, now) => session.Resume(now), _repository.Update);
        Tick();
    }

    private void End()
    {
        EndSession();
        Update();
    }

    private void StartBreak()
    {
        if (Summary == null)
        {
            return;
        }

        _break = new Break(_settings.Current.GetBreakDuration(Summary.Worked), Now);
        StartOver();
    }

    private void EndBreak()
    {
        _break = null;
        Update();
    }

    /// <summary>Özeti kapatır.</summary>
    private void StartOver()
    {
        Summary = null;
        SummaryTask = null;
        ShowStatus();
        Update();
    }

    /// <summary>Seansı değiştirir ve son durumunu verilen yolla kaydeder. Kaydedilemezse false döner.</summary>
    private bool ChangeSession(
        Action<FocusSession, DateTimeOffset> change,
        Action<FocusSession, DateTimeOffset> save)
    {
        if (_session == null)
        {
            return false;
        }

        FocusSession session = _session;
        DateTimeOffset now = Now;
        change(session, now);

        return _guard.Try(() => save(session, now));
    }

    /// <summary>
    /// Seansı bitirir, XP'siyle birlikte kaydeder ve özetini hazırlar.
    /// Kaydedilemezse seans ekranda kalır, Bitir düğmesine yeniden basılabilir.
    /// </summary>
    private void EndSession()
    {
        int totalXpBefore = _progress.Xp.TotalXp;
        UserTask? task = null;

        if (_session == null || !ChangeSession((session, now) => session.End(now), FinishAndRead))
        {
            return;
        }

        FocusSession finished = _session;
        _session = null;

        // 1 dakikadan kısa çalışılan seans geçmişe girmez ve özet göstermez, ekran başa döner.
        if (finished.BelongsInHistory)
        {
            Summary = SessionSummary.Create(finished, totalXpBefore, _progress.Xp.TotalXp);
            SummaryTask = task is { IsCompleted: false } ? new TaskItem(task) : null;
        }

        ShowStatus();
        Update();

        if (Summary != null)
        {
            SessionFinished?.Invoke(finished);
        }

        // Okuma hata verirse seans bitmemiş gibi ekranda kalır ve düğmeye yeniden basılabilir.
        // Finish tekrarlanınca ikinci kez XP yazmaz.
        void FinishAndRead(FocusSession session, DateTimeOffset now)
        {
            _finisher.Finish(session, now);
            _progress.Reload();
            task = FindTask(_tasks.GetAll(), session.TaskId);
        }
    }

    /// <summary>Durumu ve yazıları seansın o anki haline göre yeniden hesaplar.</summary>
    private void Update()
    {
        DateTimeOffset now = Now;
        State = GetState(now);

        StatusText = State switch
        {
            TimerState.Running => "Odak",
            TimerState.Paused => "Duraklatıldı",
            TimerState.SaveFailed => "Kaydedilemedi",
            TimerState.Summary => Summary!.IsCompleted ? "Tamamlandı" : "Erken bitti",
            TimerState.Break => "Mola",
            _ => _isBreakOver ? "Mola bitti" : "",
        };

        if (Summary != null)
        {
            TimeText = DurationText.Format(Summary.Worked);
            RingProgress = 1;
        }
        else if (_session != null)
        {
            TimeText = FormatTime(_session.GetRemaining(now));
            RingProgress = _session.GetProgress(now);
        }
        else if (_break != null)
        {
            TimeText = FormatTime(_break.GetRemaining(now));
            RingProgress = _break.GetProgress(now);
        }
        else
        {
            TimeText = TryReadMinutes(out int minutes) ? FormatTime(TimeSpan.FromMinutes(minutes)) : "--:--";
            RingProgress = 0;
        }

        TrayText = IsReady ? "myStats" : $"{TimeText}, {StatusText}";
    }

    private TimerState GetState(DateTimeOffset now)
    {
        if (Summary != null)
        {
            return TimerState.Summary;
        }

        if (_break != null)
        {
            return TimerState.Break;
        }

        if (_session == null)
        {
            return TimerState.Ready;
        }

        // Biten seans kaydedilince _session null olur. Hâlâ buradaysa kaydedilememiştir.
        if (_session.EndedAt != null)
        {
            return TimerState.SaveFailed;
        }

        return _session.IsPaused ? TimerState.Paused : TimerState.Running;
    }

    private void ShowStatus() => Status = CreateStatus();

    private PlayerStatus CreateStatus() => new(_progress.Xp, _progress.Day, _progress.Today, _settings.Current.DailyGoalMinutes, Summary);

    private bool TryReadMinutes(out int minutes)
    {
        switch (Duration)
        {
            case DurationChoice.Short:
                minutes = 25;
                return true;
            case DurationChoice.Medium:
                minutes = 50;
                return true;
            case DurationChoice.Long:
                minutes = 90;
                return true;
        }

        // NumberStyles.None yalnızca rakam kabul eder: "-5" ve "2,5" geçersizdir.
        bool isNumber = int.TryParse(
            MinutesText.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out minutes);

        return isNumber && minutes >= MinMinutes && minutes <= MaxMinutes;
    }

    private static string FormatTime(TimeSpan time)
    {
        // Yukarı yuvarlanır: seans 25:00'dan başlar, 00:00 ancak süre gerçekten bitince görünür.
        int totalSeconds = (int)Math.Ceiling(time.TotalSeconds);

        return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }

    // Kısa seans XP kazandırmaz. "+0 XP" bir ceza gibi okunurdu, onun yerine yalnızca çalışılan süre yazılır.
    private static string DescribeResult(SessionSummary summary)
    {
        string worked = $"{DurationText.Format(summary.Worked)} odak";

        return summary.GainedXp == 0 ? worked : $"{worked}, +{summary.GainedXp} XP";
    }
}
