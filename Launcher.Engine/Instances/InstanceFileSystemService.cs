using System.Diagnostics;
using System.IO.Compression;
using Launcher.Engine.Common.Enums;
using Launcher.Engine.Config.Abstractions;
using Launcher.Engine.Instances.Abstractions;
using Launcher.Engine.Instances.Models;
using Launcher.Engine.System.Abstractions;

namespace Launcher.Engine.Instances;

public class InstanceFileSystemService : IInstanceFileSystemService
{
    private readonly string _instancesBasePath;
    private readonly string _portableGlobalPath;
    // ReSharper disable once PrivateFieldCanBeConvertedToLocalVariable
    private readonly ILauncherPathsService _pathsService;
    private readonly ISymlinkService _symlinkService;

    public InstanceFileSystemService(ILauncherPathsService pathsService, ISymlinkService symlinkService)
    {
        _pathsService = pathsService;
        _symlinkService = symlinkService;
        
        _instancesBasePath = _pathsService.InstancesDirectory;
        _portableGlobalPath = Path.Combine(_pathsService.DataDirectory, "Global");
    }

    public string GetSharedGameDataPath()
    {
        if (!Directory.Exists(_portableGlobalPath)) Directory.CreateDirectory(_portableGlobalPath);
        return _portableGlobalPath;
    }

    public string GetExternalMinecraftPath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");
    }
    
    private string GetInstanceRootPath(MinecraftInstance instance)
    {
        if (instance.IsolationType == IsolationType.Global)
            return GetExternalMinecraftPath();
            
        return Path.Combine(_instancesBasePath, instance.Id);
    }

    public async Task ImportModAsync(MinecraftInstance? instance, string sourceFilePath, CancellationToken cancellationToken = default)
    {
        if (instance == null) 
            throw new ArgumentNullException(nameof(instance));
        await CopyFileToInstanceFolderAsync(instance, "mods", sourceFilePath, cancellationToken);
    }

    public async Task ImportResourcePackAsync(MinecraftInstance? instance, string sourceFilePath, CancellationToken cancellationToken = default)
    {
        if (instance == null) 
            throw new ArgumentNullException(nameof(instance));
        await CopyFileToInstanceFolderAsync(instance, "resourcepacks", sourceFilePath, cancellationToken);
    }

    public async Task ImportShaderPackAsync(MinecraftInstance? instance, string sourceFilePath, CancellationToken cancellationToken = default)
    {
        if (instance == null) 
            throw new ArgumentNullException(nameof(instance));
        await CopyFileToInstanceFolderAsync(instance, "shaderpacks", sourceFilePath, cancellationToken);
    }

    public async Task<string> ImportSaveAsync(MinecraftInstance? instance, string sourceZipPath, CancellationToken cancellationToken = default)
    {
        if (instance == null)
            throw new ArgumentNullException(nameof(instance));

        var savesDir = GetSavesDirectory(instance);
        string saveName = Path.GetFileNameWithoutExtension(sourceZipPath);
        string tempExtractPath = Path.Combine(savesDir, $".import_{Guid.NewGuid():N}");

        return await Task.Run(async () =>
        {
            try
            {
                Directory.CreateDirectory(tempExtractPath);
                string fullTempRoot = Path.GetFullPath(tempExtractPath)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

                using (var archive = ZipFile.OpenRead(sourceZipPath))
                {
                    foreach (var entry in archive.Entries)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        if (string.IsNullOrWhiteSpace(entry.FullName))
                            continue;

                        string destinationPath = Path.GetFullPath(Path.Combine(tempExtractPath, entry.FullName));
                        if (!destinationPath.StartsWith(fullTempRoot, StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidDataException($"Archive entry '{entry.FullName}' attempts path traversal outside the target directory.");
                        }

                        if (string.IsNullOrEmpty(entry.Name))
                        {
                            Directory.CreateDirectory(destinationPath);
                            continue;
                        }

                        string? parentDir = Path.GetDirectoryName(destinationPath);
                        if (!string.IsNullOrEmpty(parentDir))
                        {
                            Directory.CreateDirectory(parentDir);
                        }

                        await using var entryStream = entry.Open();
                        await using var destStream = new FileStream(
                            destinationPath,
                            FileMode.Create,
                            FileAccess.Write,
                            FileShare.None,
                            bufferSize: 81920,
                            useAsync: true);
                        await entryStream.CopyToAsync(destStream, cancellationToken);
                    }
                }

                // If the archive contains a single top-level folder and no root files, unwrap that folder as the world root.
                var extractedDirs = Directory.GetDirectories(tempExtractPath);
                var extractedFiles = Directory.GetFiles(tempExtractPath);

                string worldSourceDir;
                string finalFolderName;

                if (extractedDirs.Length == 1 && extractedFiles.Length == 0)
                {
                    worldSourceDir = extractedDirs[0];
                    finalFolderName = new DirectoryInfo(worldSourceDir).Name;
                }
                else
                {
                    worldSourceDir = tempExtractPath;
                    finalFolderName = saveName;
                }

                int counter = 1;
                string uniqueFolderName = finalFolderName;
                while (Directory.Exists(Path.Combine(savesDir, uniqueFolderName)))
                {
                    uniqueFolderName = $"{finalFolderName} ({counter++})";
                }

                cancellationToken.ThrowIfCancellationRequested();

                string finalPath = Path.Combine(savesDir, uniqueFolderName);
                Directory.Move(worldSourceDir, finalPath);

                return uniqueFolderName;
            }
            finally
            {
                if (Directory.Exists(tempExtractPath))
                {
                    try { Directory.Delete(tempExtractPath, recursive: true); }
                    catch (Exception ex) { Debug.WriteLine($"[ImportSave] Failed to cleanup temp directory '{tempExtractPath}': {ex.Message}"); }
                }
            }
        }, cancellationToken);
    }

    private string GetSavesDirectory(MinecraftInstance instance)
    {
        var savesDir = Path.Combine(GetInstanceRootPath(instance), "saves");
        CreateDir(savesDir);
        return savesDir;
    }

    private async Task CopyFileToInstanceFolderAsync(
        MinecraftInstance instance,
        string targetFolderName,
        string sourceFilePath,
        CancellationToken cancellationToken = default)
    {
        var targetDir = Path.Combine(GetInstanceRootPath(instance), targetFolderName);
        CreateDir(targetDir);

        var targetFile = Path.Combine(targetDir, Path.GetFileName(sourceFilePath));

        await Task.Run(async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            await using var sourceStream = new FileStream(
                sourceFilePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 81920,
                useAsync: true);
            await using var destStream = new FileStream(
                targetFile,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true);
            await sourceStream.CopyToAsync(destStream, cancellationToken);
        }, cancellationToken);
    }

    // --- ЭТАП 1: ИНИЦИАЛИЗАЦИЯ (UI) ---
    public async Task InitializeOnCreation(MinecraftInstance instance)
    {
        var instancePath = Path.Combine(_instancesBasePath, instance.Id);

        switch (instance.IsolationType)
        {
            case IsolationType.Partial:
                await PreparePartial(instancePath); 
                break;

            case IsolationType.Full:
                if (!Directory.Exists(instancePath)) Directory.CreateDirectory(instancePath);
                break;

            case IsolationType.Global:
                break;
        }
    }
    
    public string PrepareForLaunch(MinecraftInstance instance)
    {
        var instancePath = Path.Combine(_instancesBasePath, instance.Id);

        switch (instance.IsolationType)
        {
            case IsolationType.Global:
                return GetExternalMinecraftPath(); 

            case IsolationType.Partial:
                if (!Directory.Exists(instancePath))
                {
                    throw new DirectoryNotFoundException("Instance folder not found. Please recreate the installation.");
                }
                return instancePath;

            case IsolationType.Full:
                if (!IsFullInstanceReady(instancePath))
                {
                    PrepareFullLazy(instancePath);
                }
                return instancePath;

            default:
                return GetExternalMinecraftPath();
        }
    }

    public void DeleteInstance(MinecraftInstance instance)
    {
        if (instance.IsolationType == IsolationType.Global) return;
        if (string.IsNullOrWhiteSpace(instance.Id)) return;

        var instancePath = Path.Combine(_instancesBasePath, instance.Id);
        if (Directory.Exists(instancePath))
        {
            try { Directory.Delete(instancePath, true); }
            catch (Exception ex) { Debug.WriteLine($"Error deleting instance: {ex.Message}"); }
        }
    }

    private async Task PreparePartial(string instancePath)
    {
        var sourcePath = GetExternalMinecraftPath();

        CreateDir(instancePath);
        CreateDir(Path.Combine(instancePath, "mods")); 

        CreateDir(sourcePath);
        
        var whitelistFolders = new[] { "config", "resourcepacks", "saves", "schematics", "screenshots", "shaderpacks" };
        var whitelistFiles = new[] { "options.txt", "optionsof.txt" };

        foreach (var folder in whitelistFolders)
        {
            CreateDir(Path.Combine(sourcePath, folder));
        }

        foreach (var file in whitelistFiles)
        {
            var filePath = Path.Combine(sourcePath, file);
            if (!File.Exists(filePath))
            {
                await File.WriteAllTextAsync(filePath, ""); 
            }
        }

        var inclusionList = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in whitelistFolders) inclusionList.Add(item);
        foreach (var item in whitelistFiles) inclusionList.Add(item);

        try 
        {
            await Task.Run(() => 
            {
                _symlinkService.CreateSymlinksElevated(sourcePath, instancePath, inclusionList);
            });
        }
        catch (Exception ex)
        {
            if (Directory.Exists(instancePath)) Directory.Delete(instancePath, true);
            throw new Exception("Administrator rights are required to create Partial Isolation links!", ex);
        }
    }

    private bool IsFullInstanceReady(string instancePath)
    {
        return File.Exists(Path.Combine(instancePath, "options.txt"));
    }

    private void PrepareFullLazy(string instancePath)
    {
        CreateDir(instancePath);
        string[] basicFolders = ["mods", "config", "saves", "screenshots", "resourcepacks"];
        foreach (var folder in basicFolders) CreateDir(Path.Combine(instancePath, folder));
    }

    private void CreateDir(string path)
    {
        if (!Directory.Exists(path)) Directory.CreateDirectory(path);
    }

    public string GetRootMinecraftFolderPath()
    {
        var path = GetExternalMinecraftPath();
        CreateDir(path);
        return path;
    }

    public string GetInstanceFolderPath(MinecraftInstance instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        var path = GetInstanceRootPath(instance);
        CreateDir(path);
        return path;
    }

    public string GetInstanceModsFolderPath(MinecraftInstance instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        var modsPath = Path.Combine(GetInstanceRootPath(instance), "mods");
        CreateDir(modsPath);
        return modsPath;
    }
}
