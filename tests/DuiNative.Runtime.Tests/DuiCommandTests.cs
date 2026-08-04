using System;
using System.Threading;
using System.Threading.Tasks;
using DuiNative.Contracts;
using Xunit;

namespace DuiNative.Tests;

public sealed class DuiCommandTests
{
    [Fact]
    public async Task AsyncCommandPublishesProgressAndCompletion()
    {
        var changes = 0;
        var command = new DuiAsyncCommand(context =>
        {
            context.ReportProgress(0.5);
            return Task.CompletedTask;
        });
        command.StateChanged += () => changes++;

        await command.ExecuteAsync();

        Assert.False(command.Pending);
        Assert.Equal(1d, command.Progress);
        Assert.Null(command.Error);
        Assert.True(changes >= 3);
    }

    [Fact]
    public async Task AsyncCommandKeepsTheFailureForTheUiToDisplay()
    {
        var command = new DuiAsyncCommand(_ =>
            Task.FromException(new InvalidOperationException("演示错误")));

        await command.ExecuteAsync();

        Assert.False(command.Pending);
        Assert.Equal("演示错误", command.Error?.Message);
        command.ClearError();
        Assert.Null(command.Error);
    }

    [Fact]
    public async Task AsyncCommandCanBeCancelledWithoutBecomingAnError()
    {
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var command = new DuiAsyncCommand(async context =>
        {
            started.SetResult(true);
            await Task.Delay(Timeout.Infinite, context.CancellationToken);
        });

        var execution = command.ExecuteAsync();
        await started.Task;
        command.Cancel();
        await execution;

        Assert.False(command.Pending);
        Assert.Null(command.Error);
    }
}
