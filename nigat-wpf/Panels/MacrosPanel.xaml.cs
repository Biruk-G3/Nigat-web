using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Services;

namespace Nigat.Panels;

public partial class MacrosPanel : UserControl, IPanel
{
    private readonly MacroService _macroService;

    public string Id => "macros";
    public string TitleKey => "PanelMacrosTitle";
    public Geometry IconGeometry { get; } = Geometry.Parse("M4 5h16v14H4V5zm3 4l3 3-3 3m5 0h4");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 350.0;
    public UIElement View => this;

    public MacrosPanel(MacroService macroService)
    {
        _macroService = macroService ?? throw new ArgumentNullException(nameof(macroService));
        InitializeComponent();
        _macroService.Changed += () => Dispatcher.BeginInvoke(RenderMacros);
        RenderMacros();
    }

    public void OnActivated() => RenderMacros();

    public void OnDeactivated() { }

    public void RefreshLocalization() => RenderMacros();

    private void RenderMacros()
    {
        MacrosHost.Children.Clear();
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush primary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush muted = (Brush)Application.Current.FindResource("NigatTextMutedBrush");
        Brush alert = (Brush)Application.Current.FindResource("NigatStatusAlertBrush");
        Brush cardBg = (Brush)Application.Current.FindResource("NigatCardBackgroundBrush");
        Brush cardBorder = (Brush)Application.Current.FindResource("NigatCardBorderBrush");

        foreach (DevMacroItem macro in _macroService.Macros)
        {
            var card = new Border
            {
                Background = cardBg,
                BorderBrush = cardBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 0, 0, 5)
            };

            var dock = new DockPanel { LastChildFill = false };

            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            info.Children.Add(new TextBlock
            {
                Text = macro.Label,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = primary
            });
            info.Children.Add(new TextBlock
            {
                Text = $"{macro.Command} {macro.Arguments}".Trim(),
                FontSize = 10.5,
                FontFamily = new FontFamily("Consolas"),
                Foreground = muted
            });
            DockPanel.SetDock(info, Dock.Left);
            dock.Children.Add(info);

            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var runBtn = new Button
            {
                Content = "Run",
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                Foreground = gold,
                Padding = new Thickness(11, 3, 11, 3),
                Margin = new Thickness(0, 0, 6, 0)
            };
            string macroId = macro.Id;
            runBtn.Click += (_, _) => ExecuteMacro(macroId);
            right.Children.Add(runBtn);

            var delBtn = new Button
            {
                Content = "✕",
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                Foreground = alert,
                Padding = new Thickness(7, 3, 7, 3)
            };
            delBtn.Click += (_, _) => _macroService.RemoveMacro(macroId);
            right.Children.Add(delBtn);

            DockPanel.SetDock(right, Dock.Right);
            dock.Children.Add(right);

            card.Child = dock;
            MacrosHost.Children.Add(card);
        }
    }

    private void ExecuteMacro(string id)
    {
        var (ok, msg) = _macroService.ExecuteById(id);
        MacroStatusText.Foreground = (Brush)Application.Current.FindResource(
            ok ? "NigatStatusSuccessBrush" : "NigatStatusAlertBrush");
        MacroStatusText.Text = msg;
    }

    private void OnToggleAddClick(object sender, RoutedEventArgs e)
    {
        AddMacroBox.Visibility = AddMacroBox.Visibility == Visibility.Visible
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private void OnSaveMacroClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(MacroCmdInput.Text)) return;
        _macroService.AddMacro(MacroLabelInput.Text, "Custom", MacroCmdInput.Text, MacroArgsInput.Text);
        AddMacroBox.Visibility = Visibility.Collapsed;
    }
}
