using JetDataTransfer.Domain.Enums;

namespace JetDataTransfer.Domain.Entities;

public class TransferJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public Guid SourceConnectionId { get; set; }
    public ConnectionProfile SourceConnection { get; set; } = null!;

    public Guid TargetConnectionId { get; set; }
    public ConnectionProfile TargetConnection { get; set; } = null!;

    public ConflictStrategy ConflictStrategy { get; set; } = ConflictStrategy.Insert;

    public int BatchSize { get; set; } = 10_000;

    /// <summary>Quartz cron expression — null means run-once (manual).</summary>
    public string? CronExpression { get; set; }

    public bool IsScheduled { get; set; }
    public bool IsEnabled { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastRunAt { get; set; }

    public ICollection<TableMapping> TableMappings { get; set; } = new List<TableMapping>();
    public ICollection<TransferHistory> History { get; set; } = new List<TransferHistory>();
}
