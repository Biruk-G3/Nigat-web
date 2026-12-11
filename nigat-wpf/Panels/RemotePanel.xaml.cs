using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Services;

namespace Nigat.Panels;

public partial class RemotePanel : UserControl, IPanel
{
    private readonly PhoneRemoteServer _server;

    public string Id => "remote";
    public string TitleKey => "PanelRemoteTitle";
    public Geometry IconGeometry { get; } = Geometry.Parse("M7 2h10a2 2 0 0 1 2 2v16a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2zm5 16a1 1 0 1 0 0 2 1 1 0 0 0 0-2z");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 340.0;
    public UIElement View => this;

    public RemotePanel(PhoneRemoteServer server)
    {
        _server = server ?? throw new ArgumentNullException(nameof(server));
        InitializeComponent();
        _server.StateChanged += () => Dispatcher.BeginInvoke(RefreshDisplay);
        RefreshDisplay();
    }

    public void OnActivated() => RefreshDisplay();

    public void OnDeactivated()
    {
    }

    public void RefreshLocalization() => RefreshDisplay();

    public void RefreshDisplay()
    {
        bool running = _server.IsRunning;
        ToggleServerButton.Content = running ? "Stop Remote" : "Start Remote";
        ServerStatusText.Text = running ? "Live on Wi-Fi" : "Stopped";
        ServerStatusText.Foreground = (Brush)Application.Current.FindResource(
            running ? "NigatStatusSuccessBrush" : "NigatTextMutedBrush");

        LanUrlText.Text = running ? _server.ManualUrl : "Click Start Remote to bind Wi-Fi port";
        PinText.Text = _server.PairingPin;
        RequestsCountText.Text = _server.RequestsServed.ToString();
        LastActionText.Text = _server.LastActionSummary;

        try
        {
            bool[,] matrix = QrMatrixGenerator.Encode(_server.PairingUrl);
            QrCodeImage.Source = RenderQrDrawing(matrix);
        }
        catch
        {
            QrCodeImage.Source = null;
        }
    }

    private void OnToggleServerClick(object sender, RoutedEventArgs e)
    {
        if (_server.IsRunning)
        {
            _server.Stop();
        }
        else
        {
            _server.Start();
        }
        RefreshDisplay();
    }

    private void OnRotatePinClick(object sender, RoutedEventArgs e)
    {
        _server.RotateCredentials();
        RefreshDisplay();
    }

    private static DrawingImage RenderQrDrawing(bool[,] matrix)
    {
        int size = matrix.GetLength(0);
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(
            Brushes.White,
            null,
            new RectangleGeometry(new Rect(0, 0, size, size))));

        var darkGeometry = new GeometryGroup();
        for (int r = 0; r < size; r++)
        {
            for (int c = 0; c < size; c++)
            {
                if (matrix[r, c])
                {
                    darkGeometry.Children.Add(new RectangleGeometry(new Rect(c, r, 1.0, 1.0)));
                }
            }
        }

        group.Children.Add(new GeometryDrawing(Brushes.Black, null, darkGeometry));
        var drawing = new DrawingImage(group);
        drawing.Freeze();
        return drawing;
    }
}
