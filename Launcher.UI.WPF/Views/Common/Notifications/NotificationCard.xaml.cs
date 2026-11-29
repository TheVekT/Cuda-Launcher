using System.Windows;
using CommunityToolkit.Mvvm.Messaging;
using Launcher.UI.WPF.Helpers.Enums;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Models.Shell;

namespace Launcher.UI.WPF.Views.Common.Notifications;

public partial class NotificationCard
{
    public static readonly DependencyProperty NotificationTypeProperty =
        DependencyProperty.Register(
            nameof(NotificationType),
            typeof(NotificationType),
            typeof(NotificationCard),
            new PropertyMetadata(NotificationType.Info));

    public NotificationType NotificationType
    {
        get => (NotificationType)GetValue(NotificationTypeProperty);
        set => SetValue(NotificationTypeProperty, value);
    }

    public NotificationCard()
    {
        InitializeComponent();
    }

    private void FadeOut_Completed(object? sender, EventArgs e)
    {
        CloseNotification();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        CloseNotification();
    }

    private void CloseNotification()
    {
        if (DataContext is NotificationMessage message)
            WeakReferenceMessenger.Default.Send(new CloseNotificationMessage(message.Id));
    }
}
