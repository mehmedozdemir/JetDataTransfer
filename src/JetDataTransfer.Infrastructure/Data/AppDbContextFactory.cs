using JetDataTransfer.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace JetDataTransfer.Infrastructure;

/// <summary>
/// Used only by EF Core design-time tools (migrations). Not used at runtime.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=design-time-placeholder.db")
            .Options;
        return new AppDbContext(opts);
    }
}
