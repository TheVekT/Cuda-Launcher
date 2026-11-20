using Launcher.Desktop.Localization.Models;

namespace Launcher.Desktop.Localization.Abstractions;

public interface ILocalizationProvider
{
    List<LanguageModel> GetAvailableLanguages();
    
    string GetCodeByName(string name);
    
    Dictionary<string, string> LoadTranslations(string langCode);
    
    Task ImportLanguageAsync(string filePath);
}
