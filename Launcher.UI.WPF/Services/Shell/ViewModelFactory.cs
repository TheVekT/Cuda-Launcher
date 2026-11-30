using Launcher.Engine.Instances.Models;
using Launcher.UI.WPF.Helpers.Enums;
using Launcher.UI.WPF.Services.Shell.Abstractions;
using Launcher.UI.WPF.ViewModels.Common;
using Launcher.UI.WPF.ViewModels.Game;
using Launcher.UI.WPF.ViewModels.Game.Items;
using Launcher.UI.WPF.ViewModels.Instances;
using Microsoft.Extensions.DependencyInjection;

namespace Launcher.UI.WPF.Services.Shell;

public sealed class ViewModelFactory(IServiceProvider serviceProvider) : IViewModelFactory
{
    public TViewModel Create<TViewModel>() where TViewModel : class =>
        serviceProvider.GetRequiredService<TViewModel>();

    public AddInstanceViewModel CreateAddInstance() =>
        ActivatorUtilities.CreateInstance<AddInstanceViewModel>(serviceProvider);

    public EditInstanceViewModel CreateEditInstance(MinecraftInstance instance) =>
        ActivatorUtilities.CreateInstance<EditInstanceViewModel>(serviceProvider, instance);

    public SkinEditorViewModel CreateSkinEditor(CharacterItemViewModel? editingSkin = null) =>
        editingSkin is null
            ? ActivatorUtilities.CreateInstance<SkinEditorViewModel>(serviceProvider)
            : ActivatorUtilities.CreateInstance<SkinEditorViewModel>(serviceProvider, editingSkin);

    public CrashViewModel CreateCrash(int exitCode, string stackTrace, string? crashReportFilePath) =>
        crashReportFilePath is null
            ? ActivatorUtilities.CreateInstance<CrashViewModel>(serviceProvider, exitCode, stackTrace)
            : ActivatorUtilities.CreateInstance<CrashViewModel>(serviceProvider, exitCode, stackTrace, crashReportFilePath);

    public ProgressViewModel CreateProgress(Action onHide, Action? onCancel = null) =>
        onCancel is null
            ? ActivatorUtilities.CreateInstance<ProgressViewModel>(serviceProvider, onHide)
            : ActivatorUtilities.CreateInstance<ProgressViewModel>(serviceProvider, onHide, onCancel);

    public ConfirmViewModel CreateConfirm(string title, string message, ConfirmButtons buttons = ConfirmButtons.Confirm) =>
        ActivatorUtilities.CreateInstance<ConfirmViewModel>(serviceProvider, title, message, buttons);
}
