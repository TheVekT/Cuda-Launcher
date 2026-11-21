using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Launcher.UI.WPF.Helpers.Enums;
using Launcher.UI.WPF.ViewModels.Instances.Items;

namespace Launcher.UI.WPF.Helpers;

public static class VisibilityHelper
{
    public static readonly DependencyProperty IsVisibleProperty =
        DependencyProperty.RegisterAttached(
            "IsVisible", 
            typeof(bool), 
            typeof(VisibilityHelper), 
            new PropertyMetadata(false));

    public static bool GetIsVisible(DependencyObject obj) => (bool)obj.GetValue(IsVisibleProperty);
    public static void SetIsVisible(DependencyObject obj, bool value) => obj.SetValue(IsVisibleProperty, value);
}




public static class ButtonHelper
{
    public static readonly DependencyProperty IsLoadingProperty =
        DependencyProperty.RegisterAttached(
            "IsLoading", 
            typeof(bool), 
            typeof(ButtonHelper), 
            new PropertyMetadata(false));

    public static bool GetIsLoading(DependencyObject obj) => (bool)obj.GetValue(IsLoadingProperty);
    public static void SetIsLoading(DependencyObject obj, bool value) => obj.SetValue(IsLoadingProperty, value);
    
    public static readonly DependencyProperty BalanceTextProperty =
        DependencyProperty.RegisterAttached(
            "BalanceText",
            typeof(bool),
            typeof(ButtonHelper),
            new PropertyMetadata(false));

    [AttachedPropertyBrowsableForType(typeof(Button))]
    public static bool GetBalanceText(DependencyObject obj)
    {
        return (bool)obj.GetValue(BalanceTextProperty);
    }

    public static void SetBalanceText(DependencyObject obj, bool value)
    {
        obj.SetValue(BalanceTextProperty, value);
    }
    
    
    
    public static readonly DependencyProperty IconSizeProperty =
        DependencyProperty.RegisterAttached(
            "IconSize", 
            typeof(double), 
            typeof(ButtonHelper), 
            new PropertyMetadata(16.0));

    public static void SetIconSize(DependencyObject element, double value)
    {
        element.SetValue(IconSizeProperty, value);
    }

    public static double GetIconSize(DependencyObject element)
    {
        return (double)element.GetValue(IconSizeProperty);
    }
    
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.RegisterAttached(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(ButtonHelper),
            new PropertyMetadata(new CornerRadius(4)));

    public static CornerRadius GetCornerRadius(DependencyObject obj)
    {
        return (CornerRadius)obj.GetValue(CornerRadiusProperty);
    }

    public static void SetCornerRadius(DependencyObject obj, CornerRadius value)
    {
        obj.SetValue(CornerRadiusProperty, value);
    }
}
public class ComboBoxHelper
{
    public static readonly DependencyProperty PopupPlacementProperty =
        DependencyProperty.RegisterAttached(
            "PopupPlacement",
            typeof(PlacementMode),
            typeof(ComboBoxHelper),
            new PropertyMetadata(PlacementMode.Bottom));

    public static void SetPopupPlacement(DependencyObject element, PlacementMode value)
    {
        element.SetValue(PopupPlacementProperty, value);
    }

    public static PlacementMode GetPopupPlacement(DependencyObject element)
    {
        return (PlacementMode)element.GetValue(PopupPlacementProperty);
    }
}

public class ScaleHelper
{
    public static readonly DependencyProperty ScaleFactorProperty =
        DependencyProperty.RegisterAttached(
            "ScaleFactor",
            typeof(double),
            typeof(ScaleHelper),
            new PropertyMetadata(1.0));

    public static void SetScaleFactor(DependencyObject element, double value)
    {
        element.SetValue(ScaleFactorProperty, value);
    }

    public static double GetScaleFactor(DependencyObject element)
    {
        return (double)element.GetValue(ScaleFactorProperty);
    }
}

public class ScrollViewerHelper
{
    public static readonly DependencyProperty EnableHorizontalScrollingProperty =
        DependencyProperty.RegisterAttached(
            "EnableHorizontalScrolling",
            typeof(bool),
            typeof(ScrollViewerHelper),
            new PropertyMetadata(false, OnEnableHorizontalScrollingChanged));

    public static void SetEnableHorizontalScrolling(DependencyObject element, bool value) 
        => element.SetValue(EnableHorizontalScrollingProperty, value);

    public static bool GetEnableHorizontalScrolling(DependencyObject element) 
        => (bool)element.GetValue(EnableHorizontalScrollingProperty);

    private static void OnEnableHorizontalScrollingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ScrollViewer scrollViewer)
        {
            scrollViewer.PreviewMouseWheel -= ScrollViewer_PreviewMouseWheel;
            
            if ((bool)e.NewValue)
            {
                scrollViewer.PreviewMouseWheel += ScrollViewer_PreviewMouseWheel;
            }
        }
    }
    
    private static void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is ScrollViewer scrollViewer)
        {
            if (e.Delta > 0)
                scrollViewer.LineLeft(); 
            else
                scrollViewer.LineRight();
            
            e.Handled = true;
        }
    }
}

public class VersionElementHelper
{
    public static readonly DependencyProperty DeleteCommandProperty =
        DependencyProperty.RegisterAttached("DeleteCommand", typeof(ICommand), typeof(VersionElementHelper), new PropertyMetadata(null));

    public static void SetDeleteCommand(DependencyObject element, ICommand value) => element.SetValue(DeleteCommandProperty, value);
    public static ICommand GetDeleteCommand(DependencyObject element) => (ICommand)element.GetValue(DeleteCommandProperty);
    
    public static readonly DependencyProperty OpenSettingsCommandProperty =
        DependencyProperty.RegisterAttached("OpenSettingsCommand", typeof(ICommand), typeof(VersionElementHelper), new PropertyMetadata(null));

    public static void SetOpenSettingsCommand(DependencyObject element, ICommand value) => element.SetValue(OpenSettingsCommandProperty, value);
    public static ICommand GetOpenSettingsCommand(DependencyObject element) => (ICommand)element.GetValue(OpenSettingsCommandProperty);

    
    public static readonly DependencyProperty InstanceProperty =
        DependencyProperty.RegisterAttached("Instance", typeof(InstanceItemViewModel), typeof(VersionElementHelper), new PropertyMetadata(null));

    public static void SetInstance(DependencyObject element, InstanceItemViewModel value) => element.SetValue(InstanceProperty, value);
    public static InstanceItemViewModel GetInstance(DependencyObject element) => (InstanceItemViewModel)element.GetValue(InstanceProperty);
    
    public static readonly DependencyProperty IconProperty =
        DependencyProperty.RegisterAttached(
            "Icon",
            typeof(string),
            typeof(VersionElementHelper),
            new PropertyMetadata(null));

    public static string GetIcon(DependencyObject element)
    {
        return (string)element.GetValue(IconProperty);
    }

    public static void SetIcon(DependencyObject element, string value)
    {
        element.SetValue(IconProperty, value);
    }
    
    public static readonly DependencyProperty VersionNameProperty =
        DependencyProperty.RegisterAttached(
            "VersionName",
            typeof(string),
            typeof(VersionElementHelper),
            new PropertyMetadata(""));

    public static string GetVersionName(DependencyObject element)
    {
        return (string)element.GetValue(VersionNameProperty);
    }

    public static void SetVersionName(DependencyObject element, string value)
    {
        element.SetValue(VersionNameProperty, value);
    }
    
    public static readonly DependencyProperty ModLoaderProperty =
        DependencyProperty.RegisterAttached(
            "ModLoader",
            typeof(string),
            typeof(VersionElementHelper),
            new PropertyMetadata(""));

    public static string GetModLoader(DependencyObject element)
    {
        return (string)element.GetValue(ModLoaderProperty);
    }

    public static void SetModLoader(DependencyObject element, string value)
    {
        element.SetValue(ModLoaderProperty, value);
    }
    
    public static readonly DependencyProperty GameVersionProperty =
        DependencyProperty.RegisterAttached(
            "GameVersion",
            typeof(string),
            typeof(VersionElementHelper),
            new PropertyMetadata(""));

    public static string GetGameVersion(DependencyObject element)
    {
        return (string)element.GetValue(GameVersionProperty);
    }

    public static void SetGameVersion(DependencyObject element, string value)
    {
        element.SetValue(GameVersionProperty, value);
    }
    
    public static readonly DependencyProperty LastPlayedProperty =
        DependencyProperty.RegisterAttached(
            "LastPlayed",
            typeof(string),
            typeof(VersionElementHelper),
            new PropertyMetadata(""));

    public static string GetLastPlayed(DependencyObject element)
    {
        return (string)element.GetValue(LastPlayedProperty);
    }

    public static void SetLastPlayed(DependencyObject element, string value)
    {
        element.SetValue(LastPlayedProperty, value);
    }
}

public static class SkinCardHelper
{
    public static readonly DependencyProperty SkinNameProperty =
        DependencyProperty.RegisterAttached(
            "SkinName",
            typeof(string),
            typeof(SkinCardHelper),
            new PropertyMetadata("Unknown"));

    public static string GetSkinName(DependencyObject element) =>
        (string)element.GetValue(SkinNameProperty);

    public static void SetSkinName(DependencyObject element, string value) =>
        element.SetValue(SkinNameProperty, value);
    
    public static readonly DependencyProperty SkinModelProperty =
        DependencyProperty.RegisterAttached(
            "SkinModel",
            typeof(string),
            typeof(SkinCardHelper),
            new PropertyMetadata("Classic"));

    public static string GetSkinModel(DependencyObject element) =>
        (string)element.GetValue(SkinModelProperty);

    public static void SetSkinModel(DependencyObject element, string value) =>
        element.SetValue(SkinModelProperty, value);
    
    public static readonly DependencyProperty SkinPreviewProperty =
        DependencyProperty.RegisterAttached(
            "SkinPreview",
            typeof(ImageSource),
            typeof(SkinCardHelper),
            new PropertyMetadata(default(ImageSource)));

    public static ImageSource GetSkinPreview(DependencyObject element) =>
        (ImageSource)element.GetValue(SkinPreviewProperty);

    public static void SetSkinPreview(DependencyObject element, ImageSource value) =>
        element.SetValue(SkinPreviewProperty, value);
}

public static class AccountCardHelper
{
    public static readonly DependencyProperty AccountNameProperty =
        DependencyProperty.RegisterAttached(
            "AccountName",
            typeof(string),
            typeof(AccountCardHelper),
            new PropertyMetadata("Unknown"));

    public static string GetAccountName(DependencyObject element) =>
        (string)element.GetValue(AccountNameProperty);

    public static void SetAccountName(DependencyObject element, string value) =>
        element.SetValue(AccountNameProperty, value);
    
    public static readonly DependencyProperty AccountTypeProperty =
        DependencyProperty.RegisterAttached(
            "AccountType",
            typeof(AccountType),
            typeof(AccountCardHelper),
            new PropertyMetadata(AccountType.Microsoft));

    public static AccountType GetAccountType(DependencyObject element) =>
        (AccountType)element.GetValue(AccountTypeProperty);

    public static void SetAccountType(DependencyObject element, AccountType value) =>
        element.SetValue(AccountTypeProperty, value);
    
    public static readonly DependencyProperty UseCommandProperty =
        DependencyProperty.RegisterAttached("UseCommand", typeof(ICommand), typeof(AccountCardHelper), new PropertyMetadata(null));

    public static void SetUseCommand(DependencyObject element, ICommand value) => element.SetValue(UseCommandProperty, value);
    public static ICommand GetUseCommand(DependencyObject element) => (ICommand)element.GetValue(UseCommandProperty);
    
    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.RegisterAttached("CommandParameter", typeof(object), typeof(AccountCardHelper), new PropertyMetadata(null));

    public static void SetCommandParameter(DependencyObject element, object value) => element.SetValue(CommandParameterProperty, value);
    public static object GetCommandParameter(DependencyObject element) => element.GetValue(CommandParameterProperty);
    
    public static readonly DependencyProperty DeleteAccountCommandProperty =
        DependencyProperty.RegisterAttached("DeleteAccountCommand", typeof(ICommand), typeof(AccountCardHelper), new PropertyMetadata(null));
    
    public static ICommand GetDeleteAccountCommand(DependencyObject obj) => (ICommand)obj.GetValue(DeleteAccountCommandProperty);
    public static void SetDeleteAccountCommand(DependencyObject obj, ICommand value) => obj.SetValue(DeleteAccountCommandProperty, value);
    
    public static readonly DependencyProperty RenameAccountCommandProperty =
        DependencyProperty.RegisterAttached("RenameAccountCommand", typeof(ICommand), typeof(AccountCardHelper), new PropertyMetadata(null));
    
    public static ICommand GetRenameAccountCommand(DependencyObject obj) => (ICommand)obj.GetValue(RenameAccountCommandProperty);
    public static void SetRenameAccountCommand(DependencyObject obj, ICommand value) => obj.SetValue(RenameAccountCommandProperty, value);
    
    public static readonly DependencyProperty MenuContextProperty =
        DependencyProperty.RegisterAttached("MenuContext", typeof(object), typeof(AccountCardHelper), new PropertyMetadata(null));

    public static object GetMenuContext(DependencyObject obj) => obj.GetValue(MenuContextProperty);
    public static void SetMenuContext(DependencyObject obj, object value) => obj.SetValue(MenuContextProperty, value);
}

public static class RadioButtonHelper
{
    public static readonly DependencyProperty RecommendedBadgeTextProperty =
        DependencyProperty.RegisterAttached(
            "RecommendedBadgeText",
            typeof(string), 
            typeof(RadioButtonHelper), 
            new PropertyMetadata(null));

    [AttachedPropertyBrowsableForType(typeof(RadioButton))]
    public static string GetRecommendedBadgeText(DependencyObject obj)
    {
        return (string)obj.GetValue(RecommendedBadgeTextProperty);
    }

    public static void SetRecommendedBadgeText(DependencyObject obj, string value)
    {
        obj.SetValue(RecommendedBadgeTextProperty, value);
    }
}
public static class ConfirmViewHelper
{
    public static readonly DependencyProperty VisibleButtonsProperty =
        DependencyProperty.RegisterAttached(
            "VisibleButtons",
            typeof(ConfirmButtons),
            typeof(ConfirmViewHelper),
            new PropertyMetadata(ConfirmButtons.ConfirmAndCancel));
    
    public static ConfirmButtons GetVisibleButtons(DependencyObject obj)
    {
        return (ConfirmButtons)obj.GetValue(VisibleButtonsProperty);
    }
    
    public static void SetVisibleButtons(DependencyObject obj, ConfirmButtons value)
    {
        obj.SetValue(VisibleButtonsProperty, value);
    }
}

public static class TextBoxHelper
{
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.RegisterAttached(
            "Placeholder",
            typeof(string),
            typeof(TextBoxHelper),
            new PropertyMetadata(string.Empty));

    [AttachedPropertyBrowsableForType(typeof(TextBox))]
    public static string GetPlaceholder(DependencyObject obj)
    {
        return (string)obj.GetValue(PlaceholderProperty);
    }

    public static void SetPlaceholder(DependencyObject obj, string value)
    {
        obj.SetValue(PlaceholderProperty, value);
    }
}