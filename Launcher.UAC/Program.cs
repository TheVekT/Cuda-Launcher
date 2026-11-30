using System.Text.Json;

namespace Launcher.UAC;

public class SymlinkJob
{
    public string SourcePath { get; set; } = string.Empty;
    public string DestPath { get; set; } = string.Empty;
    public HashSet<string>? Inclusions { get; set; }

    public SymlinkJob() { }

    public SymlinkJob(string sourcePath, string destPath, HashSet<string>? inclusions)
    {
        SourcePath = sourcePath;
        DestPath = destPath;
        Inclusions = inclusions;
    }
}

static class Program
{
    static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.Error.WriteLine("Error: Missing command-line arguments.");
            PrintUsage();
            return 1;
        }

        if (args[0] is "-h" or "--help" or "/?")
        {
            PrintUsage();
            return 0;
        }

        // Job file mode: direct file path as single argument
        if (args.Length == 1 && (args[0].EndsWith(".json", StringComparison.OrdinalIgnoreCase) || File.Exists(args[0])))
        {
            return ProcessJobFile(args[0]);
        }

        // Job file mode: explicit flag
        if (args[0] is "-j" or "--job" && args.Length >= 2)
        {
            return ProcessJobFile(args[1]);
        }

        // Named options mode: --link and --target
        string? linkArg = null;
        string? targetArg = null;

        for (int i = 0; i < args.Length; i++)
        {
            if ((args[i] is "-l" or "--link") && i + 1 < args.Length)
            {
                linkArg = args[++i];
            }
            else if ((args[i] is "-t" or "--target") && i + 1 < args.Length)
            {
                targetArg = args[++i];
            }
        }

        if (linkArg != null && targetArg != null)
        {
            return CreateSingleLink(linkArg, targetArg);
        }

        // Positional arguments mode: <linkPath> <targetPath>
        if (args.Length == 2)
        {
            string arg0 = args[0];
            string arg1 = args[1];

            // Resolve link and target: standard convention is <linkPath> <targetPath>,
            // but also detect if the existing target was passed first.
            string linkPath;
            string targetPath;

            bool arg0Exists = Directory.Exists(arg0) || File.Exists(arg0);
            bool arg1Exists = Directory.Exists(arg1) || File.Exists(arg1);

            if (arg0Exists && !arg1Exists)
            {
                targetPath = arg0;
                linkPath = arg1;
            }
            else
            {
                linkPath = arg0;
                targetPath = arg1;
            }

            return CreateSingleLink(linkPath, targetPath);
        }

        Console.Error.WriteLine("Error: Invalid command-line arguments.");
        PrintUsage();
        return 1;
    }

    static void PrintUsage()
    {
        Console.Error.WriteLine("Usage:");
        Console.Error.WriteLine("  Launcher Helper <linkPath> <targetPath>");
        Console.Error.WriteLine("  Launcher Helper --link <linkPath> --target <targetPath>");
        Console.Error.WriteLine("  Launcher Helper <jobFilePath.json>");
        Console.Error.WriteLine("  Launcher Helper --job <jobFilePath.json>");
    }

    static int CreateSingleLink(string linkPath, string targetPath, bool? isDirectoryHint = null)
    {
        if (string.IsNullOrWhiteSpace(linkPath) || string.IsNullOrWhiteSpace(targetPath))
        {
            Console.Error.WriteLine("Error: Link path or target path is empty.");
            return 1;
        }

        string normalizedTarget;
        string normalizedLink;

        try
        {
            normalizedTarget = Path.GetFullPath(targetPath);
            normalizedLink = Path.GetFullPath(linkPath);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            Console.Error.WriteLine($"Error: Invalid path format: {ex.Message}");
            return 1;
        }

        bool isDirectory;
        if (isDirectoryHint.HasValue)
        {
            isDirectory = isDirectoryHint.Value;
            if (isDirectory && !Directory.Exists(normalizedTarget))
            {
                Console.Error.WriteLine($"Error: Target directory does not exist: {normalizedTarget}");
                return 2;
            }

            if (!isDirectory && !File.Exists(normalizedTarget))
            {
                Console.Error.WriteLine($"Error: Target file does not exist: {normalizedTarget}");
                return 2;
            }
        }
        else
        {
            bool dirExists = Directory.Exists(normalizedTarget);
            bool fileExists = File.Exists(normalizedTarget);

            if (!dirExists && !fileExists)
            {
                Console.Error.WriteLine($"Error: Target does not exist on disk: {normalizedTarget}");
                return 2;
            }

            isDirectory = dirExists;
        }

        // Prepare destination: ensure parent directory exists and remove existing link/item
        try
        {
            string? parentDir = Path.GetDirectoryName(normalizedLink);
            if (!string.IsNullOrEmpty(parentDir) && !Directory.Exists(parentDir))
            {
                Directory.CreateDirectory(parentDir);
            }

            RemoveExisting(normalizedLink);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Error: Failed to prepare destination path '{normalizedLink}': {ex.Message}");
            return 3;
        }

        // Create symbolic link using native BCL API
        try
        {
            if (isDirectory)
            {
                Directory.CreateSymbolicLink(normalizedLink, normalizedTarget);
            }
            else
            {
                File.CreateSymbolicLink(normalizedLink, normalizedTarget);
            }

            return 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Error: Failed to create symbolic link '{normalizedLink}' -> '{normalizedTarget}': {ex.Message}");
            return 3;
        }
    }

    static void RemoveExisting(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: false);
            return;
        }

        if (File.Exists(path))
        {
            File.Delete(path);
            return;
        }

        // Handle broken symbolic links where Directory.Exists and File.Exists return false
        try
        {
            var attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.Directory) != 0)
            {
                Directory.Delete(path, recursive: false);
            }
            else
            {
                File.Delete(path);
            }
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
    }

    static int ProcessJobFile(string jobFilePath)
    {
        string normalizedJobPath;
        try
        {
            normalizedJobPath = Path.GetFullPath(jobFilePath);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            Console.Error.WriteLine($"Error: Invalid job file path format: {ex.Message}");
            return 1;
        }

        if (!File.Exists(normalizedJobPath))
        {
            Console.Error.WriteLine($"Error: Job file does not exist: {normalizedJobPath}");
            return 1;
        }

        SymlinkJob? job;
        try
        {
            var json = File.ReadAllText(normalizedJobPath);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            job = JsonSerializer.Deserialize<SymlinkJob>(json, options);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: Failed to parse job file JSON: {ex.Message}");
            return 1;
        }
        finally
        {
            try
            {
                if (File.Exists(normalizedJobPath))
                {
                    File.Delete(normalizedJobPath);
                }
            }
            catch
            {
                // Ignore cleanup failures of temporary job file
            }
        }

        if (job == null || string.IsNullOrWhiteSpace(job.SourcePath) || string.IsNullOrWhiteSpace(job.DestPath))
        {
            Console.Error.WriteLine("Error: Job file contains invalid or incomplete paths.");
            return 1;
        }

        string sourceBase;
        string destBase;
        try
        {
            sourceBase = Path.GetFullPath(job.SourcePath);
            destBase = Path.GetFullPath(job.DestPath);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            Console.Error.WriteLine($"Error: Invalid path in job file: {ex.Message}");
            return 1;
        }

        if (!Directory.Exists(sourceBase))
        {
            Console.Error.WriteLine($"Error: Target source directory does not exist: {sourceBase}");
            return 2;
        }

        try
        {
            if (!Directory.Exists(destBase))
            {
                Directory.CreateDirectory(destBase);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Error: Failed to create destination directory '{destBase}': {ex.Message}");
            return 3;
        }

        var safeInclusions = job.Inclusions != null
            ? new HashSet<string>(job.Inclusions, StringComparer.OrdinalIgnoreCase)
            : null;

        // 1. Process directories in source
        foreach (var dirPath in Directory.GetDirectories(sourceBase))
        {
            var dirName = Path.GetFileName(dirPath);
            if (safeInclusions != null && !safeInclusions.Contains(dirName))
            {
                continue;
            }

            var linkDir = Path.Combine(destBase, dirName);
            var result = CreateSingleLink(linkDir, dirPath, isDirectoryHint: true);
            if (result != 0)
            {
                return result;
            }
        }

        // 2. Process files in source
        foreach (var filePath in Directory.GetFiles(sourceBase))
        {
            var fileName = Path.GetFileName(filePath);
            if (safeInclusions != null && !safeInclusions.Contains(fileName))
            {
                continue;
            }

            var linkFile = Path.Combine(destBase, fileName);
            var result = CreateSingleLink(linkFile, filePath, isDirectoryHint: false);
            if (result != 0)
            {
                return result;
            }
        }

        return 0;
    }
}
