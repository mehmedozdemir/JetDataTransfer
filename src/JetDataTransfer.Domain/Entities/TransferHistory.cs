using JetDataTransfer.Domain.Enums;

namespace JetDataTransfer.Domain.Entities;

public class TransferHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TransferJobId { get; set; }
    public TransferJob TransferJob { get; set; } = null!;

    public TransferStatus Status { get; set; } = TransferStatus.Pending;

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }

    public long TotalRowsRead { get; set; }
    public long TotalRowsWritten { get; set; }
    public long TotalBytesTransferred { get; set; }

    public double? AverageRowsPerSecond { get; set; }

    public string? ErrorMessage { get; set; }
    public string? LogPath { get; set; }

    /// <summary>Per-table transfer details stored as JSON.</summary>
    public string? TableSummaryJson { get; set; }
}
