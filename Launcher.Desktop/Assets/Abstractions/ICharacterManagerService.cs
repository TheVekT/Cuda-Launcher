using Launcher.Desktop.Assets.Models;

namespace Launcher.Desktop.Assets.Abstractions;

public interface ICharacterManagerService
{
    Task SaveCharactersAsync(IEnumerable<CharacterModel> characters);
    
    Task<List<CharacterModel>> LoadCharactersAsync();

    Task<string> ImportSkinFileAsync(string sourceFilePath);
    
    string GetFullSkinPath(string skinFileName);
}