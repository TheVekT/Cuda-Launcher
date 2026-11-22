using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Launcher.UI.WPF.ViewModels.Instances;

namespace Launcher.UI.WPF.Views.Instances;

public partial class AddInstanceView : UserControl
{
    private AddInstanceViewModel? _subscribedVm;

    public AddInstanceView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Unloaded += OnUnloaded;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        DetachVm();

        if (e.NewValue is AddInstanceViewModel vm)
        {
            _subscribedVm = vm;
            vm.PropertyChanged += OnViewModelPropertyChanged;
            SyncLazyPages(vm);
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_subscribedVm == null)
            return;

        if (e.PropertyName is nameof(AddInstanceViewModel.IsViewReady) or
            nameof(AddInstanceViewModel.CreatingPage1Visible) or
            nameof(AddInstanceViewModel.CreatingPage2Visible))
        {
            SyncLazyPages(_subscribedVm);
        }
    }

    private void SyncLazyPages(AddInstanceViewModel vm)
    {
        if (!vm.IsViewReady)
            return;

        if (Page1Host.Child == null && Resources["Page1Template"] is DataTemplate page1)
        {
            Page1Host.Child = page1.LoadContent() as UIElement;
        }

        if (vm.CreatingPage2Visible && Page2Host.Child == null && Resources["Page2Template"] is DataTemplate page2)
        {
            Page2Host.Child = page2.LoadContent() as UIElement;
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
