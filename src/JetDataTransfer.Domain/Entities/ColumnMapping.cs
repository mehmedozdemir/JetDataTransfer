namespace JetDataTransfer.Domain.Entities;

public class ColumnMapping
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TableMappingId { get; set; }
    public TableMapping TableMapping { get; set; } = null!;

    public string SourceColumn { get; set; } = string.Empty;
    public string TargetColumn { get; set; } = string.Empty;

    /// <summary>Optional explicit target data type override (e.g. "VARCHAR(255)").</summary>
    public string? TargetTypeOverride { get; set; }

    public bool IsEnabled { get; set; } = true;
    public int Order { get; set; }
}
