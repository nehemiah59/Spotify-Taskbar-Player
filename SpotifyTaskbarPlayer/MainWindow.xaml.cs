using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.IO;
using System;
using System.Runtime.InteropServices;

namespace SpotifyTaskbarPlayer;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly MediaSessionController _mediaController = new();
    public MainWindow()
    {
        InitializeComponent();
    }    
    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        Height = GetTaskbarThicknessInDips();

        // Align the window with the bottom-left corner of the primary screen.
        Left = 0;
        Top = SystemParameters.PrimaryScreenHeight - Height;

        _mediaController.TrackChanged += OnTrackChanged;
        _mediaController.PlaybackStateChanged += OnPlaybackStateChanged;

        await _mediaController.StartAsync();
    }

    // Updates the visible labels on WPF's UI thread.
    private void OnTrackChanged(string title, string artist, byte[]? imageBytes)
    {
        Dispatcher.Invoke(() =>
        {
            SongTitleText.Text = title;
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
            PlayPauseImage.Source = icon;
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
}


