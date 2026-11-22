using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.Messaging;
using Launcher.Engine.Instances.Abstractions;
using Launcher.Engine.Instances.Models;
using Launcher.Desktop.Files.Abstractions;
using Launcher.Desktop.Files.Models;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Services.Customization.Abstractions;
using Launcher.UI.WPF.Services.Shell.Abstractions;

namespace Launcher.UI.WPF.Services.Shell;

public class ImportOrchestratorService(
    IFileTypeDetector fileTypeDetector,
    IInstanceFileSystemService instanceFileSystemService,
    IThemeService themeService,
    ILocalizationService localizationService)
    : IImportOrchestratorService
{
    public async Task<int> ProcessDroppedFilesAsync(string[] files, MinecraftInstance? currentInstance, IProgress<(double Percent, string FileName)> progress, CancellationToken token)
    {
        int totalFiles = files.Length;
        int processedFiles = 0;
        int successCount = 0;

        bool themesChanged = false;
        bool iconPacksChanged = false;
        bool langsChanged = false;

        foreach (var file in files)
        {
            token.ThrowIfCancellationRequested();

            string fileName = Path.GetFileName(file);
            fileName = fileName.Length > 32 ? fileName.Remove(32) : fileName;
            
            double currentPercent = ((double)processedFiles / totalFiles) * 100;
            progress?.Report((currentPercent, fileName));

            try
            {
                var fileType = await fileTypeDetector.ParseFileAsync(file);
                
                switch (fileType)
                {
                    case ParsedFileType.MinecraftMod:
                        if (currentInstance == null) throw new InvalidOperationException("Select an instance to install the mod.");
                        await instanceFileSystemService.ImportModAsync(currentInstance, file, token);
                        break;
                    case ParsedFileType.MinecraftResourcepack:
                        if (currentInstance == null) throw new InvalidOperationException("Select an instance to install the resource pack.");
                        await instanceFileSystemService.ImportResourcePackAsync(currentInstance, file, token);
                        break;
                    case ParsedFileType.MinecraftShaderpack:
                        if (currentInstance == null) throw new InvalidOperationException("Select an instance to install the shader pack.");
                        await instanceFileSystemService.ImportShaderPackAsync(currentInstance, file, token);
                        break;
                    case ParsedFileType.MinecraftWorldSave:
                        if (currentInstance == null) throw new InvalidOperationException("Select an instance to import the world save.");
                        await instanceFileSystemService.ImportSaveAsync(currentInstance, file, token);
                        break;
                    case ParsedFileType.LauncherTheme:
                        if (!await themeService.ImportTheme(file)) continue;
                        themesChanged = true;
                        break;
                    case ParsedFileType.LauncherIconPack:
                        if (!await themeService.ImportIconPackAsync(file)) continue;
                        iconPacksChanged = true;
                        break;
                    case ParsedFileType.LauncherLocalization:
                        var langResult = await localizationService.ImportLocalization(file);
                        if (!langResult.IsSuccess)
                        {
                            continue;
                        }
                        langsChanged = true;
                        break;
                    case ParsedFileType.Unknown:
                        default:
                        Debug.WriteLine($"Unknown file type for '{file}'. Skipping.");
                        continue;
                }
                successCount++;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { Debug.WriteLine($"Error importing file '{file}': {ex}"); }
            finally
            {
                processedFiles++;
                double newPercent = ((double)processedFiles / totalFiles) * 100;
                
                progress?.Report((newPercent, fileName));
            }
        }
        
        if (themesChanged) WeakReferenceMessenger.Default.Send(new ThemeImportedMessage());
        if (iconPacksChanged) WeakReferenceMessenger.Default.Send(new IconPackImportedMessage());
        if (langsChanged) WeakReferenceMessenger.Default.Send(new LanguageImportedMessage());

        return successCount;
    }
}