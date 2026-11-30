namespace Launcher.Engine.Game.Abstractions;

/// <summary>
/// Represents the outcome of validating user-supplied JVM arguments.
/// </summary>
public sealed record JvmValidationResult(bool IsValid, string? ErrorMessage);

/// <summary>
/// Validates JVM arguments against a resolved Java runtime.
/// </summary>
public interface IJvmValidationService
{
    /// <summary>
    /// Validates the specified JVM arguments string asynchronously.
    /// </summary>
    /// <param name="jvmArguments">The raw JVM arguments string.</param>
    /// <param name="explicitJavaPath">Optional explicit path to the Java executable.</param>
    /// <param name="cancellationToken">Token used to cancel validation.</param>
    Task<JvmValidationResult> ValidateAsync(
        string? jvmArguments,
        string? explicitJavaPath = null,
        CancellationToken cancellationToken = default);
}
