using JetDataTransfer.UI.ViewModels;
using System.Windows.Controls;

namespace JetDataTransfer.UI.Views.Pages;

public partial class ConnectionsPage : UserControl
{
    private readonly ConnectionsViewModel _vm;

    public ConnectionsPage(ConnectionsViewModel vm)
    {
        _vm = vm;
        InitializeComponent();
        DataContext = vm;
        Loaded += async (_, _) => await _vm.LoadAsync();
    }
}



