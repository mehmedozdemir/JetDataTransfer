using JetDataTransfer.UI.ViewModels;
using System.Windows.Controls;

namespace JetDataTransfer.UI.Views.Pages;

public partial class NewTransferWizardPage : UserControl
{
    private readonly NewTransferWizardViewModel _vm;

    public NewTransferWizardPage(NewTransferWizardViewModel vm)
    {
        _vm = vm;
        InitializeComponent();
        DataContext = vm;
        Loaded += async (_, _) => await _vm.LoadAsync();
    }

    private async void TableMappingList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count > 0 && e.AddedItems[0] is TableSelectionItem item)
            await _vm.SelectTableForMappingAsync(item);
    }
}



