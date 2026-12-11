using System.Windows;
using System.Windows.Media;

namespace Nigat.Panels;

/// <summary>
/// Contract implemented by every panel hosted inside the expanded Nigat notch.
/// Keeps panel sizing, dock icon geometry, and lifecycle hooks modular.
/// </summary>
public interface IPanel
{
    string Id { get; }
    string TitleKey { get; }
    Geometry IconGeometry { get; }
    double ExpandedWidth { get; }
    double ExpandedHeight { get; }
    UIElement View { get; }

    void OnActivated();
    void OnDeactivated();
    void RefreshLocalization();
}
