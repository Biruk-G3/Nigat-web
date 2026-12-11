using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Services;

namespace Nigat.Panels;

public partial class SoundsPanel : UserControl, IPanel
{
    private readonly AmbientSoundService _soundService;

    public string Id => "sounds";
    public string TitleKey => "NavSounds";
    public Geometry IconGeometry { get; } = Geometry.Parse("M12 3v10.55c-.59-.34-1.27-.55-2-.55-2.21 0-4 1.79-4 4s1.79 4 4 4 4-1.79 4-4V7h4V3h-6z");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public SoundsPanel(AmbientSoundService soundService)
    {
        _soundService = soundService;
        InitializeComponent();
        RefreshDisplay();

        _soundService.StateChanged += () => Dispatcher.BeginInvoke(RefreshDisplay);
    }

    public void OnActivated() => RefreshDisplay();

    public void OnDeactivated()
    {
    }

    public void RefreshLocalization()
    {
    }

    private void ToggleSound(AmbientSoundKind kind) =>
        _soundService.SetSound(_soundService.ActiveSound == kind ? AmbientSoundKind.None : kind);

    private void OnRainClick(object sender, RoutedEventArgs e) => ToggleSound(AmbientSoundKind.Rain);
    private void OnForestClick(object sender, RoutedEventArgs e) => ToggleSound(AmbientSoundKind.Forest);
    private void OnCoffeeClick(object sender, RoutedEventArgs e) => ToggleSound(AmbientSoundKind.CoffeeShop);
    private void OnOfficeClick(object sender, RoutedEventArgs e) => ToggleSound(AmbientSoundKind.Office);
    private void OnLoFiClick(object sender, RoutedEventArgs e) => ToggleSound(AmbientSoundKind.LoFi);
    private void OnFireworksClick(object sender, RoutedEventArgs e) => ToggleSound(AmbientSoundKind.Fireworks);
    private void OnWhispersClick(object sender, RoutedEventArgs e) => ToggleSound(AmbientSoundKind.Whispers);
    private void OnWavesClick(object sender, RoutedEventArgs e) => ToggleSound(AmbientSoundKind.Waves);

    private void OnFadeOffClick(object sender, RoutedEventArgs e) => _soundService.SetFadeTimer(0);
    private void OnFade15Click(object sender, RoutedEventArgs e) => _soundService.SetFadeTimer(15);
    private void OnFade30Click(object sender, RoutedEventArgs e) => _soundService.SetFadeTimer(30);
    private void OnFade60Click(object sender, RoutedEventArgs e) => _soundService.SetFadeTimer(60);

    private void OnStopAllClick(object sender, RoutedEventArgs e) => _soundService.Stop();

    private void OnVolumeChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded)
        {
            return;
        }

        int vol = (int)Math.Round(e.NewValue);
        _soundService.SetVolume(vol);
        if (VolumeValueText is not null)
        {
            VolumeValueText.Text = $"{vol}%";
        }
    }

    private void RefreshDisplay()
    {
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush subtle = (Brush)Application.Current.FindResource("NigatPillInnerHighlightBrush");

        RainButton.BorderBrush = _soundService.ActiveSound == AmbientSoundKind.Rain ? gold : subtle;
        ForestButton.BorderBrush = _soundService.ActiveSound == AmbientSoundKind.Forest ? gold : subtle;
        CoffeeButton.BorderBrush = _soundService.ActiveSound == AmbientSoundKind.CoffeeShop ? gold : subtle;
        OfficeButton.BorderBrush = _soundService.ActiveSound == AmbientSoundKind.Office ? gold : subtle;
        LoFiButton.BorderBrush = _soundService.ActiveSound == AmbientSoundKind.LoFi ? gold : subtle;
        FireworksButton.BorderBrush = _soundService.ActiveSound == AmbientSoundKind.Fireworks ? gold : subtle;
        WhispersButton.BorderBrush = _soundService.ActiveSound == AmbientSoundKind.Whispers ? gold : subtle;
        WavesButton.BorderBrush = _soundService.ActiveSound == AmbientSoundKind.Waves ? gold : subtle;

        FadeOffBtn.BorderBrush = _soundService.FadeTimerMinutes == 0 ? gold : subtle;
        Fade15Btn.BorderBrush = _soundService.FadeTimerMinutes == 15 ? gold : subtle;
        Fade30Btn.BorderBrush = _soundService.FadeTimerMinutes == 30 ? gold : subtle;
        Fade60Btn.BorderBrush = _soundService.FadeTimerMinutes == 60 ? gold : subtle;

        if (VolumeSlider is not null && Math.Abs(VolumeSlider.Value - _soundService.VolumePercent) > 0.1)
        {
            VolumeSlider.Value = _soundService.VolumePercent;
        }
        if (VolumeValueText is not null)
        {
            VolumeValueText.Text = $"{_soundService.VolumePercent}%";
        }
    }
}
