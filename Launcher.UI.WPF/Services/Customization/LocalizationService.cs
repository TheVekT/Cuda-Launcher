using System.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Launcher.Desktop.Customization.Models;
using Launcher.Desktop.Localization.Abstractions;
using Launcher.Desktop.Localization.Models;
using Launcher.UI.WPF.Helpers.Localization;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Services.Customization.Abstractions;

namespace Launcher.UI.WPF.Services.Customization;

public class LocalizationService : ILocalizationService
{
    private const string DefaultLanguageCode = "en-US";

    private Dictionary<string, string> _translations = new();
    private readonly Dictionary<string, string> _fallbackTranslations;
    private readonly ILocalizationProvider _localizationProvider;

    public string CurrentLanguageCode { get; private set; } = DefaultLanguageCode;

    public LocalizationService(ILocalizationProvider localizationProvider)
    {
        _localizationProvider = localizationProvider;

        _fallbackTranslations = _localizationProvider.LoadTranslations(DefaultLanguageCode);
        LoadLanguage(DefaultLanguageCode);
    }

    public string this[string key]
    {
        get
        {
            if (_translations.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value))
                return value;

            if (_fallbackTranslations.TryGetValue(key, out var fallbackValue) && !string.IsNullOrEmpty(fallbackValue))
                return fallbackValue;

            return key;
        }
    }

    public string this[LocKey key] => this[key.ToKeyString()];

    public async Task<ImportResult> ImportLocalization(string filePath)
    {
        var result = await _localizationProvider.ImportLanguageAsync(filePath);
        if (result.IsSuccess)
            WeakReferenceMessenger.Default.Send(new LanguageImportedMessage());

        return result;
    }

    public List<LanguageModel> GetAvailableLanguages()
    {
        return _localizationProvider.GetAvailableLanguages();
    }

    public string GetCodeByName(string name)
    {
        return _localizationProvider.GetCodeByName(name);
    }

    public void LoadLanguage(string langCode)
    {
        _translations = _localizationProvider.LoadTranslations(langCode);
        CurrentLanguageCode = langCode;
        OnPropertyChanged("Item[]");
        OnPropertyChanged(nameof(CurrentLanguageCode));
        WeakReferenceMessenger.Default.Send(new LanguageChangedMessage(langCode));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
