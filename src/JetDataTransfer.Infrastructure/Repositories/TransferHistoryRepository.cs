using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Interfaces;
using JetDataTransfer.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JetDataTransfer.Infrastructure.Repositories;

public class TransferHistoryRepository : ITransferHistoryRepository
{
    private readonly AppDbContext _db;

    public TransferHistoryRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<TransferHistory>> GetAllAsync(CancellationToken ct = default)
        => await _db.TransferHistories.AsNoTracking()
            .OrderByDescending(x => x.StartedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TransferHistory>> GetByJobIdAsync(Guid jobId, CancellationToken ct = default)
        => await _db.TransferHistories.AsNoTracking()
            .Where(x => x.TransferJobId == jobId)
            .OrderByDescending(x => x.StartedAt)
            .ToListAsync(ct);

    public Task<TransferHistory?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.TransferHistories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task AddAsync(TransferHistory history, CancellationToken ct = default)
    {
        _db.TransferHistories.Add(history);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(TransferHistory history, CancellationToken ct = default)
    {
        _db.TransferHistories.Update(history);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteOlderThanAsync(DateTime threshold, CancellationToken ct = default)
    {
        var old = await _db.TransferHistories
            .Where(x => x.StartedAt < threshold)
            .ToListAsync(ct);
        _db.TransferHistories.RemoveRange(old);
        await _db.SaveChangesAsync(ct);
    }
}
