using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Services.Customization.Abstractions;

namespace Launcher.UI.WPF.Helpers.Localization;

/// <summary>
/// XAML-friendly localization proxy hosted in Application resources and attached to ILocalizationService at startup.
/// </summary>
public sealed class LocalizationProxy : ObservableObject, IRecipient<LanguageChangedMessage>
{
    private ILocalizationService? _localizationService;

    /// <summary>
    /// Safe fallback instance used in design-time or when Application resources are unavailable.
    /// </summary>
    public static LocalizationProxy DesignTimeFallback { get; } = new();

    public string CurrentLanguageCode => _localizationService?.CurrentLanguageCode ?? "en-US";

    public string this[string key] => _localizationService?[key] ?? $"[{key}]";

    public string this[LocKey key] => _localizationService?[key] ?? $"[{key.ToKeyString()}]";

    public void Attach(ILocalizationService localizationService)
    {
        _localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));

        if (!WeakReferenceMessenger.Default.IsRegistered<LanguageChangedMessage>(this))
        {
            WeakReferenceMessenger.Default.Register(this);
        }

        RefreshBindings();
    }

    public void Receive(LanguageChangedMessage message)
    {
        RefreshBindings();
    }

    private void RefreshBindings()
    {
        OnPropertyChanged("Item[]");
        OnPropertyChanged(nameof(CurrentLanguageCode));
    }
}
