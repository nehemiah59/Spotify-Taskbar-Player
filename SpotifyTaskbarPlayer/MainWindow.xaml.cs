using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Diagnostics;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Globalization;
using System.Windows.Media.Animation;


namespace SpotifyTaskbarPlayer;


// App ID; so windows an match taskbar icon with spotify
public partial class App : Application
{
    private const string SpotifyAppId =
        "SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify";

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

    static App()
    {
        Marshal.ThrowExceptionForHR(
            SetCurrentProcessExplicitAppUserModelID(SpotifyAppId));
    }
}

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly MediaSessionController _mediaController = new();

    /// <summary>
    /// Constants for global keyboard shortcut when app is active
    /// </summary>
    private const int HotkeyPrevious = 1;
    private const int HotkeyPlayPause = 2;
    private const int HotkeyNext = 3;

    private const int WmHotkey = 0x0312;

    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private const uint ModNoRepeat = 0x4000;

    private const uint VkF9 = 0x78;
    private const uint VkF10 = 0x79;
    private const uint VkF11 = 0x7A;

    // methods for spotify opening detection
    private readonly DispatcherTimer _spotifyWatcher = new()
    {
        Interval = TimeSpan.FromSeconds(2)
    };

    private bool? _spotifyWasRunning;

    private HwndSource? _hotkeySource;
    // API declarations for keyboard shortcut
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(
        IntPtr hWnd, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    // constructor
    public MainWindow()
    {
        InitializeComponent();

        _spotifyWatcher.Tick += SpotifyWatcher_Tick;
        SourceInitialized += MainWindow_SourceInitialized;
        Closed += MainWindow_Closed;
    }    
    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        Height = GetTaskbarThicknessInDips();

        // Align the window with the bottom-left corner of the primary screen.
        Left = 0;
        Top = SystemParameters.PrimaryScreenHeight - Height;

        _mediaController.TrackChanged += OnTrackChanged;
        _mediaController.PlaybackStateChanged += OnPlaybackStateChanged;

        CheckSpotifyStatus();
        _spotifyWatcher.Start();

        await _mediaController.StartAsync();
    }

    // Updates the visible labels on WPF's UI thread.
    private void OnTrackChanged(string title, string artist, byte[]? imageBytes)
    {
        Dispatcher.Invoke(() =>
        {
            SongTitleText.Text = title;
            //  handle scrolling animation
            UpdateSongTitleAnimation();
            ArtistText.Text = artist;
            AlbumCoverImage.Source = CreateAlbumImage(imageBytes);
        });
    }
    
    private static BitmapImage? CreateAlbumImage(byte[]? imageBytes)
    {
        if (imageBytes is null || imageBytes.Length == 0)
        {
            return null;
        }
        using var stream = new MemoryStream(imageBytes);

        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();

        return image;
    }
    private async void PreviousButton_Click(object sender, RoutedEventArgs e)
    {
        await _mediaController.SkipPreviousAsync();
    }

    private async void PlayPauseButton_Click(object sender, RoutedEventArgs e)
    {
        await _mediaController.TogglePlayPauseAsync();
    }

    private async void NextButton_Click(object sender, RoutedEventArgs e)
    {
        await _mediaController.SkipNextAsync();
    }

    private async void PreviousThumbButton_Click(object sender, EventArgs e)
    {
        await _mediaController.SkipPreviousAsync();
    }

    private async void PlayPauseThumbButton_Click(object sender, EventArgs e)
    {
        await _mediaController.TogglePlayPauseAsync();
    }

    private async void NextThumbButton_Click(object sender, EventArgs e)
    {
        await _mediaController.SkipNextAsync();
    }

    private void OnPlaybackStateChanged(bool isPlaying)
    {
        Dispatcher.Invoke(() =>
        {
            string iconPath = isPlaying
                ? "Assets/pause.png"
                : "Assets/play.png";

            var icon = new BitmapImage(
                new Uri($"pack://application:,,,/{iconPath}", UriKind.Absolute));

            icon.Freeze();

            // The middle taskbar button is at index 1:
            // previous = 0, play/pause = 1, next = 2.
            TaskbarInfo.ThumbButtonInfos[1].ImageSource = icon;
            PlayPauseTint.OpacityMask = new ImageBrush(icon)
            {
                Stretch = Stretch.Uniform
            };
        });
    }

    // Determine height of user's taskbar, set WPF height to taskbar height
    private const uint ABM_GETTASKBARPOS = 0x00000005;

    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uCallbackMessage;
        public uint uEdge;
        public NativeRect rc;
        public IntPtr lParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("shell32.dll")]
    private static extern UIntPtr SHAppBarMessage(
        uint dwMessage,
        ref AppBarData data);

    private double GetTaskbarThicknessInDips()
    {
        var data = new AppBarData
        {
            cbSize = (uint)Marshal.SizeOf<AppBarData>()
        };

        UIntPtr result = SHAppBarMessage(ABM_GETTASKBARPOS, ref data);

        // Use 48 DIPs as a fallback if Windows can't provide the taskbar bounds.
        if (result == UIntPtr.Zero)
        {
            return 48;
        }

        int taskbarWidth = data.rc.Right - data.rc.Left;
        int taskbarHeight = data.rc.Bottom - data.rc.Top;
        int thicknessInPixels = Math.Min(taskbarWidth, taskbarHeight);

        if (thicknessInPixels <= 0)
        {
            return 48;
        }

        double dpiScale = VisualTreeHelper.GetDpi(this).DpiScaleY;
        return thicknessInPixels / dpiScale;
    }

    // Since we remove window title bar (borderless), we add in minimise, close tab, drag
    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void DragHandle_MouseLeftButtonDown(
        object sender,
        MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }
    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void WindowControls_MouseEnter(object sender, MouseEventArgs e)
    {
        WindowControlButtons.Opacity = 1;
        WindowControlButtons.IsHitTestVisible = true;
    }

    private void WindowControls_MouseLeave(object sender, MouseEventArgs e)
    {
        WindowControlButtons.Opacity = 0;
        WindowControlButtons.IsHitTestVisible = false;
    }

    // methods for keyboard shortcuts
    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        _hotkeySource = HwndSource.FromHwnd(handle);
        _hotkeySource?.AddHook(HandleHotkeyMessage);

        uint modifiers = ModControl | ModShift | ModNoRepeat;

        if (!RegisterHotKey(handle, HotkeyPrevious, modifiers, VkF9))
            MessageBox.Show("Could not register Ctrl+Shift+F9.");

        if (!RegisterHotKey(handle, HotkeyPlayPause, modifiers, VkF10))
            MessageBox.Show("Could not register Ctrl+Shift+F10.");

        if (!RegisterHotKey(handle, HotkeyNext, modifiers, VkF11))
            MessageBox.Show("Could not register Ctrl+Shift+F11.");
    }

    private IntPtr HandleHotkeyMessage(
        IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != WmHotkey)
            return IntPtr.Zero;

        switch (wParam.ToInt32())
        {
            case HotkeyPrevious:
                _ = _mediaController.SkipPreviousAsync();
                handled = true;
                break;

            case HotkeyPlayPause:
                _ = _mediaController.TogglePlayPauseAsync();
                handled = true;
                break;

            case HotkeyNext:
                _ = _mediaController.SkipNextAsync();
                handled = true;
                break;
        }

        return IntPtr.Zero;
    }

    // frees up the keybind when WPF is closed
    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;

        UnregisterHotKey(handle, HotkeyPrevious);
        UnregisterHotKey(handle, HotkeyPlayPause);
        UnregisterHotKey(handle, HotkeyNext);

        _hotkeySource?.RemoveHook(HandleHotkeyMessage);
    }

    // method for scrolling song title text animations
    private void UpdateSongTitleAnimation()
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            // Stop any animation for the previous title and reset its position.
            SongTitleTransform.BeginAnimation(TranslateTransform.XProperty, null);
            SongTitleTransform.X = 0;

            if (SongTitleViewport.ActualWidth <= 0 ||
                string.IsNullOrEmpty(SongTitleText.Text))
            {
                return;
            }

            var typeface = new Typeface(
                SongTitleText.FontFamily,
                SongTitleText.FontStyle,
                SongTitleText.FontWeight,
                SongTitleText.FontStretch);

            var formattedText = new FormattedText(
                SongTitleText.Text,
                CultureInfo.CurrentCulture,
                SongTitleText.FlowDirection,
                typeface,
                SongTitleText.FontSize,
                SongTitleText.Foreground,
                VisualTreeHelper.GetDpi(SongTitleText).PixelsPerDip);

            double overflow = formattedText.Width - SongTitleViewport.ActualWidth;

            // Leave titles that fit in place.
            if (overflow <= 1)
                return;

            var animation = new DoubleAnimation
            {
                From = 0,
                To = -overflow,
                Duration = TimeSpan.FromSeconds(Math.Max(2.5, overflow / 18.0)),
                BeginTime = TimeSpan.FromSeconds(0.7),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever
            };

            SongTitleTransform.BeginAnimation(
                TranslateTransform.XProperty,
                animation);
        }));
    }

    private void SongTitleViewport_SizeChanged(
        object sender, SizeChangedEventArgs e)
    {
        UpdateSongTitleAnimation();
    }

    // Additional methods for syncing WPF with Spotify
    private void SpotifyWatcher_Tick(object? sender, EventArgs e)
    {
        CheckSpotifyStatus();
    }

    private void CheckSpotifyStatus()
    {
        var processes = Process.GetProcessesByName("Spotify");
        bool spotifyIsRunning = processes.Length > 0;

        foreach (var process in processes)
        {
            process.Dispose();
        }

        // Only show or hide the window when Spotify's state changes.
        if (_spotifyWasRunning == spotifyIsRunning)
        {
            return;
        }

        _spotifyWasRunning = spotifyIsRunning;

        if (spotifyIsRunning)
        {
            Show();
        }
        else
        {
            Hide();
        }
    }
}


