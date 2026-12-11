using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Nigat.Services;

namespace Nigat.Panels;

public partial class ColorPanel : UserControl, IPanel
{
    private readonly DispatcherTimer _sampleTimer;
    private readonly List<PickedColorInfo> _history =
    [
        new(255, 176, 32),
        new(74, 222, 128),
        new(56, 189, 248),
        new(244, 63, 94),
        new(168, 85, 247)
    ];

    private PickedColorInfo _current = new(255, 176, 32);
    private bool _isLive;

    public string Id => "color";
    public string TitleKey => "NavColor";
    public Geometry IconGeometry { get; } = Geometry.Parse("M19 5a2.8 2.8 0 0 0-4 0l-9 9-2 5 5-2 9-9a2.8 2.8 0 0 0 0-4zM13 7l4 4");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public ColorPanel()
    {
        InitializeComponent();
        _sampleTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        _sampleTimer.Tick += (_, _) => ApplyColor(ColorPickerService.SampleUnderCursor(), addToHistory: false);
        ApplyColor(_current, addToHistory: false);
        RenderHistory();
    }

    public void OnActivated() => RenderHistory();

    public void OnDeactivated()
    {
        if (_isLive)
        {
            ToggleLiveSampler(false);
        }
    }

    public void RefreshLocalization() { }

    private void ToggleLiveSampler(bool enable)
    {
        _isLive = enable;
        if (_isLive)
        {
            _sampleTimer.Start();
            LiveSamplerBtn.Content = "Lock Picked Color";
        }
        else
        {
            _sampleTimer.Stop();
            LiveSamplerBtn.Content = "Start Live Cursor Sampler";
            ApplyColor(_current, addToHistory: true);
        }
    }

    private void ApplyColor(PickedColorInfo info, bool addToHistory)
    {
        _current = info;
        SwatchPreview.Background = new SolidColorBrush(Color.FromRgb(info.R, info.G, info.B));
        HexValueText.Text = info.Hex;
        RgbValueText.Text = info.Rgb;
        HslValueText.Text = info.Hsl;

        if (addToHistory && !_history.Contains(info))
        {
            _history.Insert(0, info);
            if (_history.Count > 12) _history.RemoveAt(_history.Count - 1);
            RenderHistory();
        }
    }

    private void RenderHistory()
    {
        HistorySwatches.Children.Clear();
        foreach (PickedColorInfo item in _history)
        {
            var btn = new Button
            {
                Width = 28,
                Height = 28,
                Margin = new Thickness(0, 0, 6, 6),
                Background = new SolidColorBrush(Color.FromRgb(item.R, item.G, item.B)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(64, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                ToolTip = item.Hex,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btn.Click += (_, _) =>
            {
                ApplyColor(item, addToHistory: false);
                Clipboard.SetText(item.Hex);
            };
            HistorySwatches.Children.Add(btn);
        }
    }

    private void OnToggleLiveSamplerClick(object sender, RoutedEventArgs e) => ToggleLiveSampler(!_isLive);
    private void OnCopyHexClick(object sender, RoutedEventArgs e) => Clipboard.SetText(_current.Hex);
    private void OnCopyRgbClick(object sender, RoutedEventArgs e) => Clipboard.SetText(_current.Rgb);
    private void OnCopyHslClick(object sender, RoutedEventArgs e) => Clipboard.SetText(_current.Hsl);
}
