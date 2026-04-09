using JetDataTransfer.UI.ViewModels;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace JetDataTransfer.UI;

public partial class MainWindow : FluentWindow
{
    private readonly MainWindowViewModel _vm;
    private readonly IServiceProvider _sp;

    public MainWindow(MainWindowViewModel vm, IServiceProvider sp, ISnackbarService snackbarService)
    {
        _vm = vm;
        _sp = sp;
        InitializeComponent();
        DataContext = vm;
        RootNavigation.SetServiceProvider(sp);
        snackbarService.SetSnackbarPresenter(SnackbarPresenter);
    }

    private void RootNavigation_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        RootNavigation.Navigate(typeof(Views.Pages.DashboardPage));
    }
}