using System.IO;
using System.Windows;
using JetDataTransfer.Infrastructure;
using JetDataTransfer.UI.ViewModels;
using JetDataTransfer.UI.Views;
using JetDataTransfer.UI.Views.Pages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using JetDataTransfer.Infrastructure.Data;
using Wpf.Ui;
using WpfApp = System.Windows.Application;

namespace JetDataTransfer.UI;

public partial class App : WpfApp
{
    private IServiceProvider? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Configure Serilog
        var logDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "JetDataTransfer", "Logs");
        Directory.CreateDirectory(logDir);
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File(Path.Combine(logDir, "jetdt-.log"), rollingInterval: RollingInterval.Day, retainedFileCountLimit: 30)
            .CreateLogger();

        // Local DB path
        var dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "JetDataTransfer");
        Directory.CreateDirectory(dataDir);
        var dbPath = Path.Combine(dataDir, "jetdt.db");

        // DI container
        var services = new ServiceCollection();
        services.AddInfrastructure(dbPath);
        services.AddApplication();

        // UI ViewModels & Windows
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<ConnectionsViewModel>();
        services.AddTransient<NewTransferWizardViewModel>();
        services.AddTransient<JobsViewModel>();
        services.AddTransient<HistoryViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<MainWindow>();

        // WPF-UI services
        services.AddSingleton<ISnackbarService, SnackbarService>();

        // Pages
        services.AddTransient<DashboardPage>();
        services.AddTransient<ConnectionsPage>();
        services.AddTransient<NewTransferWizardPage>();
        services.AddTransient<JobsPage>();
        services.AddTransient<HistoryPage>();
        services.AddTransient<SettingsPage>();

        _services = services.BuildServiceProvider();

        // Run EF Core migrations
        using (var scope = _services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
        }

        // Start scheduler
        var scheduler = _services.GetRequiredService<JetDataTransfer.Infrastructure.Scheduling.SchedulerService>();
        await scheduler.StartAsync();

        var mainWindow = _services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_services is not null)
        {
            var scheduler = _services.GetRequiredService<JetDataTransfer.Infrastructure.Scheduling.SchedulerService>();
            await scheduler.StopAsync();
        }
        Log.CloseAndFlush();
        base.OnExit(e);
    }

    public static T GetService<T>() where T : notnull
        => ((App)Current)._services!.GetRequiredService<T>();
}

