namespace JetDataTransfer.Application.Models;

/// <summary>Real-time progress snapshot emitted by the transfer pipeline.</summary>
public record TransferProgress(
    Guid RunId,
    string TableName,
    long RowsRead,
    long RowsWritten,
    long TotalRows,
    double RowsPerSecond,
    double MegabytesPerSecond,
    TimeSpan Elapsed,
    TimeSpan? EstimatedRemaining,
    string? CurrentPhase
);
