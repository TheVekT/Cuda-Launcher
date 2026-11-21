using System.ComponentModel;
using System.Reflection;
using System.Text.Json;
using Launcher.Desktop.Config.Abstractions;
using Launcher.Desktop.Config.Models;
using Launcher.Engine.Config.Abstractions;

namespace Launcher.Desktop.Config;

public class SettingsService : ISettingsService
{
    private readonly string _settingsFilePath;
    private readonly ILauncherPathsService _pathsService;

    private readonly object _storeLock = new();
    private readonly HashSet<INotifyPropertyChanged> _registeredStores = new();

    private readonly object _saveLock = new();
    private readonly SemaphoreSlim _fileSemaphore = new(1, 1);
    private CancellationTokenSource? _debounceCts;
    private volatile bool _hasPendingChanges;

    private readonly object _jsonCacheLock = new();
    private Dictionary<string, Dictionary<string, JsonElement>>? _cachedJsonData;

    public SettingsService(ILauncherPathsService pathsService)
    {
        _pathsService = pathsService;
        Directory.CreateDirectory(_pathsService.UserDataDirectory);
        _settingsFilePath = Path.Combine(_pathsService.UserDataDirectory, "settings.json");
        LoadRawJson();
    }

    private void LoadRawJson()
    {
        lock (_jsonCacheLock)
        {
            if (!File.Exists(_settingsFilePath))
            {
                _cachedJsonData = new Dictionary<string, Dictionary<string, JsonElement>>();
                return;
            }

            try
            {
                string json = File.ReadAllText(_settingsFilePath);
                _cachedJsonData = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, JsonElement>>>(json)
                                  ?? new Dictionary<string, Dictionary<string, JsonElement>>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SettingsService] Error reading global json: {ex.Message}");
                _cachedJsonData = new Dictionary<string, Dictionary<string, JsonElement>>();
            }
        }
    }

    public void Initialize(INotifyPropertyChanged store)
    {
        lock (_storeLock)
        {
            _registeredStores.Add(store);
        }

        InjectStoreData(store);
        store.PropertyChanged += OnStorePropertyChanged;
    }

    public T? GetPropertyValue<TStore, T>(string propertyName, T? defaultValue = default)
    {
        return GetPropertyValue<T>(typeof(TStore), propertyName, defaultValue);
    }

    public T? GetPropertyValue<T>(Type storeType, string propertyName, T? defaultValue = default)
    {
        return GetPropertyValue<T>(storeType.Name, propertyName, defaultValue);
    }

    public T? GetPropertyValue<T>(INotifyPropertyChanged store, string propertyName)
    {
        return GetPropertyValue<T>(store.GetType(), propertyName);
    }

    public T? GetPropertyValue<T>(string storeName, string propertyName, T? defaultValue = default)
    {
        INotifyPropertyChanged? registeredStore;
        lock (_storeLock)
        {
            registeredStore = _registeredStores.FirstOrDefault(s => s.GetType().Name == storeName);
        }

        if (registeredStore != null)
        {
            var prop = registeredStore.GetType().GetProperty(propertyName);
            if (prop != null && Attribute.IsDefined(prop, typeof(SettingPropertyAttribute)))
            {
                var val = prop.GetValue(registeredStore);
                if (val is T typedVal)
                {
                    return typedVal;
                }
            }
        }

        Dictionary<string, Dictionary<string, JsonElement>>? cachedData;
        lock (_jsonCacheLock)
        {
            if (_cachedJsonData == null)
            {
                LoadRawJson();
            }
            cachedData = _cachedJsonData;
        }

        if (cachedData != null &&
            cachedData.TryGetValue(storeName, out var storeData) &&
            storeData.TryGetValue(propertyName, out var jsonElement))
        {
            try
            {
                var deserialized = JsonSerializer.Deserialize(jsonElement.GetRawText(), typeof(T));
                if (deserialized is T typedDeserialized)
                {
                    return typedDeserialized;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SettingsService] Error deserializing {storeName}.{propertyName}: {ex.Message}");
            }
        }

        return defaultValue;
    }

    private void InjectStoreData(INotifyPropertyChanged store)
    {
        Dictionary<string, Dictionary<string, JsonElement>>? cachedData;
        lock (_jsonCacheLock)
        {
            if (_cachedJsonData == null) return;
            cachedData = _cachedJsonData;
        }

        string storeName = store.GetType().Name;

        if (!cachedData.TryGetValue(storeName, out var storeData)) return;

        try
        {
            var properties = store.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var prop in properties)
            {
                if (Attribute.IsDefined(prop, typeof(SettingPropertyAttribute)) && storeData.TryGetValue(prop.Name, out var jsonElement))
                {
                    object? value = JsonSerializer.Deserialize(jsonElement.GetRawText(), prop.PropertyType);
                    if (value != null)
                    {
                        prop.SetValue(store, value);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SettingsService] Error injecting in {storeName}: {ex.Message}");
        }
    }

    private void OnStorePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(e.PropertyName)) return;

        if (sender is INotifyPropertyChanged store)
        {
            var prop = store.GetType().GetProperty(e.PropertyName);
            if (prop != null && Attribute.IsDefined(prop, typeof(SettingPropertyAttribute)))
            {
                _hasPendingChanges = true;
                _ = TriggerSavesAsync();
            }
        }
    }

    private async Task TriggerSavesAsync()
    {
        CancellationToken token;
        lock (_saveLock)
        {
            _debounceCts?.Cancel();
            _debounceCts?.Dispose();
            _debounceCts = new CancellationTokenSource();
            token = _debounceCts.Token;
        }

        try
        {
            await Task.Delay(500, token);

            if (!token.IsCancellationRequested)
            {
                await PerformSaveAsync();
            }
        }
        catch (OperationCanceledException)
        {
            // Debounce cancellation is expected when subsequent changes supersede this save request
        }
    }

    public void Flush()
    {
        bool shouldSave;
        lock (_saveLock)
        {
            _debounceCts?.Cancel();
            _debounceCts?.Dispose();
            _debounceCts = null;
            shouldSave = _hasPendingChanges;
        }

        if (!shouldSave)
            return;

        _fileSemaphore.Wait();
        try
        {
            if (_hasPendingChanges)
            {
                SaveToDiskCore();
                _hasPendingChanges = false;
            }
        }
        finally
        {
            _fileSemaphore.Release();
        }
    }

    private async Task PerformSaveAsync()
    {
        await _fileSemaphore.WaitAsync();
        try
        {
            SaveToDiskCore();
            _hasPendingChanges = false;
        }
        finally
        {
            _fileSemaphore.Release();
        }
    }

    private void SaveToDiskCore()
    {
        string? tempFile = null;
        try
        {
            List<INotifyPropertyChanged> storesSnapshot;
            lock (_storeLock)
            {
                storesSnapshot = _registeredStores.ToList();
            }

            var masterDict = new Dictionary<string, Dictionary<string, object?>>();
            foreach (var store in storesSnapshot)
            {
                string storeName = store.GetType().Name;
                var storeSettings = new Dictionary<string, object?>();
                var properties = store.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);

                foreach (var prop in properties)
                {
                    if (Attribute.IsDefined(prop, typeof(SettingPropertyAttribute)))
                    {
                        storeSettings[prop.Name] = prop.GetValue(store);
                    }
                }

                if (storeSettings.Count > 0)
                {
                    masterDict[storeName] = storeSettings;
                }
            }

            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(masterDict, options);

            string directory = Path.GetDirectoryName(_settingsFilePath) ?? AppContext.BaseDirectory;
            Directory.CreateDirectory(directory);

            tempFile = Path.Combine(directory, "settings.json.tmp");
            File.WriteAllText(tempFile, json);
            File.Move(tempFile, _settingsFilePath, overwrite: true);
            tempFile = null;

            Console.WriteLine("[SettingsService] Global settings successfully saved!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SettingsService] Saving error: {ex.Message}");
        }
        finally
        {
            if (tempFile != null && File.Exists(tempFile))
            {
                try
                {
                    File.Delete(tempFile);
                }
                catch
                {
                    // Ignore cleanup failure of temporary file
                }
            }
        }
    }
}
