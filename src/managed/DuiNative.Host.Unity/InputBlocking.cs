using System;

namespace DuiNative.Host.Unity;

/// <summary>
/// A game-specific adapter that stops the game from acting on input while DuiNative owns it.
/// Unity's legacy Input API exposes global state, so generic UI code cannot consume a key for every game.
/// </summary>
public interface IDuiGameInputBlocker
{
    void SetBlocked(bool blockMouse, bool blockKeyboard);
}

internal sealed class DuiInputBlockerRegistration : IDisposable
{
    private Action? _dispose;
    public DuiInputBlockerRegistration(Action dispose) => _dispose = dispose;
    public void Dispose()
    {
        var dispose = _dispose;
        _dispose = null;
        dispose?.Invoke();
    }
}
