using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Services;

namespace Nigat.Panels;

public partial class WeatherPanel : UserControl, IPanel
{
    private readonly WeatherService _weatherService;
    private bool _hasRefreshedOnce;

    public string Id => "weather";
    public string TitleKey => "NavWeather";
    public Geometry IconGeometry { get; } = Geometry.Parse("M17.5 19H7a4.5 4.5 0 0 1-.4-8.98A5.5 5.5 0 0 1 17.3 8.5 4 4 0 0 1 17.5 19z");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public WeatherPanel(WeatherService weatherService)
    {
        _weatherService = weatherService;
        InitializeComponent();
        RenderSnapshot(_weatherService.Current);
    }

    public async void OnActivated()
    {
        if (!_hasRefreshedOnce)
        {
            _hasRefreshedOnce = true;
            WeatherSnapshot fresh = await _weatherService.RefreshAsync();
            await Dispatcher.InvokeAsync(() => RenderSnapshot(fresh));
        }
    }

    public void OnDeactivated() { }
    public void RefreshLocalization() { }

    private void RenderSnapshot(WeatherSnapshot snap)
    {
        CityNameText.Text = snap.IsOfflineFallback ? $"{snap.CityName} (Cached)" : snap.CityName;
        ConditionText.Text = $"{snap.ConditionText} · H {snap.TodayHighC}° / L {snap.TodayLowC}°";
        StatsDetailText.Text = $"Feels {snap.FeelsLikeC}°C · Humidity {snap.HumidityPercent}% · Wind {snap.WindKmh} km/h";
        ConditionIconText.Text = snap.ConditionIcon;
        TempText.Text = $"{snap.CurrentTempC}°";

        Brush primary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush muted = (Brush)Application.Current.FindResource("NigatTextMutedBrush");
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");

        HourlyHost.Children.Clear();
        int count = 0;
        foreach (HourlyWeatherPoint h in snap.Hourly)
        {
            if (count++ >= 5) break;
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            sp.Children.Add(new TextBlock { Text = h.HourLabel, FontSize = 9.5, Foreground = muted, HorizontalAlignment = HorizontalAlignment.Center });
            sp.Children.Add(new TextBlock { Text = h.ConditionIcon, FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 4) });
            sp.Children.Add(new TextBlock { Text = $"{h.TempC}°", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = primary, HorizontalAlignment = HorizontalAlignment.Center });
            HourlyHost.Children.Add(sp);
        }

        DailyHost.Children.Clear();
        foreach (DailyWeatherPoint d in snap.Daily)
        {
            var dock = new DockPanel { Margin = new Thickness(0, 2, 0, 2), LastChildFill = false };
            dock.Children.Add(new TextBlock { Text = $"{d.ConditionIcon}  {d.DayLabel}", FontSize = 11, Foreground = primary, VerticalAlignment = VerticalAlignment.Center });
            var range = new TextBlock { Text = $"{d.MinC}° / {d.MaxC}°", FontSize = 11, Foreground = gold, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(range, Dock.Right);
            dock.Children.Add(range);
            DailyHost.Children.Add(dock);
        }
    }

    private async void OnSearchCityClick(object sender, RoutedEventArgs e)
    {
        string query = CitySearchBox.Text?.Trim() ?? string.Empty;
        WeatherSnapshot fresh = await _weatherService.RefreshAsync(string.IsNullOrEmpty(query) ? null : query);
        await Dispatcher.InvokeAsync(() => RenderSnapshot(fresh));
    }
}
