using System;
using System.Threading.Tasks;
using Windows.Media.Control;

namespace SpotifyTaskbarPlayer;

public class MediaSessionController
{
    // Windows' manager lets this app access media sessions from other apps.
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    
    // The session Windows currently considers the one the user wants to control.
    private GlobalSystemMediaTransportControlsSession? _session;

    // Notifies the window when the current track's title or artist changes.
    public event Action<string, string>? TrackChanged;

    /// <summary>
    /// Connects to Windows' media-session manager and starts listening for changes.
    /// </summary>
    public async Task StartAsync()
    {
        _manager =
            await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();

        _manager.CurrentSessionChanged += OnCurrentSessionChanged;
        // load the current session when the app starts
        await AttachToCurrentSessionAsync();
    }

    // Called when Windows changes which media session is current.
    private async void OnCurrentSessionChanged(
        GlobalSystemMediaTransportControlsSessionManager sender,
        CurrentSessionChangedEventArgs args)
    {
        await AttachToCurrentSessionAsync();
    }

    // Switches our listener to the current session and loads its track information.
    private async Task AttachToCurrentSessionAsync()
    {   
        // Stop listening to the previous session before switching.
        if (_session is not null)
        {
            _session.MediaPropertiesChanged -= OnMediaPropertiesChanged;
        }

        _session = _manager?.GetCurrentSession();

        if (_session is null)
        {
            TrackChanged?.Invoke("No media session found", "");
            return;
        }
        // Listen for track changes, then load the current track immediately
        _session.MediaPropertiesChanged += OnMediaPropertiesChanged;
        await UpdateTrackAsync(_session);
    }

    // Called when the current session reports new track information.
    private async void OnMediaPropertiesChanged(
        GlobalSystemMediaTransportControlsSession sender,
        MediaPropertiesChangedEventArgs args)
    {
        await UpdateTrackAsync(sender);
    }

    // Reads the title and artist, then sends them to the window.
    private async Task UpdateTrackAsync(
        GlobalSystemMediaTransportControlsSession session)
    {
        var track = await session.TryGetMediaPropertiesAsync();
        TrackChanged?.Invoke(track.Title, track.Artist);
    }
    
    // Ask the current media session to skip to the previous track.
    public async Task SkipPreviousAsync()
    {
        if (_session is not null)
        {
            await _session.TrySkipPreviousAsync();
        }
    }

    // Ask the current media session to toggle between playing and paused.
    public async Task TogglePlayPauseAsync()
    {
        if (_session is not null)
        {
            await _session.TryTogglePlayPauseAsync();
        }
    }

    // Ask the current media session to skip to the next track.
    public async Task SkipNextAsync()
    {
        if (_session is not null)
        {
            await _session.TrySkipNextAsync();
        }
    }

}