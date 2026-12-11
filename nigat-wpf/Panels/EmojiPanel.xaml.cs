using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Nigat.Panels;

public partial class EmojiPanel : UserControl, IPanel
{
    private static readonly (string Glyph, string Keywords)[] Catalog =
    [
        ("🔥", "fire hot flame"), ("✨", "sparkles magic stars"), ("🚀", "rocket launch ship"), ("✅", "check done ok"),
        ("⚡", "bolt zap power lightning"), ("🎯", "target goal"), ("💡", "idea bulb"), ("🎉", "party celebrate"),
        ("❤️", "heart love red"), ("💛", "yellow gold heart"), ("💚", "green heart"), ("👍", "thumbs up yes"),
        ("🙌", "hands praise"), ("👏", "clap applause"), ("☕", "coffee buna cup"), ("🍵", "tea cup"),
        ("☀️", "sun sunrise dawn"), ("🌙", "moon night"), ("🌧️", "rain cloud"), ("🌈", "rainbow"),
        ("🎧", "music headphones"), ("🎵", "note song music"), ("🎬", "video movie"), ("💻", "laptop code dev"),
        ("🛠️", "tools build fix"), ("📌", "pin note"), ("📝", "note write memo"), ("📅", "calendar date"),
        ("⏱️", "timer clock"), ("🔔", "bell alert notify"), ("🔒", "lock security"), ("🔍", "search find"),
        ("🇪🇹", "ethiopia flag addis"), ("🦁", "lion ethiopia"), ("🌍", "earth africa globe"), ("🏆", "trophy win"),
        ("😄", "smile happy grin"), ("😂", "laugh joy"), ("🥳", "celebrate party"), ("😎", "cool sunglasses"),
        ("🤔", "think"), ("🫡", "salute respect"), ("🙏", "pray thanks"), ("💯", "100 percent"),
        ("📦", "box package"), ("⚙️", "gear settings"), ("🎨", "art color palette"), ("📊", "chart stats")
    ];

    public string Id => "emoji";
    public string TitleKey => "NavEmoji";
    public Geometry IconGeometry { get; } = Geometry.Parse("M12 22a10 10 0 1 1 0-20 10 10 0 0 1 0 20zm-4-7c1 2 3 3 4 3s3-1 4-3M9 10h.01M15 10h.01");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public EmojiPanel()
    {
        InitializeComponent();
        RenderEmojis();
    }

    public void OnActivated() => RenderEmojis();
    public void OnDeactivated() { }
    public void RefreshLocalization() { }

    private void RenderEmojis()
    {
        string q = SearchBox?.Text?.Trim() ?? string.Empty;
        SearchPlaceholder.Visibility = string.IsNullOrEmpty(q) ? Visibility.Visible : Visibility.Collapsed;

        EmojiGridHost.Children.Clear();
        IEnumerable<(string Glyph, string Keywords)> items = string.IsNullOrEmpty(q)
            ? Catalog
            : Catalog.Where(e => e.Keywords.Contains(q, StringComparison.OrdinalIgnoreCase) || e.Glyph == q);

        foreach ((string glyph, string keywords) in items)
        {
            var btn = new Button
            {
                Content = glyph,
                ToolTip = keywords,
                Width = 42,
                Height = 42,
                Margin = new Thickness(3),
                FontSize = 20,
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                Padding = new Thickness(0)
            };
            btn.Click += (_, _) =>
            {
                Clipboard.SetText(glyph);
                CopiedHintText.Text = $"Copied {glyph}";
            };
            EmojiGridHost.Children.Add(btn);
        }
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e) => RenderEmojis();
}
