using System.ComponentModel;
using Launcher.Desktop.Customization.Models;
using Launcher.Desktop.Localization.Models;
using Launcher.UI.WPF.Helpers.Localization;

namespace Launcher.UI.WPF.Services.Customization.Abstractions;

public interface ILocalizationService : INotifyPropertyChanged
{
    string CurrentLanguageCode { get; }

    string this[string key] { get; }
    string this[LocKey key] { get; }

    List<LanguageModel> GetAvailableLanguages();

    string GetCodeByName(string name);

    void LoadLanguage(string langCode);

    Task<ImportResult> ImportLocalization(string filePath);
}
