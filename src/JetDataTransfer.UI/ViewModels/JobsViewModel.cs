using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Interfaces;
using JetDataTransfer.Infrastructure.Scheduling;
using System.Collections.ObjectModel;

namespace JetDataTransfer.UI.ViewModels;

public partial class JobsViewModel : ObservableObject
{
    private readonly ITransferJobRepository _jobRepo;
    private readonly SchedulerService _scheduler;
    private readonly DashboardViewModel _dashboard;

    [ObservableProperty] private ObservableCollection<TransferJobItem> _jobs = new();
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = string.Empty;

    public JobsViewModel(ITransferJobRepository jobRepo, SchedulerService scheduler, DashboardViewModel dashboard)
    {
        _jobRepo = jobRepo;
        _scheduler = scheduler;
        _dashboard = dashboard;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var jobs = await _jobRepo.GetAllAsync();
            var scheduled = await _scheduler.GetScheduledJobsAsync();
            var scheduledLookup = scheduled.ToDictionary(s => s.JobId);

            Jobs = new ObservableCollection<TransferJobItem>(jobs.Select(j => new TransferJobItem(j)
            {
                NextFire = scheduledLookup.TryGetValue(j.Id, out var s) ? s.NextFire : null,
                LastFired = scheduledLookup.TryGetValue(j.Id, out var s2) ? s2.LastFired : null
            }));
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    public async Task RunNowAsync(TransferJob job)
    {
        var full = await _jobRepo.GetByIdAsync(job.Id);
        if (full is not null)
            _ = _dashboard.RunJobAsync(full);
    }

    [RelayCommand]
    public async Task ToggleScheduleAsync(TransferJob job)
    {
        job.IsEnabled = !job.IsEnabled;
        await _jobRepo.UpdateAsync(job);
        if (job.IsEnabled && job.IsScheduled)
            await _scheduler.ScheduleJobAsync(job);
        else
            await _scheduler.UnscheduleJobAsync(job.Id);
        await LoadAsync();
    }

    [RelayCommand]
    public async Task DeleteJobAsync(TransferJob job)
    {
        await _scheduler.UnscheduleJobAsync(job.Id);
        await _jobRepo.DeleteAsync(job.Id);
        await LoadAsync();
    }
}

public partial class TransferJobItem : ObservableObject
{
    public TransferJob Job { get; }
    [ObservableProperty] private DateTime? _nextFire;
    [ObservableProperty] private DateTime? _lastFired;

    public TransferJobItem(TransferJob job) => Job = job;
}
