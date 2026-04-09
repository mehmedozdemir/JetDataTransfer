using JetDataTransfer.UI.ViewModels;
using System.Windows.Controls;

namespace JetDataTransfer.UI.Views.Pages;

public partial class SettingsPage : UserControl
{
    public SettingsPage(SettingsViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
    }
}



