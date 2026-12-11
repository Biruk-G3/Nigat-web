using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Services;

namespace Nigat.Panels;

public partial class DevToolsPanel : UserControl, IPanel
{
    private string _activeTool = "jwt";

    public string Id => "devtools";
    public string TitleKey => "PanelDevToolsTitle";
    public Geometry IconGeometry { get; } = Geometry.Parse("M8 6L3 12l5 6M16 6l5 6-5 6M14 4l-4 16");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 360.0;
    public UIElement View => this;

    public DevToolsPanel()
    {
        InitializeComponent();
        SwitchTool("jwt");
    }

    public void OnActivated() { }

    public void OnDeactivated() { }

    public void RefreshLocalization() { }

    private void SwitchTool(string tool)
    {
        _activeTool = tool;
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush muted = (Brush)Application.Current.FindResource("NigatTextMutedBrush");
        Brush border = (Brush)Application.Current.FindResource("NigatPillInnerHighlightBrush");

        Button[] tabs = [TabJwt, TabJson, TabBase64, TabUuid, TabTimestamp];
        foreach (Button btn in tabs)
        {
            bool active = string.Equals(btn.Tag as string, tool, StringComparison.OrdinalIgnoreCase);
            btn.Foreground = active ? gold : muted;
            btn.BorderBrush = active ? gold : border;
        }

        switch (tool)
        {
            case "jwt":
                PrimaryActionButton.Content = "Decode JWT";
                SecondaryActionButton.Visibility = Visibility.Collapsed;
                ToolStatusText.Text = "Offline JWT header & payload inspector (never leaves your PC).";
                break;
            case "json":
                PrimaryActionButton.Content = "Format";
                SecondaryActionButton.Content = "Minify";
                SecondaryActionButton.Visibility = Visibility.Visible;
                ToolStatusText.Text = "Pretty-print or minify JSON with line-level error checks.";
                break;
            case "base64":
                PrimaryActionButton.Content = "Encode";
                SecondaryActionButton.Content = "Decode";
                SecondaryActionButton.Visibility = Visibility.Visible;
                ToolStatusText.Text = "UTF-8 & URL-safe Base64 encoder/decoder.";
                break;
            case "uuid":
                PrimaryActionButton.Content = "Generate 5";
                SecondaryActionButton.Content = "UPPER";
                SecondaryActionButton.Visibility = Visibility.Visible;
                OutputBox.Text = DevToolsService.GenerateUuids(5, false);
                ToolStatusText.Text = "Generated 5 cryptographically random UUID v4 values.";
                break;
            case "timestamp":
                PrimaryActionButton.Content = "Convert";
                SecondaryActionButton.Content = "Now";
                SecondaryActionButton.Visibility = Visibility.Visible;
                InputBox.Text = "now";
                OutputBox.Text = DevToolsService.ConvertTimestamp("now");
                ToolStatusText.Text = "Converts Unix s/ms, ISO UTC, and Ethiopian Calendar simultaneously.";
                break;
        }
    }

    private void OnTabClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag })
        {
            SwitchTool(tag);
        }
    }

    private void OnPrimaryActionClick(object sender, RoutedEventArgs e)
    {
        Brush success = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
        Brush alert = (Brush)Application.Current.FindResource("NigatStatusAlertBrush");

        switch (_activeTool)
        {
            case "jwt":
                JwtInspectResult jwt = DevToolsService.DecodeJwt(InputBox.Text);
                if (jwt.Success)
                {
                    OutputBox.Text = $"// HEADER\n{jwt.HeaderJson}\n\n// PAYLOAD\n{jwt.PayloadJson}";
                    ToolStatusText.Foreground = success;
                    ToolStatusText.Text = jwt.ExpiryStatus;
                }
                else
                {
                    OutputBox.Text = string.Empty;
                    ToolStatusText.Foreground = alert;
                    ToolStatusText.Text = jwt.ErrorMessage;
                }
                break;

            case "json":
                var formatted = DevToolsService.FormatJson(InputBox.Text, minify: false);
                OutputBox.Text = formatted.Output;
                ToolStatusText.Foreground = formatted.Success ? success : alert;
                ToolStatusText.Text = formatted.Message;
                break;

            case "base64":
                OutputBox.Text = DevToolsService.EncodeBase64(InputBox.Text);
                ToolStatusText.Foreground = success;
                ToolStatusText.Text = "Encoded to Base64.";
                break;

            case "uuid":
                OutputBox.Text = DevToolsService.GenerateUuids(5, uppercase: false);
                ToolStatusText.Foreground = success;
                ToolStatusText.Text = "Generated 5 lowercase UUID v4 strings.";
                break;

            case "timestamp":
                OutputBox.Text = DevToolsService.ConvertTimestamp(InputBox.Text);
                ToolStatusText.Foreground = success;
                ToolStatusText.Text = "Timestamp converted.";
                break;
        }
    }

    private void OnSecondaryActionClick(object sender, RoutedEventArgs e)
    {
        Brush success = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
        Brush alert = (Brush)Application.Current.FindResource("NigatStatusAlertBrush");

        switch (_activeTool)
        {
            case "json":
                var min = DevToolsService.FormatJson(InputBox.Text, minify: true);
                OutputBox.Text = min.Output;
                ToolStatusText.Foreground = min.Success ? success : alert;
                ToolStatusText.Text = min.Message;
                break;

            case "base64":
                var dec = DevToolsService.DecodeBase64(InputBox.Text);
                OutputBox.Text = dec.Output;
                ToolStatusText.Foreground = dec.Success ? success : alert;
                ToolStatusText.Text = dec.Success ? "Decoded UTF-8 text." : dec.Error;
                break;

            case "uuid":
                OutputBox.Text = DevToolsService.GenerateUuids(5, uppercase: true);
                ToolStatusText.Foreground = success;
                ToolStatusText.Text = "Generated 5 uppercase UUID v4 strings.";
                break;

            case "timestamp":
                InputBox.Text = "now";
                OutputBox.Text = DevToolsService.ConvertTimestamp("now");
                ToolStatusText.Foreground = success;
                ToolStatusText.Text = "Updated to current UTC & Ethiopian time.";
                break;
        }
    }

    private void OnCopyOutputClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(OutputBox.Text)) return;
        try
        {
            Clipboard.SetText(OutputBox.Text);
            ToolStatusText.Foreground = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
            ToolStatusText.Text = "Output copied to clipboard.";
        }
        catch
        {
        }
    }
}
