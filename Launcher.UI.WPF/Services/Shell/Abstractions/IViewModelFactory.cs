using Launcher.Engine.Instances.Models;
using Launcher.UI.WPF.Helpers.Enums;
using Launcher.UI.WPF.ViewModels.Common;
using Launcher.UI.WPF.ViewModels.Game;
using Launcher.UI.WPF.ViewModels.Game.Items;
using Launcher.UI.WPF.ViewModels.Instances;

namespace Launcher.UI.WPF.Services.Shell.Abstractions;

/// <summary>
/// Resolves and creates child and dialog ViewModels using the DI container.
/// </summary>
public interface IViewModelFactory
{
    TViewModel Create<TViewModel>() where TViewModel : class;

    AddInstanceViewModel CreateAddInstance();

    EditInstanceViewModel CreateEditInstance(MinecraftInstance instance);

    SkinEditorViewModel CreateSkinEditor(CharacterItemViewModel? editingSkin = null);

    CrashViewModel CreateCrash(int exitCode, string stackTrace, string? crashReportFilePath);

    ProgressViewModel CreateProgress(Action onHide, Action? onCancel = null);

    ConfirmViewModel CreateConfirm(string title, string message, ConfirmButtons buttons = ConfirmButtons.Confirm);
}
