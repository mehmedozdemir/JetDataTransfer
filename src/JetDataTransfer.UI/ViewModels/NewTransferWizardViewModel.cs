using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JetDataTransfer.Application.Services;
using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Enums;
using JetDataTransfer.Domain.Interfaces;
using System.Collections.ObjectModel;

namespace JetDataTransfer.UI.ViewModels;

public partial class NewTransferWizardViewModel : ObservableObject
{
    private readonly IConnectionProfileRepository _connRepo;
    private readonly ITransferJobRepository _jobRepo;
    private readonly SchemaDiscoveryService _discovery;
    private readonly ColumnMappingService _mappingService;
    private readonly DashboardViewModel _dashboard;

    // ─── Step progress ─────────────────────────────────────────────
    [ObservableProperty] private int _currentStep = 1; // 1-4
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = string.Empty;

    // ─── Step 1: Connection selection ─────────────────────────────
    [ObservableProperty] private ObservableCollection<ConnectionProfile> _connections = new();
    [ObservableProperty] private ConnectionProfile? _selectedSource;
    [ObservableProperty] private ConnectionProfile? _selectedTarget;

    // ─── Step 2: Table selection ───────────────────────────────────
    [ObservableProperty] private ObservableCollection<TableSelectionItem> _availableTables = new();
    [ObservableProperty] private string _tableSearchText = string.Empty;
    [ObservableProperty] private ObservableCollection<TableSelectionItem> _filteredTables = new();

    partial void OnTableSearchTextChanged(string value) => FilterTables();

    // ─── Step 3: Column mapping ────────────────────────────────────
    [ObservableProperty] private TableSelectionItem? _selectedTableForMapping;
    [ObservableProperty] private ObservableCollection<ColumnMappingItem> _columnMappings = new();

    // ─── Step 4: Transfer options ──────────────────────────────────
    [ObservableProperty] private string _jobName = string.Empty;
    [ObservableProperty] private string _jobDescription = string.Empty;
    [ObservableProperty] private ConflictStrategy _conflictStrategy = ConflictStrategy.Insert;
    [ObservableProperty] private int _batchSize = 10_000;
    [ObservableProperty] private bool _scheduleEnabled;
    [ObservableProperty] private string _cronExpression = "0 0 2 * * ?"; // daily 02:00
    [ObservableProperty] private bool _runNow = true;

    public IEnumerable<ConflictStrategy> ConflictStrategies { get; } = Enum.GetValues<ConflictStrategy>();

    public NewTransferWizardViewModel(
        IConnectionProfileRepository connRepo,
        ITransferJobRepository jobRepo,
        SchemaDiscoveryService discovery,
        ColumnMappingService mappingService,
        DashboardViewModel dashboard)
    {
        _connRepo = connRepo;
        _jobRepo = jobRepo;
        _discovery = discovery;
        _mappingService = mappingService;
        _dashboard = dashboard;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        var conns = await _connRepo.GetAllAsync();
        Connections = new ObservableCollection<ConnectionProfile>(conns);
        CurrentStep = 1;
        AvailableTables.Clear();
        ColumnMappings.Clear();
    }

    // ─── Navigation ────────────────────────────────────────────────
    [RelayCommand]
    public async Task NextAsync()
    {
        if (CurrentStep == 1) await LoadTablesAsync();
        else if (CurrentStep == 2) await BuildColumnMappingsAsync();
        else if (CurrentStep == 3) { /* validations done */ }

        if (CurrentStep < 4) CurrentStep++;
    }

    [RelayCommand]
    public void Back() { if (CurrentStep > 1) CurrentStep--; }

    /// <summary>Calls NextAsync on steps 1-3 and FinishAsync on step 4.</summary>
    [RelayCommand]
    public async Task NextOrFinishAsync()
    {
        if (CurrentStep < 4) await NextAsync();
        else await FinishAsync();
    }

    // ─── Step 2 helpers ────────────────────────────────────────────
    private async Task LoadTablesAsync()
    {
        if (SelectedSource is null) { StatusMessage = "Select a source connection."; return; }
        IsBusy = true;
        StatusMessage = "Loading tables...";
        try
        {
            var tables = await _discovery.GetTablesAsync(SelectedSource);
            AvailableTables = new ObservableCollection<TableSelectionItem>(
                tables.Select(t => new TableSelectionItem(t.Schema, t.Name, t.RowCount)));
            FilterTables();
        }
        catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        finally { IsBusy = false; StatusMessage = string.Empty; }
    }

    private void FilterTables()
    {
        var q = TableSearchText?.Trim() ?? string.Empty;
        var filtered = string.IsNullOrEmpty(q)
            ? AvailableTables
            : AvailableTables.Where(t => t.FullName.Contains(q, StringComparison.OrdinalIgnoreCase));
        FilteredTables = new ObservableCollection<TableSelectionItem>(filtered);
    }

    // ─── Step 3 helpers ────────────────────────────────────────────
    private async Task BuildColumnMappingsAsync()
    {
        var selectedTables = AvailableTables.Where(t => t.IsSelected).ToList();
        if (!selectedTables.Any()) { StatusMessage = "Select at least one table."; return; }
        if (SelectedSource is null || SelectedTarget is null) return;

        SelectTableForMapping(selectedTables.First());
    }

    [RelayCommand]
    public async Task SelectTableForMappingAsync(TableSelectionItem tableItem)
    {
        if (SelectedSource is null || SelectedTarget is null) return;
        IsBusy = true;
        SelectedTableForMapping = tableItem;
        try
        {
            var srcCols = await _discovery.GetColumnsAsync(SelectedSource, tableItem.Schema, tableItem.Name);
            var tgtCols = await _discovery.GetColumnsAsync(SelectedTarget, tableItem.TargetSchema, tableItem.TargetName);
            var mappings = _mappingService.AutoMap(srcCols, tgtCols);
            tableItem.ColumnMappings = new ObservableCollection<ColumnMappingItem>(
                mappings.Select(m => new ColumnMappingItem
                {
                    SourceColumn = m.SourceColumn,
                    TargetColumn = m.TargetColumn,
                    IsEnabled = m.IsEnabled,
                    Order = m.Order
                }));
            ColumnMappings = tableItem.ColumnMappings;
        }
        catch (Exception ex) { StatusMessage = $"Error loading columns: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private void SelectTableForMapping(TableSelectionItem item) => _ = SelectTableForMappingAsync(item);

    // ─── Step 4: Save & Run ────────────────────────────────────────
    [RelayCommand]
    public async Task FinishAsync()
    {
        if (string.IsNullOrWhiteSpace(JobName)) { StatusMessage = "Job name is required."; return; }
        if (SelectedSource is null || SelectedTarget is null) { StatusMessage = "Select source and target."; return; }

        IsBusy = true;
        try
        {
            var selectedTables = AvailableTables.Where(t => t.IsSelected).ToList();
            var tableMappings = selectedTables.Select((t, i) => new TableMapping
            {
                SourceSchema = t.Schema,
                SourceTable = t.Name,
                TargetSchema = string.IsNullOrWhiteSpace(t.TargetSchema) ? t.Schema : t.TargetSchema,
                TargetTable = string.IsNullOrWhiteSpace(t.TargetName) ? t.Name : t.TargetName,
                WhereFilter = t.WhereFilter,
                Order = i,
                ColumnMappings = t.ColumnMappings?.Select(c => new ColumnMapping
                {
                    SourceColumn = c.SourceColumn,
                    TargetColumn = c.TargetColumn,
                    IsEnabled = c.IsEnabled,
                    Order = c.Order
                }).ToList() ?? new List<ColumnMapping>()
            }).ToList();

            var job = new TransferJob
            {
                Name = JobName,
                Description = JobDescription,
                SourceConnectionId = SelectedSource.Id,
                TargetConnectionId = SelectedTarget.Id,
                ConflictStrategy = ConflictStrategy,
                BatchSize = BatchSize,
                IsScheduled = ScheduleEnabled,
                CronExpression = ScheduleEnabled ? CronExpression : null,
                TableMappings = tableMappings
            };

            await _jobRepo.AddAsync(job);

            if (RunNow)
            {
                // Reload with full navigation props
                var fullJob = await _jobRepo.GetByIdAsync(job.Id);
                if (fullJob is not null)
                    _ = _dashboard.RunJobAsync(fullJob);
            }

            StatusMessage = "Job created successfully!";
            CurrentStep = 1;
        }
        catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        finally { IsBusy = false; }
    }
}

// ─── Helper items ─────────────────────────────────────────────────────────

public partial class TableSelectionItem : ObservableObject
{
    public string Schema { get; }
    public string Name { get; }
    public long? RowCount { get; }
    public string FullName => $"{Schema}.{Name}";

    [ObservableProperty] private bool _isSelected;
    [ObservableProperty] private string _targetSchema = string.Empty;
    [ObservableProperty] private string _targetName = string.Empty;
    [ObservableProperty] private string? _whereFilter;
    [ObservableProperty] private ObservableCollection<ColumnMappingItem>? _columnMappings;

    partial void OnIsSelectedChanged(bool value)
    {
        if (value && string.IsNullOrEmpty(TargetSchema)) TargetSchema = Schema;
        if (value && string.IsNullOrEmpty(TargetName)) TargetName = Name;
    }

    public TableSelectionItem(string schema, string name, long? rowCount)
    {
        Schema = schema; Name = name; RowCount = rowCount;
        TargetSchema = schema; TargetName = name;
    }
}

public partial class ColumnMappingItem : ObservableObject
{
    [ObservableProperty] private string _sourceColumn = string.Empty;
    [ObservableProperty] private string _targetColumn = string.Empty;
    [ObservableProperty] private bool _isEnabled = true;
    [ObservableProperty] private int _order;
}
