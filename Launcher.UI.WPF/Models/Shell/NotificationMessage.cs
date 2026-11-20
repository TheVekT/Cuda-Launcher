using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Launcher.UI.WPF.Helpers.Enums;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Services.Customization.Abstractions;

namespace Launcher.UI.WPF.Models.Shell;

public class NotificationMessage : ObservableObject, IRecipient<LanguageChangedMessage>
{
    private readonly LocalizableText _rawTitle;
    private readonly LocalizableText _rawMessage;
    private readonly ILocalizationService _localizationService;

    public Guid Id { get; } = Guid.NewGuid();
    public NotificationType Type { get; init; }

    public string Title => _rawTitle.Resolve(_localizationService);
    public string Message => _rawMessage.Resolve(_localizationService);

    public NotificationMessage(
        LocalizableText title,
        LocalizableText message,
        NotificationType type,
        ILocalizationService localizationService)
    {
        _rawTitle = title;
        _rawMessage = message;
        Type = type;
        _localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));

        WeakReferenceMessenger.Default.Register(this);
    }

    public void Receive(LanguageChangedMessage message)
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Message));
    }
}
