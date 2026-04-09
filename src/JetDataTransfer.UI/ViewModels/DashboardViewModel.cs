using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JetDataTransfer.Application.Models;
using JetDataTransfer.Application.Services;
using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Interfaces;
using System.Collections.ObjectModel;

namespace JetDataTransfer.UI.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly ITransferJobRepository _jobRepo;
    private readonly ITransferHistoryRepository _historyRepo;
    private readonly TransferJobService _transferService;

    [ObservableProperty] private ObservableCollection<ActiveTransferViewModel> _activeTransfers = new();
    [ObservableProperty] private ObservableCollection<TransferHistory> _recentHistory = new();
    [ObservableProperty] private int _totalJobs;
    [ObservableProperty] private int _totalConnections;
    [ObservableProperty] private long _totalRowsTransferred;

    private readonly Dictionary<Guid, CancellationTokenSource> _runningJobs = new();

    public DashboardViewModel(
        ITransferJobRepository jobRepo,
        ITransferHistoryRepository historyRepo,
        TransferJobService transferService)
    {
        _jobRepo = jobRepo;
        _historyRepo = historyRepo;
        _transferService = transferService;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        var history = await _historyRepo.GetAllAsync();
        RecentHistory = new ObservableCollection<TransferHistory>(history.Take(20));
        TotalRowsTransferred = history.Sum(h => h.TotalRowsWritten);

        var jobs = await _jobRepo.GetAllAsync();
        TotalJobs = jobs.Count;
    }

    public async Task RunJobAsync(TransferJob job)
    {
        var cts = new CancellationTokenSource();
        _runningJobs[job.Id] = cts;

        var vm = new ActiveTransferViewModel(job.Name, job.Id);
        ActiveTransfers.Add(vm);

        var progress = new Progress<TransferProgress>(p =>
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                vm.RowsWritten = p.RowsWritten;
                vm.RowsPerSecond = p.RowsPerSecond;
                vm.Elapsed = p.Elapsed;
                vm.CurrentTable = p.TableName;
            });
        });

        try
        {
            await _transferService.ExecuteAsync(job, progress, cts.Token);
        }
        finally
        {
            _runningJobs.Remove(job.Id);
            ActiveTransfers.Remove(vm);
            await LoadAsync();
        }
    }

    public void CancelJob(Guid jobId)
    {
        if (_runningJobs.TryGetValue(jobId, out var cts))
            cts.Cancel();
    }
}

public partial class ActiveTransferViewModel : ObservableObject
{
    public Guid JobId { get; }
    public string JobName { get; }

    [ObservableProperty] private long _rowsWritten;
    [ObservableProperty] private double _rowsPerSecond;
    [ObservableProperty] private TimeSpan _elapsed;
    [ObservableProperty] private string _currentTable = string.Empty;
    [ObservableProperty] private bool _isCancelling;

    public ActiveTransferViewModel(string jobName, Guid jobId)
    {
        JobName = jobName;
        JobId = jobId;
    }
}
