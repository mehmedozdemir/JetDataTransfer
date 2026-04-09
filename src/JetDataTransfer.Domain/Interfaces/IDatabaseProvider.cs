using System.Data;
using JetDataTransfer.Domain.Entities;

namespace JetDataTransfer.Domain.Interfaces;

/// <summary>
/// Abstraction over a relational database for schema discovery and bulk data transfer.
/// </summary>
public interface IDatabaseProvider : IAsyncDisposable
{
    Task OpenAsync(string connectionString, CancellationToken ct = default);
    Task<bool> TestConnectionAsync(string connectionString, CancellationToken ct = default);

    Task<IReadOnlyList<TableInfo>> GetTablesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ColumnInfo>> GetColumnsAsync(string schema, string table, CancellationToken ct = default);

    /// <summary>
    /// Streams the source table in batches of <paramref name="batchSize"/> rows.
    /// Each yielded <see cref="DataTable"/> contains at most <paramref name="batchSize"/> rows.
    /// </summary>
    IAsyncEnumerable<DataTable> ReadBatchesAsync(
        string schema,
        string table,
        IReadOnlyList<ColumnMapping> columns,
        string? whereFilter,
        int batchSize,
        CancellationToken ct = default);

    Task BulkWriteAsync(
        DataTable batch,
        string targetSchema,
        string targetTable,
        IReadOnlyList<ColumnMapping> columnMappings,
        CancellationToken ct = default);

    /// <summary>Truncates a table before overwrite-mode transfer.</summary>
    Task TruncateTableAsync(string schema, string table, CancellationToken ct = default);

    Task UpsertBatchAsync(
        DataTable batch,
        string targetSchema,
        string targetTable,
        IReadOnlyList<ColumnMapping> columnMappings,
        IReadOnlyList<string> primaryKeyColumns,
        CancellationToken ct = default);
}
