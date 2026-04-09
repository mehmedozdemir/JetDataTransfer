using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Interfaces;
using JetDataTransfer.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JetDataTransfer.Infrastructure.Repositories;

public class TransferJobRepository : ITransferJobRepository
{
    private readonly AppDbContext _db;

    public TransferJobRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<TransferJob>> GetAllAsync(CancellationToken ct = default)
        => await _db.TransferJobs
            .AsNoTracking()
            .Include(j => j.SourceConnection)
            .Include(j => j.TargetConnection)
            .Include(j => j.TableMappings)
                .ThenInclude(t => t.ColumnMappings)
            .ToListAsync(ct);

    public Task<TransferJob?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.TransferJobs
            .AsNoTracking()
            .Include(j => j.SourceConnection)
            .Include(j => j.TargetConnection)
            .Include(j => j.TableMappings)
                .ThenInclude(t => t.ColumnMappings)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task AddAsync(TransferJob job, CancellationToken ct = default)
    {
        _db.TransferJobs.Add(job);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(TransferJob job, CancellationToken ct = default)
    {
        _db.TransferJobs.Update(job);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _db.TransferJobs.FindAsync(new object[] { id }, ct);
        if (entity is not null)
        {
            _db.TransferJobs.Remove(entity);
            await _db.SaveChangesAsync(ct);
        }
    }
}
