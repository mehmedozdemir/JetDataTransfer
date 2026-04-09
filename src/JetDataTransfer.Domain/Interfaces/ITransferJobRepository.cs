using JetDataTransfer.Domain.Entities;

namespace JetDataTransfer.Domain.Interfaces;

public interface ITransferJobRepository
{
    Task<IReadOnlyList<TransferJob>> GetAllAsync(CancellationToken ct = default);
    Task<TransferJob?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(TransferJob job, CancellationToken ct = default);
    Task UpdateAsync(TransferJob job, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
