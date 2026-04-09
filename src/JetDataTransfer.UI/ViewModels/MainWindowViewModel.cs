using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Wpf.Ui.Controls;

namespace JetDataTransfer.UI.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    [ObservableProperty] private string _title = "JetDataTransfer";
    [ObservableProperty] private bool _isPaneOpen = true;

    public List<object> NavigationItems { get; } = new()
    {
        new NavigationViewItem("Dashboard",   SymbolRegular.Home24,         typeof(Views.Pages.DashboardPage)),
        new NavigationViewItem("Connections", SymbolRegular.PlugConnected24, typeof(Views.Pages.ConnectionsPage)),
        new NavigationViewItem("New Transfer",SymbolRegular.ArrowForward24,  typeof(Views.Pages.NewTransferWizardPage)),
        new NavigationViewItem("Jobs",        SymbolRegular.Timer24,         typeof(Views.Pages.JobsPage)),
        new NavigationViewItem("History",     SymbolRegular.History24,       typeof(Views.Pages.HistoryPage)),
    };

    public List<object> FooterItems { get; } = new()
    {
        new NavigationViewItem("Settings", SymbolRegular.Settings24, typeof(Views.Pages.SettingsPage)),
    };
}
