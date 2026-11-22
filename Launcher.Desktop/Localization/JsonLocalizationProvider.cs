using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Launcher.Desktop.Customization.Models;
using Launcher.Desktop.Localization.Abstractions;
using Launcher.Desktop.Localization.Models;
using Launcher.Engine.Config.Abstractions;

namespace Launcher.Desktop.Localization;

public class JsonLocalizationProvider : ILocalizationProvider
{
    // ReSharper disable once PrivateFieldCanBeConvertedToLocalVariable
    private readonly ILauncherPathsService _pathsService;
    private readonly string _languagesRoot;
    private readonly string[] _builtInLanguageCodes = ["en-US"];

    public JsonLocalizationProvider(ILauncherPathsService pathsService)
    {
        _pathsService = pathsService;
        _languagesRoot = Path.Combine(_pathsService.AssetsDirectory, "Languages");

        if (!Directory.Exists(_languagesRoot))
        {
            Directory.CreateDirectory(_languagesRoot);
        }
    }

    public List<LanguageModel> GetAvailableLanguages()
    {
        var languages = new List<LanguageModel>();

        if (!Directory.Exists(_languagesRoot))
        {
            languages.Add(new LanguageModel("1.0.0", "English (US)", "en-US", "TheVekT"));
            return languages;
        }

        var files = Directory.GetFiles(_languagesRoot, "*.json");

        foreach (var file in files)
        {
            try
            {
                var json = File.ReadAllText(file, Encoding.UTF8);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var langData = JsonSerializer.Deserialize<LanguageFile>(json, options);

                if (langData?.Meta != null)
                {
                    langData.Meta.TryGetValue("Name", out var name);
                    langData.Meta.TryGetValue("Code", out var code);
                    langData.Meta.TryGetValue("Author", out var author);
                    langData.Meta.TryGetValue("Version", out var version);

                    if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(code))
                    {
                        languages.Add(new LanguageModel 
                        (
                            name : name, 
                            code : code,
                            author : author ?? string.Empty,
                            version : version ?? "1.0.0"
                        ));
                    }
                }
            }
            catch
            {
                Debug.WriteLine("Error occurred while processing language file: " + file);
            }
        }

        return languages
            .OrderByDescending(l => _builtInLanguageCodes.Contains(l.Code))
            .ThenBy(l => l.Name)
            .ToList();
    }

    public string GetCodeByName(string name)
    {
        if (!Directory.Exists(_languagesRoot)) return "en-US";

        var files = Directory.GetFiles(_languagesRoot, "*.json");

        foreach (var file in files)
        {
            try
            {
                var json = File.ReadAllText(file, Encoding.UTF8);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var langData = JsonSerializer.Deserialize<LanguageFile>(json, options);

                if (langData?.Meta != null)
                {
                    if (langData.Meta.TryGetValue("Name", out var metaName) && 
                        !string.IsNullOrEmpty(metaName))
                    {
                        if (string.Equals(metaName, name, StringComparison.OrdinalIgnoreCase))
                        {
                            if (langData.Meta.TryGetValue("Code", out var code) && !string.IsNullOrEmpty(code))
                            {
                                return code;
                            }
                        }
                    }
                }
            }
            catch
            {
                Debug.WriteLine("Error occurred while processing language file: " + file);
            }
        }

        return "en-US";
    }

    public Dictionary<string, string> LoadTranslations(string langCode)
    {
        string foundPath = Path.Combine(_languagesRoot, $"{langCode}.json");

        if (File.Exists(foundPath))
        {
            try
            {
                var json = File.ReadAllText(foundPath, Encoding.UTF8);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var langData = JsonSerializer.Deserialize<LanguageFile>(json, options);
                return langData?.Translations ?? new Dictionary<string, string>();
            }
            catch
            {
                return new Dictionary<string, string>();
            }
        }

        return new Dictionary<string, string>();
    }

    public Task<ImportResult> ImportLanguageAsync(string filePath)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            return Task.FromResult(ImportResult.Fail("Selected file does not exist."));

        if (!Path.GetExtension(filePath).Equals(".json", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(ImportResult.Fail("Localization file must be a .json file."));

        try
        {
            var json = File.ReadAllText(filePath, Encoding.UTF8);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var langData = JsonSerializer.Deserialize<LanguageFile>(json, options);

            if (langData?.Meta == null ||
                !langData.Meta.TryGetValue("Name", out var name) || string.IsNullOrWhiteSpace(name) ||
                !langData.Meta.TryGetValue("Code", out var code) || string.IsNullOrWhiteSpace(code))
            {
                return Task.FromResult(ImportResult.Fail("Localization file is missing required Meta.Name or Meta.Code fields."));
            }

            if (langData.Translations == null || langData.Translations.Count == 0)
            {
                return Task.FromResult(ImportResult.Fail("Localization file does not contain any translations."));
            }

            if (code.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || code.Contains("..", StringComparison.Ordinal))
            {
                return Task.FromResult(ImportResult.Fail("Localization Meta.Code contains invalid characters."));
            }

            if (!Directory.Exists(_languagesRoot))
                Directory.CreateDirectory(_languagesRoot);

            var destPath = Path.Combine(_languagesRoot, $"{code}.json");
            File.Copy(filePath, destPath, overwrite: true);

            return Task.FromResult(ImportResult.Success);
        }
        catch (JsonException ex)
        {
            return Task.FromResult(ImportResult.Fail($"Invalid JSON format: {ex.Message}"));
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Error occurred while importing language file: " + filePath);
            return Task.FromResult(ImportResult.Fail(ex.Message));
        }
    }
}
