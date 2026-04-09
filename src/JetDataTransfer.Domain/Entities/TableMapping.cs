namespace JetDataTransfer.Domain.Entities;

public class TableMapping
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TransferJobId { get; set; }
    public TransferJob TransferJob { get; set; } = null!;

    public string SourceSchema { get; set; } = string.Empty;
    public string SourceTable { get; set; } = string.Empty;
    public string TargetSchema { get; set; } = string.Empty;
    public string TargetTable { get; set; } = string.Empty;

    /// <summary>Optional parameterised WHERE clause (e.g. "CreatedAt > '2024-01-01'").</summary>
    public string? WhereFilter { get; set; }

    public int Order { get; set; }

    public ICollection<ColumnMapping> ColumnMappings { get; set; } = new List<ColumnMapping>();
}
