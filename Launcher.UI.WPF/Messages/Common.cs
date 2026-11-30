namespace Launcher.UI.WPF.Messages;

public record CloseOverlayMessage;
public record CloseNotificationMessage(Guid MessageId);
public record ThemeImportedMessage;
public record ThemeChangedMessage(string ThemeFileName);
public record IconPackImportedMessage;
public record IconPackChangedMessage(string IconPackPath);
public record LanguageImportedMessage;
public record LanguageChangedMessage(string LanguageCode);
public record OverlayBlinkMessage;
public record LauncherVisibilityMessage(bool IsVisible);
