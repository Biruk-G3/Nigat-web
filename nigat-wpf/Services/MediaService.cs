using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace Nigat.Services;

public sealed record MediaSnapshot(
    bool HasSession,
    bool IsPlaying,
    string Title,
    string Artist,
    string Album,
    TimeSpan Position,
    TimeSpan Duration,
    BitmapImage? AlbumArt,
    bool CanGoPrevious,
    bool CanGoNext,
    bool CanSeek);

/// <summary>
/// Wraps Windows GlobalSystemMediaTransportControlsSessionManager (GSMTC)
/// to expose title, artist, album art, progress, capability flags, and transport controls.
/// Falls back to 10-second timeline seeking when a standalone YouTube video or single audio track
/// has no previous/next track in its queue.
/// </summary>
public sealed class MediaService : IDisposable
{
    private static readonly TimeSpan SeekFallbackStep = TimeSpan.FromSeconds(10);

    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _currentSession;
    private bool _disposed;

    public MediaSnapshot Current { get; private set; } =
        new(false, false, string.Empty, string.Empty, string.Empty, TimeSpan.Zero, TimeSpan.Zero, null, false, false, false);

    public event Action<MediaSnapshot>? SnapshotChanged;

    public async Task InitializeAsync()
    {
        if (_disposed || _manager is not null)
        {
            return;
        }

        try
        {
            _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            _manager.CurrentSessionChanged += OnSessionsUpdated;
            _manager.SessionsChanged += OnSessionsUpdated;
            AttachSession(SelectBestSession(_manager));
            await RefreshSnapshotAsync();
        }
        catch
        {
            // GSMTC can throw on unsupported host SKUs or headless sessions; degrade gracefully.
            Current = new MediaSnapshot(false, false, string.Empty, string.Empty, string.Empty, TimeSpan.Zero, TimeSpan.Zero, null, false, false, false);
        }
    }

    public async Task TogglePlayPauseAsync()
    {
        GlobalSystemMediaTransportControlsSession? session = GetOrResolveSession();
        if (session is null) return;

        try
        {
            var playback = session.GetPlaybackInfo();
            bool toggled = await session.TryTogglePlayPauseAsync();
            if (!toggled)
            {
                if (playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
                {
                    await session.TryPauseAsync();
                }
                else
                {
                    await session.TryPlayAsync();
                }
            }
            await RefreshSnapshotAsync();
        }
        catch
        {
            // Session may have closed concurrently.
        }
    }

    public async Task NextTrackAsync()
    {
        GlobalSystemMediaTransportControlsSession? session = GetOrResolveSession();
        if (session is null) return;

        try
        {
            var playback = session.GetPlaybackInfo();
            if (playback.Controls.IsNextEnabled && await session.TrySkipNextAsync())
            {
                await RefreshSnapshotAsync();
                return;
            }

            // Standalone YouTube videos and single audio files report IsNextEnabled = false;
            // fall back to +10s seek when timeline seeking is supported.
            if (playback.Controls.IsPlaybackPositionEnabled)
            {
                var timeline = session.GetTimelineProperties();
                long targetTicks = timeline.Position.Ticks + SeekFallbackStep.Ticks;
                if (timeline.EndTime > timeline.StartTime && targetTicks > timeline.EndTime.Ticks)
                {
                    targetTicks = timeline.EndTime.Ticks;
                }
                await session.TryChangePlaybackPositionAsync(targetTicks);
                await RefreshSnapshotAsync();
            }
        }
        catch
        {
        }
    }

    public async Task PreviousTrackAsync()
    {
        GlobalSystemMediaTransportControlsSession? session = GetOrResolveSession();
        if (session is null) return;

        try
        {
            var playback = session.GetPlaybackInfo();
            if (playback.Controls.IsPreviousEnabled && await session.TrySkipPreviousAsync())
            {
                await RefreshSnapshotAsync();
                return;
            }

            // Standalone YouTube videos and single audio files report IsPreviousEnabled = false;
            // fall back to -10s seek when timeline seeking is supported.
            if (playback.Controls.IsPlaybackPositionEnabled)
            {
                var timeline = session.GetTimelineProperties();
                long targetTicks = Math.Max(timeline.StartTime.Ticks, timeline.Position.Ticks - SeekFallbackStep.Ticks);
                await session.TryChangePlaybackPositionAsync(targetTicks);
                await RefreshSnapshotAsync();
            }
        }
        catch
        {
        }
    }

    public async Task RefreshSnapshotAsync()
    {
        if (_disposed) return;

        await _refreshGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_manager is not null)
            {
                GlobalSystemMediaTransportControlsSession? best = SelectBestSession(_manager);
                if (!ReferenceEquals(best, _currentSession))
                {
                    AttachSession(best);
                }
            }

            GlobalSystemMediaTransportControlsSession? session = _currentSession;
            if (session is null)
            {
                Publish(new MediaSnapshot(false, false, string.Empty, string.Empty, string.Empty, TimeSpan.Zero, TimeSpan.Zero, null, false, false, false));
                return;
            }

            GlobalSystemMediaTransportControlsSessionPlaybackInfo playback = session.GetPlaybackInfo();
            GlobalSystemMediaTransportControlsSessionTimelineProperties timeline = session.GetTimelineProperties();
            GlobalSystemMediaTransportControlsSessionMediaProperties? props = null;

            try
            {
                props = await session.TryGetMediaPropertiesAsync();
            }
            catch
            {
                // Some players transiently reject property queries while switching tracks.
            }

            BitmapImage? art = null;
            if (props?.Thumbnail is not null)
            {
                art = await TryLoadThumbnailAsync(props.Thumbnail).ConfigureAwait(false);
            }

            bool isPlaying = playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            TimeSpan duration = timeline.EndTime > timeline.StartTime
                ? timeline.EndTime - timeline.StartTime
                : TimeSpan.Zero;
            TimeSpan position = timeline.Position >= timeline.StartTime
                ? timeline.Position - timeline.StartTime
                : TimeSpan.Zero;

            if (duration > TimeSpan.Zero && position > duration)
            {
                position = duration;
            }

            Publish(new MediaSnapshot(
                HasSession: true,
                IsPlaying: isPlaying,
                Title: props?.Title ?? string.Empty,
                Artist: props?.Artist ?? string.Empty,
                Album: props?.AlbumTitle ?? string.Empty,
                Position: position,
                Duration: duration,
                AlbumArt: art,
                CanGoPrevious: playback.Controls.IsPreviousEnabled,
                CanGoNext: playback.Controls.IsNextEnabled,
                CanSeek: playback.Controls.IsPlaybackPositionEnabled));
        }
        catch
        {
            Publish(new MediaSnapshot(false, false, string.Empty, string.Empty, string.Empty, TimeSpan.Zero, TimeSpan.Zero, null, false, false, false));
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    private GlobalSystemMediaTransportControlsSession? GetOrResolveSession()
    {
        if (_manager is not null)
        {
            GlobalSystemMediaTransportControlsSession? best = SelectBestSession(_manager);
            if (!ReferenceEquals(best, _currentSession))
            {
                AttachSession(best);
            }
        }

        return _currentSession;
    }

    private static GlobalSystemMediaTransportControlsSession? SelectBestSession(GlobalSystemMediaTransportControlsSessionManager manager)
    {
        GlobalSystemMediaTransportControlsSession? current = manager.GetCurrentSession();
        if (current is not null && current.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
        {
            return current;
        }

        IReadOnlyList<GlobalSystemMediaTransportControlsSession> sessions = manager.GetSessions();
        foreach (GlobalSystemMediaTransportControlsSession session in sessions)
        {
            if (session.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
            {
                return session;
            }
        }

        return current ?? (sessions.Count > 0 ? sessions[0] : null);
    }

    private void AttachSession(GlobalSystemMediaTransportControlsSession? nextSession)
    {
        if (_currentSession is not null)
        {
            _currentSession.MediaPropertiesChanged -= OnSessionChanged;
            _currentSession.PlaybackInfoChanged -= OnSessionChanged;
            _currentSession.TimelinePropertiesChanged -= OnSessionChanged;
        }

        _currentSession = nextSession;

        if (_currentSession is not null)
        {
            _currentSession.MediaPropertiesChanged += OnSessionChanged;
            _currentSession.PlaybackInfoChanged += OnSessionChanged;
            _currentSession.TimelinePropertiesChanged += OnSessionChanged;
        }
    }

    private void OnSessionsUpdated(GlobalSystemMediaTransportControlsSessionManager sender, object args)
    {
        AttachSession(SelectBestSession(sender));
        _ = RefreshSnapshotAsync();
    }

    private void OnSessionChanged(GlobalSystemMediaTransportControlsSession sender, object args)
    {
        _ = RefreshSnapshotAsync();
    }

    private void Publish(MediaSnapshot snapshot)
    {
        Current = snapshot;
        SnapshotChanged?.Invoke(snapshot);
    }

    private static async Task<BitmapImage?> TryLoadThumbnailAsync(IRandomAccessStreamReference thumbnailRef)
    {
        try
        {
            using IRandomAccessStreamWithContentType stream = await thumbnailRef.OpenReadAsync();
            using Stream netStream = stream.AsStreamForRead();
            using var memory = new MemoryStream();
            await netStream.CopyToAsync(memory).ConfigureAwait(false);
            memory.Position = 0;

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 96;
            bitmap.StreamSource = memory;
            bitmap.EndInit();
            bitmap.Freeze(); // Required before passing BitmapImage across threads to WPF UI.
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_manager is not null)
        {
            _manager.CurrentSessionChanged -= OnSessionsUpdated;
            _manager.SessionsChanged -= OnSessionsUpdated;
        }

        AttachSession(null);
        _refreshGate.Dispose();
    }
}
