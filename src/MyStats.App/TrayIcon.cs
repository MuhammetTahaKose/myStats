using System.ComponentModel;
using System.IO;
using System.Windows.Forms;

namespace MyStats.App;

/// <summary>
/// Sistem tepsisindeki simge ve menüsü. WPF'te karşılığı yoktur, .NET'in diğer arayüz kütüphanesi Windows Forms'tan gelir.
/// </summary>
/// <remarks>Simge Windows'a aittir. Dispose edilmezse uygulama kapandıktan sonra da tepside görünür.</remarks>
public sealed class TrayIcon : IDisposable
{
    private readonly TimerViewModel _timer;
    private readonly NotifyIcon _icon;
    private readonly ToolStripMenuItem _toggleItem;

    public TrayIcon(TimerViewModel timer, Action open, Action toggle, Action exit)
    {
        _timer = timer;

        // Menü de pencere gibi koyu görünsün.
        Application.SetColorMode(SystemColorMode.Dark);

        _toggleItem = new ToolStripMenuItem("", null, (_, _) => toggle());

        ToolStripMenuItem openItem = new("myStats'ı aç", null, (_, _) => open());
        ContextMenuStrip menu = new();
        menu.Items.Add(openItem);
        menu.Items.Add(_toggleItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Çık", null, (_, _) => exit()));

        // Kalın yazı, simgeye tıklayınca da bunun yapılacağını anlatır.
        openItem.Font = new System.Drawing.Font(openItem.Font, System.Drawing.FontStyle.Bold);

        _icon = new NotifyIcon { Icon = LoadIcon(), ContextMenuStrip = menu };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                open();
            }
        };

        _icon.BalloonTipClicked += (_, _) => open();

        ShowTexts();
        _timer.PropertyChanged += Timer_PropertyChanged;
        _icon.Visible = true;
    }

    /// <summary>Windows bildirimi gösterir. Tıklanınca pencere açılır.</summary>
    public void ShowMessage(string title, string text) => _icon.ShowBalloonTip(5000, title, text, ToolTipIcon.None);

    /// <summary>Kısayolu menüde, yaptığı işin yanında gösterir. Boş metin kaldırır.</summary>
    public void ShowShortcut(string text) => _toggleItem.ShortcutKeyDisplayString = text;

    public void Dispose()
    {
        _timer.PropertyChanged -= Timer_PropertyChanged;
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Icon?.Dispose();
        _icon.Dispose();
    }

    private void Timer_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(TimerViewModel.TrayText) or nameof(TimerViewModel.ToggleText))
        {
            ShowTexts();
        }
    }

    private void ShowTexts()
    {
        _icon.Text = _timer.TrayText;
        _toggleItem.Text = _timer.ToggleText;
    }

    // Dosyada her boyut ayrı çizilidir, Windows'un istediği boyuta en yakın olan seçilir.
    private static System.Drawing.Icon LoadIcon()
    {
        using Stream file = System.Windows.Application.GetResourceStream(
            new Uri("Assets/app.ico", UriKind.Relative)).Stream;

        return new System.Drawing.Icon(file, SystemInformation.SmallIconSize);
    }
}
