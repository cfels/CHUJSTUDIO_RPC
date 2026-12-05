using Microsoft.UI.Composition;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace FLPresence;

public class UnRetardedAcrylicDrop : SystemBackdrop
{
    public static readonly Color DefaultTint = Color.FromArgb(255, 25, 25, 25);

    public const float DefaultTintOpacity = 0.80f;
    public const float DefaultLuminosityOpacity = 0.6f;
    public const float MatchedTintOpacity = 0.85f;
    public const float MatchedLuminosityOpacity = 0.2f;
    public const float FlyoutTintOpacity = 0f;
    public const float FlyoutLuminosityOpacity = 0f;

    private DesktopAcrylicController? _controller;
    private SystemBackdropConfiguration? _config;
    private Color _tintColor = DefaultTint;
    private float _tintOpacity = DefaultTintOpacity;
    private float _luminosityOpacity = DefaultLuminosityOpacity;

    public void Apply(Color tintColor, float tintOpacity, float luminosityOpacity)
    {
        _tintColor = tintColor;
        _tintOpacity = tintOpacity;
        _luminosityOpacity = luminosityOpacity;

        if (_controller == null)
            return;

        _controller.TintColor = _tintColor;
        _controller.TintOpacity = _tintOpacity;
        _controller.LuminosityOpacity = _luminosityOpacity;
    }

    protected override void OnTargetConnected(
        ICompositionSupportsSystemBackdrop connectedTarget, XamlRoot xamlRoot)
    {
        _config = new SystemBackdropConfiguration
        {
            IsInputActive = true,
            Theme = SystemBackdropTheme.Dark
        };

        _controller = new DesktopAcrylicController
        {
            TintColor = _tintColor,
            TintOpacity = _tintOpacity,
            LuminosityOpacity = _luminosityOpacity,
            FallbackColor = _tintColor
        };

        _controller.AddSystemBackdropTarget(connectedTarget);
        _controller.SetSystemBackdropConfiguration(_config);
    }

    protected override void OnTargetDisconnected(
        ICompositionSupportsSystemBackdrop disconnectedTarget)
    {
        _controller?.RemoveSystemBackdropTarget(disconnectedTarget);
        _controller?.Dispose();
        _controller = null;
    }
}