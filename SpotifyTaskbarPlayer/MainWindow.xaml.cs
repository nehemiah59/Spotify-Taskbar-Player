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
        _mediaController.TrackChanged += OnTrackChanged;
        await _mediaController.StartAsync();
    }

    // Updates the visible labels on WPF's UI thread.
    private void OnTrackChanged(string title, string artist)
    {
        Dispatcher.Invoke(() =>
        {
            SongTitleText.Text = title;
            ArtistText.Text = artist;
        });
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
}


