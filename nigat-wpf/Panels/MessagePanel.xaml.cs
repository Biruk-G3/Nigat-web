using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Services;

namespace Nigat.Panels;

public partial class MessagePanel : UserControl, IPanel
{
    private readonly WorkspaceDataService _workspaceData;
    private string _accentHex = "#FFB020";
    private bool _loading;
    private bool _privacyShieldActive;

    public string Id => "message";
    public string TitleKey => "NavMessage";
    public Geometry IconGeometry { get; } = Geometry.Parse("M4 5h16v11H7l-3 3V5z");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public MessagePanel(WorkspaceDataService workspaceData)
    {
        _workspaceData = workspaceData;
        InitializeComponent();
        LoadFromService();
    }

    public void OnActivated() => LoadFromService();
    public void OnDeactivated() { }
    public void RefreshLocalization() { }

    public void SetPrivacyShield(bool active)
    {
        _privacyShieldActive = active;
        UpdatePreview();
    }

    private void LoadFromService()
    {
        _loading = true;
        NotchBannerMessage msg = _workspaceData.Message;
        BannerInput.Text = msg.Text;
        PinToNotchCheck.IsChecked = msg.ShowOnNotch;
        _accentHex = string.IsNullOrWhiteSpace(msg.AccentHex) ? "#FFB020" : msg.AccentHex;
        _loading = false;
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        string text = _privacyShieldActive
            ? "PRIVACY SHIELD ACTIVE"
            : (string.IsNullOrWhiteSpace(BannerInput.Text) ? "SHIP WITH PURPOSE" : BannerInput.Text.Trim());
        PreviewText.Text = text;
        try
        {
            var color = (Color)ColorConverter.ConvertFromString(_accentHex);
            var brush = new SolidColorBrush(color);
            PreviewText.Foreground = brush;
            PreviewDot.Fill = brush;
        }
        catch
        {
        }
    }

    private void PersistBanner()
    {
        if (_loading) return;
        _workspaceData.UpdateMessage(
            BannerInput.Text?.Trim() ?? string.Empty,
            "Banner",
            _accentHex,
            "Normal",
            PinToNotchCheck.IsChecked == true);
        UpdatePreview();
    }

    private void OnBannerOptionChanged(object sender, RoutedEventArgs e) => PersistBanner();

    private void OnPickGold(object sender, RoutedEventArgs e) { _accentHex = "#FFB020"; PersistBanner(); }
    private void OnPickMint(object sender, RoutedEventArgs e) { _accentHex = "#4ADE80"; PersistBanner(); }
    private void OnPickSky(object sender, RoutedEventArgs e) { _accentHex = "#38BDF8"; PersistBanner(); }
    private void OnPickRose(object sender, RoutedEventArgs e) { _accentHex = "#FB7185"; PersistBanner(); }

    private void OnPresetShip(object sender, RoutedEventArgs e) { BannerInput.Text = "SHIP WITH PURPOSE 🚀"; PersistBanner(); }
    private void OnPresetDeepWork(object sender, RoutedEventArgs e) { BannerInput.Text = "DEEP FOCUS MODE"; PersistBanner(); }
    private void OnPresetMeeting(object sender, RoutedEventArgs e) { BannerInput.Text = "IN MEETING · DO NOT DISTURB"; PersistBanner(); }
}
