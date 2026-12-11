using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Localization;
using Nigat.Services;

namespace Nigat.Panels;

public partial class MusicPanel : UserControl, IPanel
{
    private readonly MediaService _mediaService;
    private readonly SystemVolumeService _volumeService;

    public string Id => "music";
    public string TitleKey => "DockMusic";
    public Geometry IconGeometry { get; } = Geometry.Parse("M9 18V5l12-2v13M9 18a3 3 0 1 1-6 0 3 3 0 0 1 6 0zm12-2a3 3 0 1 1-6 0 3 3 0 0 1 6 0z");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public MusicPanel(MediaService mediaService, SystemVolumeService volumeService)
    {
        _mediaService = mediaService;
        _volumeService = volumeService;
        InitializeComponent();
        RefreshDisplay();
    }

    public void OnActivated()
    {
        _ = _mediaService.RefreshSnapshotAsync();
        _volumeService.Refresh();
        RefreshDisplay();
    }

    public void OnDeactivated()
    {
    }

    public void RefreshLocalization() => RefreshDisplay();

    public void RefreshVolume()
    {
        ApplyVolumeSnapshot(_volumeService.Refresh());
    }

    private void ApplyVolumeSnapshot(VolumeSnapshot vol)
    {
        var loc = LocalizationService.Instance;
        VolDownButton.IsEnabled = vol.IsAvailable;
        VolMuteButton.IsEnabled = vol.IsAvailable;
        VolUpButton.IsEnabled = vol.IsAvailable;

        VolMuteButton.Content = vol.IsMuted
            ? loc.GetString("MutedLabel")
            : $"{vol.VolumePercent}%";
        VolMuteButton.Foreground = (Brush)Application.Current.FindResource(
            vol.IsMuted ? "NigatStatusAlertBrush" : "NigatTextPrimaryBrush");
    }

    public void RefreshDisplay()
    {
        MediaSnapshot snap = _mediaService.Current;
        var loc = LocalizationService.Instance;

        RefreshVolume();

        PrevButton.Content = (!snap.HasSession || snap.CanGoPrevious || !snap.CanSeek)
            ? loc.GetString("PrevTrackLabel")
            : "-10s";
        NextButton.Content = (!snap.HasSession || snap.CanGoNext || !snap.CanSeek)
            ? loc.GetString("NextTrackLabel")
            : "+10s";
        PlayPauseButton.Content = snap.IsPlaying ? loc.GetString("PauseLabel") : loc.GetString("PlayLabel");

        PrevButton.IsEnabled = snap.HasSession && (snap.CanGoPrevious || snap.CanSeek);
        PlayPauseButton.IsEnabled = snap.HasSession;
        NextButton.IsEnabled = snap.HasSession && (snap.CanGoNext || snap.CanSeek);

        if (!snap.HasSession)
        {
            PlaybackStateText.Text = string.Empty;
            TrackTitleText.Text = loc.GetString("NothingPlayingLabel");
            ArtistText.Text = loc.GetString("StartMediaHint");
            AlbumArtImage.Source = null;
            FallbackArtIcon.Visibility = Visibility.Visible;
            ProgressFill.Width = 0;
            PositionText.Text = "00:00";
            DurationText.Text = "00:00";
            return;
        }

        PlaybackStateText.Text = snap.IsPlaying ? loc.GetString("PlayingLabel") : loc.GetString("PausedLabel");
        TrackTitleText.Text = string.IsNullOrWhiteSpace(snap.Title) ? loc.GetString("UnknownTrackLabel") : snap.Title;
        ArtistText.Text = string.IsNullOrWhiteSpace(snap.Artist) ? snap.Album : snap.Artist;

        if (snap.AlbumArt is not null)
        {
            AlbumArtImage.Source = snap.AlbumArt;
            FallbackArtIcon.Visibility = Visibility.Collapsed;
        }
        else
        {
            AlbumArtImage.Source = null;
            FallbackArtIcon.Visibility = Visibility.Visible;
        }

        PositionText.Text = FormatDuration(snap.Position);
        DurationText.Text = FormatDuration(snap.Duration);

        double ratio = snap.Duration.TotalSeconds > 0
            ? Math.Clamp(snap.Position.TotalSeconds / snap.Duration.TotalSeconds, 0.0, 1.0)
            : 0.0;
        double trackWidth = Math.Max(0.0, ExpandedWidth - 260.0);
        ProgressFill.Width = trackWidth * ratio;
    }

    private static string FormatDuration(TimeSpan ts)
    {
        int totalSec = Math.Max(0, (int)ts.TotalSeconds);
        int mins = totalSec / 60;
        int secs = totalSec % 60;
        return $"{mins:D2}:{secs:D2}";
    }

    private async void OnPrevClick(object sender, RoutedEventArgs e) => await _mediaService.PreviousTrackAsync();
    private async void OnPlayPauseClick(object sender, RoutedEventArgs e) => await _mediaService.TogglePlayPauseAsync();
    private async void OnNextClick(object sender, RoutedEventArgs e) => await _mediaService.NextTrackAsync();

    private void OnVolumeDownClick(object sender, RoutedEventArgs e) => ApplyVolumeSnapshot(_volumeService.VolumeDown());

    private void OnVolumeMuteClick(object sender, RoutedEventArgs e) => ApplyVolumeSnapshot(_volumeService.ToggleMute());

    private void OnVolumeUpClick(object sender, RoutedEventArgs e) => ApplyVolumeSnapshot(_volumeService.VolumeUp());
}
