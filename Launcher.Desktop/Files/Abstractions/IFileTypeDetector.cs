using Launcher.Desktop.Files.Models;

namespace Launcher.Desktop.Files.Abstractions;

/// <summary>
/// Detects the content type of user-supplied files for import workflows.
/// </summary>
public interface IFileTypeDetector
{
    /// <summary>
    /// Inspects the specified file and determines its <see cref="ParsedFileType"/>.
    /// </summary>
    /// <param name="filePath">Path to the file to inspect.</param>
    /// <returns>The detected <see cref="ParsedFileType"/>.</returns>
    Task<ParsedFileType> ParseFileAsync(string filePath);
}
