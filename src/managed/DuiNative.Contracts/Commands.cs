using System;
using System.Threading;
using System.Threading.Tasks;

namespace DuiNative.Contracts;

public interface IDuiCommand
{
    event Action? StateChanged;
    bool Pending { get; }
    bool CanExecute { get; }
    double? Progress { get; }
    Exception? Error { get; }
    void Cancel();
}

public abstract class DuiCommandBase : IDuiCommand
{
    private CancellationTokenSource? _cancellation;
    private SynchronizationContext? _notificationContext;

    public event Action? StateChanged;

    public bool Pending { get; private set; }
    public bool CanExecute { get; protected set; } = true;
    public double? Progress { get; protected set; }
    public Exception? Error { get; private set; }

    public void Cancel()
    {
        _cancellation?.Cancel();
    }

    public void SetCanExecute(bool value)
    {
        if (CanExecute == value) return;
        CanExecute = value;
        StateChanged?.Invoke();
    }

    public void ClearError()
    {
        if (Error == null) return;
        Error = null;
        StateChanged?.Invoke();
    }

    protected void Run(Action action)
    {
        if (!CanExecute || Pending) return;
        Pending = true;
        Error = null;
        Progress = null;
        StateChanged?.Invoke();
        try
        {
            action();
        }
        catch (Exception exception)
        {
            Error = exception;
        }
        finally
        {
            Pending = false;
            StateChanged?.Invoke();
        }
    }

    protected async Task RunAsync(Func<CancellationToken, Task> action)
    {
        if (!CanExecute || Pending)
        {
            return;
        }

        _cancellation = new CancellationTokenSource();
        _notificationContext = SynchronizationContext.Current;
        Pending = true;
        Error = null;
        Progress = 0;
        StateChanged?.Invoke();
        try
        {
            await action(_cancellation.Token);
            Progress = 1;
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
            _notificationContext = null;
            StateChanged?.Invoke();
        }
    }

    internal void ReportProgress(double value)
    {
        value = Math.Max(0, Math.Min(1, value));
        var context = _notificationContext;
        if (context != null && !ReferenceEquals(context, SynchronizationContext.Current))
        {
            context.Post(state => ReportProgress((double)state!), value);
            return;
        }
        if (Progress.HasValue && Math.Abs(Progress.Value - value) < double.Epsilon) return;
        Progress = value;
        StateChanged?.Invoke();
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
        Run(_execute);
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
        Run(() => _execute(value));
    }
}

public sealed class DuiCommandContext
{
    private readonly DuiCommandBase _owner;

    internal DuiCommandContext(DuiCommandBase owner, CancellationToken cancellationToken)
    {
        _owner = owner;
        CancellationToken = cancellationToken;
    }

    public CancellationToken CancellationToken { get; }
    public void ReportProgress(double value) => _owner.ReportProgress(value);
}

public sealed class DuiAsyncCommand : DuiCommandBase
{
    private readonly Func<DuiCommandContext, Task> _execute;

    public DuiAsyncCommand(Func<DuiCommandContext, Task> execute)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
    }

    public Task ExecuteAsync() => RunAsync(token => _execute(new DuiCommandContext(this, token)));
}
