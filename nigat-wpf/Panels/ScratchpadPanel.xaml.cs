using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Services;

namespace Nigat.Panels;

public partial class ScratchpadPanel : UserControl, IPanel
{
    private readonly WorkspaceDataService _workspaceData;
    private bool _loading;

    public string Id => "scratchpad";
    public string TitleKey => "NavScratchpad";
    public Geometry IconGeometry { get; } = Geometry.Parse("M12 20h9M16.5 3.5a2.1 2.1 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public ScratchpadPanel(WorkspaceDataService workspaceData)
    {
        _workspaceData = workspaceData;
        InitializeComponent();
        LoadText();
    }

    public void OnActivated() => UpdateFooter();
    public void OnDeactivated() { }
    public void RefreshLocalization() { }

    private void LoadText()
    {
        _loading = true;
        PadEditor.Text = _workspaceData.ScratchpadText;
        _loading = false;
        UpdateFooter();
    }

    private void OnPadTextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_loading)
        {
            _workspaceData.SetScratchpadText(PadEditor.Text ?? string.Empty);
        }
        UpdateFooter();
    }

    private void UpdateFooter()
    {
        string text = PadEditor.Text ?? string.Empty;
        PadPlaceholder.Visibility = string.IsNullOrEmpty(text) ? Visibility.Visible : Visibility.Collapsed;
        int words = string.IsNullOrWhiteSpace(text)
            ? 0
            : text.Split([' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries).Length;
        FooterStatsText.Text = $"{words} words · {text.Length} chars · Auto-saved locally";
    }

    private void OnCopyClick(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(PadEditor.Text))
        {
            Clipboard.SetText(PadEditor.Text);
        }
    }

    private void OnClearClick(object sender, RoutedEventArgs e) => PadEditor.Text = string.Empty;
}
