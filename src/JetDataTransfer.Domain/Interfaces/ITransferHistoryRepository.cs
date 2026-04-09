using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Enums;

namespace JetDataTransfer.Domain.Interfaces;

public interface ITransferHistoryRepository
{
    Task<IReadOnlyList<TransferHistory>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TransferHistory>> GetByJobIdAsync(Guid jobId, CancellationToken ct = default);
    Task<TransferHistory?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(TransferHistory history, CancellationToken ct = default);
    Task UpdateAsync(TransferHistory history, CancellationToken ct = default);
    Task DeleteOlderThanAsync(DateTime threshold, CancellationToken ct = default);
}
