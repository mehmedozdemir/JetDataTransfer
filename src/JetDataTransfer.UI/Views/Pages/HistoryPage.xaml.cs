using JetDataTransfer.UI.ViewModels;
using System.Windows.Controls;

namespace JetDataTransfer.UI.Views.Pages;

public partial class HistoryPage : UserControl
{
    private readonly HistoryViewModel _vm;

    public HistoryPage(HistoryViewModel vm)
    {
        _vm = vm;
        InitializeComponent();
        DataContext = vm;
        Loaded += async (_, _) => await _vm.LoadAsync();
    }
}



