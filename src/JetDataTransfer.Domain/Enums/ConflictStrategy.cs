namespace JetDataTransfer.Domain.Enums;

public enum ConflictStrategy
{
    /// <summary>Plain INSERT — fails on duplicate key.</summary>
    Insert = 1,
    /// <summary>UPSERT — updates existing rows, inserts new ones.</summary>
    Upsert = 2,
    /// <summary>Truncate target table then bulk-insert.</summary>
    Overwrite = 3
}
