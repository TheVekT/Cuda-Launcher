using Launcher.Engine.Game.Abstractions;

namespace Launcher.UI.WPF.Helpers.Validation;

/// <summary>
/// Coordinates debounced and immediate JVM argument validation for ViewModels.
/// </summary>
public sealed class JvmValidationController : IDisposable
{
    private readonly IJvmValidationService _validationService;
    private readonly Action<bool, string?> _onResult;
    private readonly int _debounceMilliseconds;
    private readonly object _syncLock = new();

    private CancellationTokenSource? _debounceCts;
    private string? _lastValidatedText;

    public JvmValidationController(
        IJvmValidationService validationService,
        Action<bool, string?> onResult,
        int debounceMilliseconds = 1500)
    {
        _validationService = validationService ?? throw new ArgumentNullException(nameof(validationService));
        _onResult = onResult ?? throw new ArgumentNullException(nameof(onResult));
        _debounceMilliseconds = debounceMilliseconds;
    }

    /// <summary>
    /// Schedules debounced validation after input changes.
    /// </summary>
    public void ScheduleValidation(string? jvmArguments)
    {
        if (string.IsNullOrWhiteSpace(jvmArguments))
        {
            CancelPending();
            _lastValidatedText = jvmArguments;
            _onResult(true, null);
            return;
        }

        if (string.Equals(jvmArguments, _lastValidatedText, StringComparison.Ordinal))
            return;

        _ = RunValidationAsync(jvmArguments, immediate: false);
    }

    /// <summary>
    /// Validates the specified JVM arguments immediately (e.g., on LostFocus).
    /// </summary>
    public Task ValidateNowAsync(string? jvmArguments)
    {
        if (string.IsNullOrWhiteSpace(jvmArguments))
        {
            CancelPending();
            _lastValidatedText = jvmArguments;
            _onResult(true, null);
            return Task.CompletedTask;
        }

        if (string.Equals(jvmArguments, _lastValidatedText, StringComparison.Ordinal))
            return Task.CompletedTask;

        return RunValidationAsync(jvmArguments, immediate: true);
    }

    private async Task RunValidationAsync(string jvmArguments, bool immediate)
    {
        CancellationToken token;
        lock (_syncLock)
        {
            _debounceCts?.Cancel();
            _debounceCts?.Dispose();
            _debounceCts = new CancellationTokenSource();
            token = _debounceCts.Token;
        }

        try
        {
            if (!immediate)
            {
                await Task.Delay(_debounceMilliseconds, token);
            }

            var result = await _validationService.ValidateAsync(jvmArguments, cancellationToken: token);
            if (token.IsCancellationRequested)
                return;

            _lastValidatedText = jvmArguments;
            _onResult(result.IsValid, result.ErrorMessage);
        }
        catch (OperationCanceledException)
        {
            // Superseded by newer input or disposed.
        }
    }

    private void CancelPending()
    {
        lock (_syncLock)
        {
            _debounceCts?.Cancel();
            _debounceCts?.Dispose();
            _debounceCts = null;
        }
    }

    public void Dispose()
    {
        CancelPending();
    }
}
