namespace JetDataTransfer.Application.Models;

public record TableTransferResult(
    string Schema,
    string Table,
    long RowsRead,
    long RowsWritten,
    TimeSpan Duration,
    string? ErrorMessage
)
{
    public bool Success => ErrorMessage is null;
}
