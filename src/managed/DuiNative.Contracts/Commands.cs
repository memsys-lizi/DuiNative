using System;
using System.Threading;
using System.Threading.Tasks;

namespace DuiNative.Contracts;

public interface IDuiCommand
{
    bool Pending { get; }
    bool CanExecute { get; }
    double? Progress { get; }
    Exception? Error { get; }
    void Cancel();
}

public abstract class DuiCommandBase : IDuiCommand
{
    private CancellationTokenSource? _cancellation;

    public event Action? StateChanged;

    public bool Pending { get; private set; }
    public bool CanExecute { get; protected set; } = true;
    public double? Progress { get; protected set; }
    public Exception? Error { get; private set; }

    public void Cancel()
    {
        _cancellation?.Cancel();
    }

    protected async Task RunAsync(Func<CancellationToken, Task> action)
    {
        if (!CanExecute || Pending)
        {
            return;
        }

        _cancellation = new CancellationTokenSource();
        Pending = true;
        Error = null;
        StateChanged?.Invoke();
        try
        {
            await action(_cancellation.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (_cancellation.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Error = exception;
        }
        finally
        {
            Pending = false;
            _cancellation.Dispose();
            _cancellation = null;
            StateChanged?.Invoke();
        }
    }
}

public sealed class DuiCommand : DuiCommandBase
{
    private readonly Action _execute;

    public DuiCommand(Action execute)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
    }

    public void Execute()
    {
        if (CanExecute && !Pending)
        {
            _execute();
        }
    }
}

public sealed class DuiCommand<T> : DuiCommandBase
{
    private readonly Action<T> _execute;

    public DuiCommand(Action<T> execute)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
    }

    public void Execute(T value)
    {
        if (CanExecute && !Pending)
        {
            _execute(value);
        }
    }
}

public sealed class DuiAsyncCommand : DuiCommandBase
{
    private readonly Func<CancellationToken, Task> _execute;

    public DuiAsyncCommand(Func<CancellationToken, Task> execute)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
    }

    public Task ExecuteAsync() => RunAsync(_execute);
}
