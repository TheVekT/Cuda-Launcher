using System.Diagnostics;
using Launcher.Engine.Game.Abstractions;

namespace Launcher.Engine.Game;

/// <summary>
/// Owns the active Minecraft OS process, monitors its exit, and provides safe stop/cleanup operations.
/// </summary>
public sealed class GameSessionManager : IGameSessionManager
{
    private readonly object _syncLock = new();
    private Process? _activeProcess;
    private TaskCompletionSource? _exitTcs;
    private bool _disposed;

    public bool IsRunning
    {
        get
        {
            lock (_syncLock)
            {
                return _activeProcess is { HasExited: false };
            }
        }
    }

    public event Action<bool>? RunningStateChanged;

    public void TrackProcess(Process process)
    {
        ArgumentNullException.ThrowIfNull(process);

        TaskCompletionSource tcs;
        lock (_syncLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            _activeProcess = process;
            tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _exitTcs = tcs;
        }

        RunningStateChanged?.Invoke(true);
        _ = MonitorProcessAsync(process, tcs);
    }

    public async Task WaitForExitAsync(CancellationToken cancellationToken = default)
    {
        Task? exitTask;
        lock (_syncLock)
        {
            exitTask = _exitTcs?.Task;
        }

        if (exitTask != null)
        {
            await exitTask.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task StopGameAsync(CancellationToken cancellationToken = default)
    {
        Process? process;
        Task? exitTask;

        lock (_syncLock)
        {
            process = _activeProcess;
            exitTask = _exitTcs?.Task;
        }

        if (process != null)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[GameSessionManager] Error stopping game process: {ex.Message}");
            }
        }

        if (exitTask != null)
        {
            await exitTask.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task MonitorProcessAsync(Process process, TaskCompletionSource tcs)
    {
        try
        {
            await process.WaitForExitAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[GameSessionManager] Error waiting for game process exit: {ex.Message}");
        }
        finally
        {
            lock (_syncLock)
            {
                if (ReferenceEquals(_activeProcess, process))
                    _activeProcess = null;

                if (ReferenceEquals(_exitTcs, tcs))
                    _exitTcs = null;
            }

            try
            {
                process.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[GameSessionManager] Error disposing process: {ex.Message}");
            }

            tcs.TrySetResult();
            RunningStateChanged?.Invoke(false);
        }
    }

    public void Dispose()
    {
        Process? processToDispose;
        TaskCompletionSource? tcsToComplete;

        lock (_syncLock)
        {
            if (_disposed)
                return;

            _disposed = true;
            processToDispose = _activeProcess;
            tcsToComplete = _exitTcs;
            _activeProcess = null;
            _exitTcs = null;
        }

        if (processToDispose != null)
        {
            try
            {
                if (!processToDispose.HasExited)
                    processToDispose.Kill(entireProcessTree: true);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[GameSessionManager] Error killing process on dispose: {ex.Message}");
            }

            processToDispose.Dispose();
        }

        tcsToComplete?.TrySetResult();
    }
}
