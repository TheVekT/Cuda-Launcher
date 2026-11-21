using CmlLib.Core;
using Launcher.Engine.Game.Abstractions;
using Launcher.Engine.Instances.Abstractions;

namespace Launcher.Engine.Game.Validation;

/// <summary>
/// Resolves a suitable Java binary and validates JVM arguments via <see cref="JvmArgumentsValidator"/>.
/// </summary>
public class JvmValidationService : IJvmValidationService
{
    private readonly JvmArgumentsValidator _validator;
    private readonly IInstanceFileSystemService _instanceFileSystemService;
    private readonly IJavaPathResolver _javaPathResolver;

    public JvmValidationService(
        JvmArgumentsValidator validator,
        IInstanceFileSystemService instanceFileSystemService,
        IJavaPathResolver javaPathResolver)
    {
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _instanceFileSystemService = instanceFileSystemService ?? throw new ArgumentNullException(nameof(instanceFileSystemService));
        _javaPathResolver = javaPathResolver ?? throw new ArgumentNullException(nameof(javaPathResolver));
    }

    /// <inheritdoc />
    public async Task<JvmValidationResult> ValidateAsync(
        string? jvmArguments,
        string? explicitJavaPath = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jvmArguments))
            return new JvmValidationResult(true, null);

        cancellationToken.ThrowIfCancellationRequested();

        var javaExecutable = ResolveJavaBinary(explicitJavaPath);
        var result = await _validator.ValidateAsync(javaExecutable, jvmArguments, cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        if (result.IsValid)
            return new JvmValidationResult(true, null);

        string errorMessage = !string.IsNullOrWhiteSpace(result.RejectedArgument)
            ? $"Invalid argument: {result.RejectedArgument}"
            : (result.ErrorMessage ?? "Invalid JVM arguments");

        return new JvmValidationResult(false, errorMessage);
    }

    private string ResolveJavaBinary(string? explicitJavaPath)
    {
        if (!string.IsNullOrWhiteSpace(explicitJavaPath))
            return explicitJavaPath;

        var globalMcPath = new MinecraftPath(_instanceFileSystemService.GetSharedGameDataPath());
        var resolved = _javaPathResolver.ResolveJavaPath(globalMcPath, "1.20.1");
        return !string.IsNullOrWhiteSpace(resolved) ? resolved : "javaw.exe";
    }
}
