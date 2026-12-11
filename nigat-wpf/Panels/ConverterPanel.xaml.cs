using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Nigat.Services;

namespace Nigat.Panels;

public partial class ConverterPanel : UserControl, IPanel
{
    private string? _sourcePath;

    public string Id => "converter";
    public string TitleKey => "NavConverter";
    public Geometry IconGeometry { get; } = Geometry.Parse("M4 6a2 2 0 0 1 2-2h12a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6zm4 9l3-3 3 3 2-2 2 2");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public ConverterPanel()
    {
        InitializeComponent();
    }

    public void OnActivated() { }
    public void OnDeactivated() { }
    public void RefreshLocalization() { }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnFileDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            SetSource(files[0]);
        }
    }

    private void OnPickImageClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Images (*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp;*.tiff)|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp;*.tiff|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog() == true)
        {
            SetSource(dialog.FileName);
        }
    }

    private void SetSource(string path)
    {
        _sourcePath = path;
        SelectedFileText.Text = Path.GetFileName(path);
        ResultText.Text = string.Empty;
    }

    private void OnQualityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (QualityLabel is not null)
        {
            QualityLabel.Text = $"{(int)Math.Round(e.NewValue)}%";
        }
    }

    private void OnConvertClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_sourcePath) || !File.Exists(_sourcePath))
        {
            ResultText.Foreground = (Brush)Application.Current.FindResource("NigatStatusAlertBrush");
            ResultText.Text = "Please choose or drop an image file first.";
            return;
        }

        string format = (FormatCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "PNG";
        int quality = (int)Math.Round(QualitySlider.Value);
        int maxWidth = int.TryParse((ResizeCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString(), out int mw) ? mw : 0;

        try
        {
            string outPath = ImageConverterService.ConvertImage(_sourcePath, format, quality, maxWidth);
            ResultText.Foreground = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
            ResultText.Text = $"Saved: {Path.GetFileName(outPath)}";
        }
        catch (Exception ex)
        {
            ResultText.Foreground = (Brush)Application.Current.FindResource("NigatStatusAlertBrush");
            ResultText.Text = ex.Message;
        }
    }
}
