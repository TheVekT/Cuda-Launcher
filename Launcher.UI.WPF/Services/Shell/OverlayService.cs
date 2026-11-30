using CommunityToolkit.Mvvm.Messaging;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Services.Shell.Abstractions;

namespace Launcher.UI.WPF.Services.Shell;

public class OverlayService : IOverlayService
{
    private Action<object?>? _updateOverlayAction;
    private object? _currentOverlay;
    private bool _isClosable = true;

    public void RegisterOverlaySetter(Action<object?> updateOverlayAction)
    {
        _updateOverlayAction = updateOverlayAction;
    }

    public void Show(object viewModel)
    {
        if (_currentOverlay != null && !ReferenceEquals(_currentOverlay, viewModel) && _currentOverlay is IDisposable previousDisposable)
        {
            previousDisposable.Dispose();
        }

        _currentOverlay = viewModel;
        _updateOverlayAction?.Invoke(viewModel);
    }

    public void Close()
    {
        if (!_isClosable)
        {
            WeakReferenceMessenger.Default.Send(new OverlayBlinkMessage());
            return;
        }

        var overlayToDispose = _currentOverlay as IDisposable;
        _currentOverlay = null;

        _updateOverlayAction?.Invoke(null);
        _isClosable = true;

        overlayToDispose?.Dispose();
    }

    public void SetClosable(bool isClosable)
    {
        _isClosable = isClosable;
    }
}
