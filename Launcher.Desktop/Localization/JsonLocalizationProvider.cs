using System.Diagnostics;
using System.Text;
using System.Text.Json;
using FluentResults;
using Launcher.Desktop.Localization.Abstractions;
using Launcher.Desktop.Localization.Models;
using Launcher.Engine.Config.Abstractions;

namespace Launcher.Desktop.Localization;

public class JsonLocalizationProvider : ILocalizationProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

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
            languages.Add(new LanguageModel(
                id: "thevekt.en-us",
                name: "English (US)",
                code: "en-US",
                version: "1.0.0",
                minLauncherVersion: "0.1.0",
                author: "TheVekT"));
            return languages;
        }

        var files = Directory.GetFiles(_languagesRoot, "*.json");

        foreach (var file in files)
        {
            try
            {
                var json = File.ReadAllText(file, Encoding.UTF8);
                var langData = JsonSerializer.Deserialize<LanguageFile>(json, JsonOptions);

                if (langData?.Meta != null)
                {
                    var id = langData.Meta.Id?.Trim();
                    var name = langData.Meta.Name?.Trim();
                    var code = langData.Meta.Code?.Trim();
                    var version = langData.Meta.Version?.Trim();
                    var minLauncherVersion = langData.Meta.MinLauncherVersion?.Trim();
                    var author = langData.Meta.Author?.Trim();

                    if (!string.IsNullOrEmpty(id) &&
                        !string.IsNullOrEmpty(name) &&
                        !string.IsNullOrEmpty(code) &&
                        !string.IsNullOrEmpty(version) &&
                        !string.IsNullOrEmpty(minLauncherVersion))
                    {
                        languages.Add(new LanguageModel(
                            id: id,
                            name: name,
                            code: code,
                            version: version,
                            minLauncherVersion: minLauncherVersion,
                            author: author ?? string.Empty));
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
                var langData = JsonSerializer.Deserialize<LanguageFile>(json, JsonOptions);

                if (langData?.Meta != null)
                {
                    var metaName = langData.Meta.Name?.Trim();
                    if (!string.IsNullOrEmpty(metaName) &&
                        string.Equals(metaName, name, StringComparison.OrdinalIgnoreCase))
                    {
                        var code = langData.Meta.Code?.Trim();
                        if (!string.IsNullOrEmpty(code))
                        {
                            return code;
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
                var langData = JsonSerializer.Deserialize<LanguageFile>(json, JsonOptions);
                return langData?.Translations ?? new Dictionary<string, string>();
            }
            catch
            {
                return new Dictionary<string, string>();
            }
        }

        return new Dictionary<string, string>();
    }

    public async Task<Result> ImportLanguageAsync(string filePath)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            return Result.Fail("Selected file does not exist.");

        if (!Path.GetExtension(filePath).Equals(".json", StringComparison.OrdinalIgnoreCase))
            return Result.Fail("Localization file must be a .json file.");

        try
        {
            var json = await File.ReadAllTextAsync(filePath, Encoding.UTF8).ConfigureAwait(false);
            var langData = JsonSerializer.Deserialize<LanguageFile>(json, JsonOptions);

            var id = langData?.Meta?.Id?.Trim();
            var name = langData?.Meta?.Name?.Trim();
            var code = langData?.Meta?.Code?.Trim();
            var version = langData?.Meta?.Version?.Trim();
            var minLauncherVersion = langData?.Meta?.MinLauncherVersion?.Trim();

            if (langData?.Meta == null ||
                string.IsNullOrWhiteSpace(id) ||
                string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(code) ||
                string.IsNullOrWhiteSpace(version) ||
                string.IsNullOrWhiteSpace(minLauncherVersion))
            {
                return Result.Fail("Localization file is missing required Meta fields (Id, Name, Code, Version, MinLauncherVersion).");
            }

            if (langData.Translations == null || langData.Translations.Count == 0)
            {
                return Result.Fail("Localization file does not contain any translations.");
            }

            if (code.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || code.Contains("..", StringComparison.Ordinal))
            {
                return Result.Fail("Localization Meta.Code contains invalid characters.");
            }

            if (!Directory.Exists(_languagesRoot))
                Directory.CreateDirectory(_languagesRoot);

            var destPath = Path.Combine(_languagesRoot, $"{code}.json");
            File.Copy(filePath, destPath, overwrite: true);

            return Result.Ok();
        }
        catch (JsonException ex)
        {
            return Result.Fail($"Invalid JSON format: {ex.Message}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Error occurred while importing language file: " + filePath);
            return Result.Fail(ex.Message);
        }
    }
}
