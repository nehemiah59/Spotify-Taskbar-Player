using System;
using System.Threading.Tasks;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace SpotifyTaskbarPlayer;

public class MediaSessionController
{
    // Windows' manager lets this app access media sessions from other apps.
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    
    // The session Windows currently considers the one the user wants to control.
    private GlobalSystemMediaTransportControlsSession? _session;

    // Notifies the window when the current track's title or artist changes, along with album cover
    public event Action<string, string, byte[]?>? TrackChanged;

    // Notifies the window whether the current session is playing.
    public event Action<bool>? PlaybackStateChanged;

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
            _session.PlaybackInfoChanged -= OnPlaybackInfoChanged;
        }

        _session = _manager?.GetCurrentSession();

        if (_session is null)
        {
            TrackChanged?.Invoke("No media session found", "", null);
            PlaybackStateChanged?.Invoke(false);
            return;
        }
        // Listen for track changes, then load the current track immediately
        _session.MediaPropertiesChanged += OnMediaPropertiesChanged;
        _session.PlaybackInfoChanged += OnPlaybackInfoChanged;
        UpdatePlaybackState(_session);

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
        var imageBytes = await ReadThumbnailAsync(track.Thumbnail);

        TrackChanged?.Invoke(track.Title, track.Artist, imageBytes);
    }

    // Reads the Windows thumbnail stream into bytes the window can display.
    private static async Task<byte[]?> ReadThumbnailAsync(
        IRandomAccessStreamReference? thumbnail)
    {
        if (thumbnail is null)
        {
            return null;
        }

        using var stream = await thumbnail.OpenReadAsync();

        if (stream.Size == 0)
        {
            return null;
        }

        using var reader = new DataReader(stream.GetInputStreamAt(0));

        uint byteCount = checked((uint)stream.Size);
        await reader.LoadAsync(byteCount);

        var bytes = new byte[checked((int)byteCount)];
        reader.ReadBytes(bytes);

        return bytes;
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

    // Called when the session starts or stops playing.
    private void OnPlaybackInfoChanged(
        GlobalSystemMediaTransportControlsSession sender,
        PlaybackInfoChangedEventArgs args)
    {
        UpdatePlaybackState(sender);
    }

    // Sends true when playing, false for paused or stopped.
    private void UpdatePlaybackState(
        GlobalSystemMediaTransportControlsSession session)
    {
        bool isPlaying =
            session.GetPlaybackInfo().PlaybackStatus ==
            GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

        PlaybackStateChanged?.Invoke(isPlaying);
    }

}