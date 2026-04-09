using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JetDataTransfer.Application.Services;
using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Enums;
using JetDataTransfer.Domain.Interfaces;
using System.Collections.ObjectModel;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace JetDataTransfer.UI.ViewModels;

public partial class ConnectionsViewModel : ObservableObject
{
    private readonly IConnectionProfileRepository _repo;
    private readonly SchemaDiscoveryService _discovery;
    private readonly ICredentialProtector _protector;
    private readonly ISnackbarService _snackbar;

    [ObservableProperty] private ObservableCollection<ConnectionProfile> _profiles = new();
    [ObservableProperty] private ConnectionProfile? _selectedProfile;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = string.Empty;

    // Edit form fields
    [ObservableProperty] private string _editName = string.Empty;
    [ObservableProperty] private DatabaseType _editDatabaseType = DatabaseType.SqlServer;
    [ObservableProperty] private string _editHost = string.Empty;
    [ObservableProperty] private int _editPort = 1433;
    [ObservableProperty] private string _editDatabaseName = string.Empty;
    [ObservableProperty] private string _editUsername = string.Empty;
    [ObservableProperty] private string _editPassword = string.Empty;
    [ObservableProperty] private bool _isEditing;
    [ObservableProperty] private bool _isTestOk;

    private Guid? _editingId;

    public IEnumerable<DatabaseType> DatabaseTypes { get; } = Enum.GetValues<DatabaseType>();

    public ConnectionsViewModel(IConnectionProfileRepository repo, SchemaDiscoveryService discovery, ICredentialProtector protector, ISnackbarService snackbar)
    {
        _repo = repo;
        _discovery = discovery;
        _protector = protector;
        _snackbar = snackbar;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        var profiles = await _repo.GetAllAsync();
        Profiles = new ObservableCollection<ConnectionProfile>(profiles);
    }

    [RelayCommand]
    public void NewConnection()
    {
        _editingId = null;
        EditName = string.Empty;
        EditDatabaseType = DatabaseType.SqlServer;
        EditHost = string.Empty;
        EditPort = 1433;
        EditDatabaseName = string.Empty;
        EditUsername = string.Empty;
        EditPassword = string.Empty;
        IsEditing = true;
        IsTestOk = false;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    public void EditConnection(ConnectionProfile profile)
    {
        _editingId = profile.Id;
        EditName = profile.Name;
        EditDatabaseType = profile.DatabaseType;
        EditHost = profile.Host;
        EditPort = profile.Port;
        EditDatabaseName = profile.DatabaseName;
        EditUsername = profile.Username;
        EditPassword = _protector.Decrypt(profile.EncryptedConnectionString)
            .Split(';').FirstOrDefault(s => s.StartsWith("Password=", StringComparison.OrdinalIgnoreCase))
            ?.Split('=', 2).ElementAtOrDefault(1) ?? string.Empty;
        IsEditing = true;
        IsTestOk = false;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    public void CancelEdit() => IsEditing = false;

    [RelayCommand]
    public void TestConnection()
    {
        IsBusy = true;
        StatusMessage = "Testing connection...";
        IsTestOk = false;
        try
        {
            var profile = BuildProfile();
            var ok = _discovery.TestConnectionAsync(profile).Result;
            IsTestOk = ok;
            StatusMessage = ok ? "Connection successful!" : "Connection failed.";
            _snackbar.Show(
                ok ? "Success" : "Connection Failed",
                ok ? "Connection established successfully." : "Could not connect. Check your connection details.",
                ok ? ControlAppearance.Success : ControlAppearance.Danger,
                new SymbolIcon(ok ? SymbolRegular.PlugConnected24 : SymbolRegular.PlugDisconnected24),
                TimeSpan.FromSeconds(4));
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            _snackbar.Show("Error", ex.Message, ControlAppearance.Danger,
                new SymbolIcon(SymbolRegular.ErrorCircle24), TimeSpan.FromSeconds(5));
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    public void Save()
    {
        if (string.IsNullOrWhiteSpace(EditName)) { StatusMessage = "Name is required."; return; }
        IsBusy = true;
        try
        {
            var profile = BuildProfile();
            if (_editingId.HasValue)
            {
                profile.Id = _editingId.Value;
                _repo.UpdateAsync(profile).Wait();
            }
            else
            {
                _repo.AddAsync(profile).Wait();
            }
            LoadAsync().Wait();
            IsEditing = false;
            StatusMessage = "Saved.";
            _snackbar.Show("Saved", "Connection profile saved successfully.",
                ControlAppearance.Success, new SymbolIcon(SymbolRegular.Checkmark24), TimeSpan.FromSeconds(3));
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            _snackbar.Show("Save Failed", ex.Message, ControlAppearance.Danger,
                new SymbolIcon(SymbolRegular.ErrorCircle24), TimeSpan.FromSeconds(5));
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    public void Delete(ConnectionProfile profile)
    {
        _repo.DeleteAsync(profile.Id).Wait();
        LoadAsync().Wait();
    }

    private ConnectionProfile BuildProfile()
    {
        int defaultPort = EditDatabaseType switch
        {
            DatabaseType.SqlServer => 1433,
            DatabaseType.PostgreSql => 5432,
            DatabaseType.Oracle => 1521,
            _ => EditPort
        };

        var connStr = EditDatabaseType switch
        {
            DatabaseType.SqlServer =>
                $"Server={EditHost},{EditPort};Database={EditDatabaseName};User Id={EditUsername};Password={EditPassword};TrustServerCertificate=True;",
            DatabaseType.PostgreSql =>
                $"Host={EditHost};Port={EditPort};Database={EditDatabaseName};Username={EditUsername};Password={EditPassword};",
            DatabaseType.Oracle =>
                $"Data Source={EditHost}:{EditPort}/{EditDatabaseName};User Id={EditUsername};Password={EditPassword};",
            _ => throw new NotSupportedException()
        };

        return new ConnectionProfile
        {
            Name = EditName,
            DatabaseType = EditDatabaseType,
            Host = EditHost,
            Port = EditPort > 0 ? EditPort : defaultPort,
            DatabaseName = EditDatabaseName,
            Username = EditUsername,
            EncryptedConnectionString = _protector.Encrypt(connStr)
        };
    }
}
