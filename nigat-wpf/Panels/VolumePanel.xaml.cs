using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Services;

namespace Nigat.Panels;

public partial class VolumePanel : UserControl, IPanel
{
    private readonly SystemVolumeService _volumeService;
    private bool _updatingSlider;

    public string Id => "volume";
    public string TitleKey => "NavVolume";
    public Geometry IconGeometry { get; } = Geometry.Parse("M11 5L6 9H2v6h4l5 4V5zM15.5 8.5a5 5 0 0 1 0 7M18.5 5.5a9 9 0 0 1 0 13");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public VolumePanel(SystemVolumeService volumeService)
    {
        _volumeService = volumeService;
        InitializeComponent();
        RefreshDisplay();
    }

    public void OnActivated() => RefreshDisplay();

    public void OnDeactivated()
    {
    }

    public void RefreshLocalization() => RefreshDisplay();

    public void RefreshDisplay()
    {
        VolumeSnapshot master = _volumeService.Refresh();
        _updatingSlider = true;
        MasterSlider.Value = master.VolumePercent;
        _updatingSlider = false;

        MasterPercentText.Text = master.IsMuted ? "Mute" : $"{master.VolumePercent}%";
        MasterMuteBtn.Content = master.IsMuted ? "🔇 Unmute" : "🔊 Master";

        bool micMuted = _volumeService.IsMicrophoneMuted();
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush alert = (Brush)Application.Current.FindResource("NigatStatusAlertBrush");
        Brush subtle = (Brush)Application.Current.FindResource("NigatPillInnerHighlightBrush");
        MicMuteBtn.Content = micMuted ? "🎙 Mic Muted" : "🎙 Mic Live";
        MicMuteBtn.Foreground = micMuted ? alert : gold;
        MicMuteBtn.BorderBrush = micMuted ? alert : subtle;

        RebuildSessions();
    }

    private void RebuildSessions()
    {
        SessionsHost.Children.Clear();
        List<AudioSessionItem> sessions = _volumeService.GetAudioSessions();
        NoSessionsText.Visibility = sessions.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        Brush primary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush mutedBrush = (Brush)Application.Current.FindResource("NigatTextMutedBrush");
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");

        foreach (AudioSessionItem s in sessions)
        {
            var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });

            var nameBlock = new TextBlock
            {
                Text = s.DisplayName,
                FontSize = 11.5,
                Foreground = primary,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            var muteBtn = new Button
            {
                Content = s.IsMuted ? "🔇" : "🔊",
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(0, 0, 8, 0),
                FontSize = 10.5
            };
            muteBtn.Click += (_, _) =>
            {
                _volumeService.ToggleSessionMute(s.SessionKey);
                RebuildSessions();
            };

            var slider = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = s.VolumePercent,
                VerticalAlignment = VerticalAlignment.Center
            };

            var pctText = new TextBlock
            {
                Text = s.IsMuted ? "Mute" : $"{s.VolumePercent}%",
                FontSize = 11,
                Foreground = s.IsMuted ? mutedBrush : gold,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Right
            };

            slider.ValueChanged += (_, e) =>
            {
                int val = (int)Math.Round(e.NewValue);
                _volumeService.SetSessionVolume(s.SessionKey, val);
                pctText.Text = $"{val}%";
            };

            Grid.SetColumn(nameBlock, 0);
            Grid.SetColumn(muteBtn, 1);
            Grid.SetColumn(slider, 2);
            Grid.SetColumn(pctText, 3);

            row.Children.Add(nameBlock);
            row.Children.Add(muteBtn);
            row.Children.Add(slider);
            row.Children.Add(pctText);
            SessionsHost.Children.Add(row);
        }
    }

    private void OnMasterSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updatingSlider || !IsLoaded) return;
        int pct = (int)Math.Round(e.NewValue);
        VolumeSnapshot snap = _volumeService.SetMasterVolume(pct);
        MasterPercentText.Text = snap.IsMuted ? "Mute" : $"{snap.VolumePercent}%";
    }

    private void OnToggleMasterMuteClick(object sender, RoutedEventArgs e)
    {
        _volumeService.ToggleMute();
        RefreshDisplay();
    }

    private void OnToggleMicClick(object sender, RoutedEventArgs e)
    {
        _volumeService.ToggleMicrophoneMute();
        RefreshDisplay();
    }

    private void OnRefreshClick(object sender, RoutedEventArgs e) => RefreshDisplay();
}
