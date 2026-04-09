using JetDataTransfer.UI.ViewModels;
using System.Windows.Controls;

namespace JetDataTransfer.UI.Views.Pages;

public partial class JobsPage : UserControl
{
    private readonly JobsViewModel _vm;

    public JobsPage(JobsViewModel vm)
    {
        _vm = vm;
        InitializeComponent();
        DataContext = vm;
        Loaded += async (_, _) => await _vm.LoadAsync();
    }
}



