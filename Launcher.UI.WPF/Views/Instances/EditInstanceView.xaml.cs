using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Launcher.UI.WPF.ViewModels.Instances;

namespace Launcher.UI.WPF.Views.Instances;

public partial class EditInstanceView : UserControl
{
    private EditInstanceViewModel? _subscribedVm;

    public EditInstanceView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Unloaded += OnUnloaded;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        DetachVm();

        if (e.NewValue is EditInstanceViewModel vm)
        {
            _subscribedVm = vm;
            vm.PropertyChanged += OnViewModelPropertyChanged;
            if (vm.IsViewReady)
            {
                EnsureTabLoaded(GeneralTabHost, "GeneralTabTemplate");
            }
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_subscribedVm is { IsViewReady: true } && e.PropertyName == nameof(EditInstanceViewModel.IsViewReady))
        {
            EnsureTabLoaded(GeneralTabHost, "GeneralTabTemplate");
        }
    }

    private void OnAdvancedTabChecked(object sender, RoutedEventArgs e)
    {
        EnsureTabLoaded(AdvancedTabHost, "AdvancedTabTemplate");
    }

    private void EnsureTabLoaded(Border host, string templateKey)
    {
        if (host.Child == null && Resources[templateKey] is DataTemplate template)
        {
            host.Child = template.LoadContent() as UIElement;
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => DetachVm();

    private void DetachVm()
    {
        if (_subscribedVm != null)
        {
            _subscribedVm.PropertyChanged -= OnViewModelPropertyChanged;
            _subscribedVm = null;
        }
    }
}
