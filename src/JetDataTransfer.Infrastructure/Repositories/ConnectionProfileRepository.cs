using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Interfaces;
using JetDataTransfer.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JetDataTransfer.Infrastructure.Repositories;

public class ConnectionProfileRepository : IConnectionProfileRepository
{
    private readonly AppDbContext _db;

    public ConnectionProfileRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<ConnectionProfile>> GetAllAsync(CancellationToken ct = default)
        => await _db.ConnectionProfiles.AsNoTracking().ToListAsync(ct);

    public Task<ConnectionProfile?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.ConnectionProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task AddAsync(ConnectionProfile profile, CancellationToken ct = default)
    {
        _db.ConnectionProfiles.Add(profile);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(ConnectionProfile profile, CancellationToken ct = default)
    {
        _db.ConnectionProfiles.Update(profile);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _db.ConnectionProfiles.FindAsync(new object[] { id }, ct);
        if (entity is not null)
        {
            _db.ConnectionProfiles.Remove(entity);
            await _db.SaveChangesAsync(ct);
        }
    }
}
