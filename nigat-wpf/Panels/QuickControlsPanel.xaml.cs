using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Services;

namespace Nigat.Panels;

public partial class QuickControlsPanel : UserControl, IPanel
{
    private readonly QuickControlsService _controlsService;

    public string Id => "controls";
    public string TitleKey => "NavControls";
    public Geometry IconGeometry { get; } = Geometry.Parse("M4 7h10M18 7h2M4 17h4M12 17h8M14 5v4M8 15v4");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public QuickControlsPanel(QuickControlsService controlsService)
    {
        _controlsService = controlsService;
        InitializeComponent();
        RefreshDisplay();
    }

    public void OnActivated() => RefreshDisplay();
    public void OnDeactivated() { }
    public void RefreshLocalization() { }

    public void RefreshDisplay()
    {
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush subtle = (Brush)Application.Current.FindResource("NigatPillInnerHighlightBrush");

        KeepAwakeDuration mode = _controlsService.AwakeMode;
        KeepAwakeStateText.Text = mode switch
        {
            KeepAwakeDuration.Minutes15 => "Active · Preventing sleep for 15 minutes",
            KeepAwakeDuration.Hours1 => "Active · Preventing sleep for 1 hour",
            KeepAwakeDuration.Indefinite => "Active · PC stays awake until disabled",
            _ => "Inactive · Normal Windows sleep rules"
        };

        AwakeOffBtn.BorderBrush = mode == KeepAwakeDuration.Off ? gold : subtle;
        Awake15Btn.BorderBrush = mode == KeepAwakeDuration.Minutes15 ? gold : subtle;
        Awake60Btn.BorderBrush = mode == KeepAwakeDuration.Hours1 ? gold : subtle;
        AwakeIndefBtn.BorderBrush = mode == KeepAwakeDuration.Indefinite ? gold : subtle;

        ThemeValueText.Text = _controlsService.IsDarkModeEnabled() ? "Dark Mode" : "Light Mode";
        HiddenValueText.Text = _controlsService.AreHiddenFilesVisible() ? "Shown" : "Hidden";
    }

    private void OnAwakeOff(object sender, RoutedEventArgs e) { _controlsService.SetKeepAwake(KeepAwakeDuration.Off); RefreshDisplay(); }
    private void OnAwake15(object sender, RoutedEventArgs e) { _controlsService.SetKeepAwake(KeepAwakeDuration.Minutes15); RefreshDisplay(); }
    private void OnAwake60(object sender, RoutedEventArgs e) { _controlsService.SetKeepAwake(KeepAwakeDuration.Hours1); RefreshDisplay(); }
    private void OnAwakeIndef(object sender, RoutedEventArgs e) { _controlsService.SetKeepAwake(KeepAwakeDuration.Indefinite); RefreshDisplay(); }

    private void OnToggleThemeClick(object sender, RoutedEventArgs e)
    {
        _controlsService.ToggleDarkMode();
        StatusBannerText.Text = "Windows theme updated";
        RefreshDisplay();
    }

    private void OnToggleHiddenClick(object sender, RoutedEventArgs e)
    {
        _controlsService.ToggleHiddenFiles();
        StatusBannerText.Text = "Explorer hidden files updated";
        RefreshDisplay();
    }

    private void OnLockPcClick(object sender, RoutedEventArgs e) => _controlsService.LockPc();
}
