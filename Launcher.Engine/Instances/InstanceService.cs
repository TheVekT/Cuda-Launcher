using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Launcher.Engine.Config.Abstractions;
using Launcher.Engine.Instances.Abstractions;
using Launcher.Engine.Instances.Models;

namespace Launcher.Engine.Instances;

public class InstanceService : IInstanceService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _instancesFolderPath;
    private readonly string _jsonFilePath;
    private readonly string _backupFilePath;
    private readonly SemaphoreSlim _ioLock = new(1, 1);

    public InstanceService(ILauncherPathsService pathsService)
    {
        ArgumentNullException.ThrowIfNull(pathsService);

        _instancesFolderPath = pathsService.InstancesDirectory;
        _jsonFilePath = Path.Combine(_instancesFolderPath, "instances.json");
        _backupFilePath = Path.Combine(_instancesFolderPath, "instances.json.bak");
    }

    public void SaveInstances(IEnumerable<MinecraftInstance> instances)
    {
        ArgumentNullException.ThrowIfNull(instances);

        _ioLock.Wait();
        try
        {
            SaveInstancesCore(instances);
        }
        finally
        {
            _ioLock.Release();
        }
    }

    public List<MinecraftInstance> LoadInstances()
    {
        _ioLock.Wait();
        try
        {
            return LoadInstancesCore();
        }
        finally
        {
            _ioLock.Release();
        }
    }

    public void DeleteInstance(string instanceId)
    {
        if (string.IsNullOrEmpty(instanceId))
            return;

        _ioLock.Wait();
        try
        {
            var currentInstances = LoadInstancesCore();
            var instanceToRemove = currentInstances.FirstOrDefault(x => x.Id == instanceId);

            if (instanceToRemove == null)
                return;

            currentInstances.Remove(instanceToRemove);
            SaveInstancesCore(currentInstances);
        }
        finally
        {
            _ioLock.Release();
        }
    }

    private void SaveInstancesCore(IEnumerable<MinecraftInstance> instances)
    {
        if (!Directory.Exists(_instancesFolderPath))
        {
            Directory.CreateDirectory(_instancesFolderPath);
        }

        var json = JsonSerializer.Serialize(instances, SerializerOptions);
        var tempFilePath = $"{_jsonFilePath}.tmp";

        try
        {
            using (var fs = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            using (var writer = new StreamWriter(fs, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
            {
                writer.Write(json);
                writer.Flush();
                fs.Flush(flushToDisk: true);
            }

            if (File.Exists(_jsonFilePath) && new FileInfo(_jsonFilePath).Length > 0)
            {
                try
                {
                    File.Copy(_jsonFilePath, _backupFilePath, overwrite: true);
                }
                catch (Exception backupEx)
                {
                    Debug.WriteLine($"[InstanceService] Failed to update backup file: {backupEx.Message}");
                }
            }

            File.Move(tempFilePath, _jsonFilePath, overwrite: true);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[InstanceService] Error saving instances: {ex.Message}");
            if (File.Exists(tempFilePath))
            {
                try { File.Delete(tempFilePath); }
                catch { /* Best-effort temp file cleanup. */ }
            }
            throw;
        }
    }

    private List<MinecraftInstance> LoadInstancesCore()
    {
        if (!File.Exists(_jsonFilePath))
        {
            if (File.Exists(_backupFilePath) && new FileInfo(_backupFilePath).Length > 0)
            {
                return DeserializeFromFile(_backupFilePath);
            }

            return [];
        }

        var fileInfo = new FileInfo(_jsonFilePath);
        if (fileInfo.Length == 0)
        {
            if (File.Exists(_backupFilePath) && new FileInfo(_backupFilePath).Length > 0)
            {
                return DeserializeFromFile(_backupFilePath);
            }

            return [];
        }

        try
        {
            return DeserializeFromFile(_jsonFilePath);
        }
        catch (JsonException ex)
        {
            BackupCorruptedFile();

            if (File.Exists(_backupFilePath) && new FileInfo(_backupFilePath).Length > 0)
            {
                try
                {
                    return DeserializeFromFile(_backupFilePath);
                }
                catch (Exception backupEx)
                {
                    Debug.WriteLine($"[InstanceService] Backup deserialization also failed: {backupEx.Message}");
                }
            }

            throw new InvalidDataException($"Failed to parse instances configuration at '{_jsonFilePath}'. A backup of the corrupted file was created.", ex);
        }
    }

    private static List<MinecraftInstance> DeserializeFromFile(string filePath)
    {
        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var instances = JsonSerializer.Deserialize<List<MinecraftInstance>>(fs);
        return instances ?? [];
    }

    private void BackupCorruptedFile()
    {
        try
        {
            var corruptedBackupPath = Path.Combine(
                _instancesFolderPath,
                $"instances.json.corrupted_{DateTime.UtcNow:yyyyMMdd_HHmmss}.bak");
            File.Copy(_jsonFilePath, corruptedBackupPath, overwrite: true);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[InstanceService] Failed to create corrupted instances backup: {ex.Message}");
        }
    }
}
