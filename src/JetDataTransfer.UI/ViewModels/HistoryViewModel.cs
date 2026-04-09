using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Enums;
using JetDataTransfer.Domain.Interfaces;
using System.Collections.ObjectModel;

namespace JetDataTransfer.UI.ViewModels;

public partial class HistoryViewModel : ObservableObject
{
    private readonly ITransferHistoryRepository _historyRepo;
    private readonly ITransferJobRepository _jobRepo;

    [ObservableProperty] private ObservableCollection<TransferHistory> _histories = new();
    [ObservableProperty] private TransferHistory? _selectedHistory;
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private TransferStatus? _filterStatus;
    [ObservableProperty] private bool _isBusy;

    public IEnumerable<TransferStatus?> StatusFilters { get; } =
        new TransferStatus?[] { null }.Concat(Enum.GetValues<TransferStatus>().Cast<TransferStatus?>());

    partial void OnSearchTextChanged(string value) => ApplyFilter();
    partial void OnFilterStatusChanged(TransferStatus? value) => ApplyFilter();

    private List<TransferHistory> _allHistories = new();

    public HistoryViewModel(ITransferHistoryRepository historyRepo, ITransferJobRepository jobRepo)
    {
        _historyRepo = historyRepo;
        _jobRepo = jobRepo;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            _allHistories = (await _historyRepo.GetAllAsync()).ToList();
            ApplyFilter();
        }
        finally { IsBusy = false; }
    }

    private void ApplyFilter()
    {
        var q = SearchText?.Trim() ?? string.Empty;
        var result = _allHistories.AsEnumerable();

        if (FilterStatus.HasValue)
            result = result.Where(h => h.Status == FilterStatus.Value);

        Histories = new ObservableCollection<TransferHistory>(result);
    }

    [RelayCommand]
    public async Task ClearOldHistoryAsync()
    {
        var threshold = DateTime.UtcNow.AddDays(-30);
        await _historyRepo.DeleteOlderThanAsync(threshold);
        await LoadAsync();
    }
}
