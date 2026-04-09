using System.Data;
using System.Runtime.CompilerServices;
using System.Text;
using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Interfaces;
using Microsoft.Data.SqlClient;

namespace JetDataTransfer.Infrastructure.Providers;

public class MssqlProvider : IDatabaseProvider
{
    private SqlConnection? _connection;

    public async Task OpenAsync(string connectionString, CancellationToken ct = default)
    {
        _connection = new SqlConnection(connectionString);
        await _connection.OpenAsync(ct);
    }

    public async Task<bool> TestConnectionAsync(string connectionString, CancellationToken ct = default)
    {
        try
        {
            await using var conn = new SqlConnection(connectionString);
            await conn.OpenAsync(ct);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<IReadOnlyList<TableInfo>> GetTablesAsync(CancellationToken ct = default)
    {
        EnsureOpen();
        const string sql = """
            SELECT s.name AS SchemaName, t.name AS TableName, p.rows AS RowCount
            FROM sys.tables t
            INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
            LEFT JOIN sys.partitions p ON t.object_id = p.object_id AND p.index_id IN (0,1)
            ORDER BY s.name, t.name
            """;

        var list = new List<TableInfo>();
        await using var cmd = new SqlCommand(sql, _connection);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            list.Add(new TableInfo(reader.GetString(0), reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetInt64(2)));
        return list;
    }

    public async Task<IReadOnlyList<ColumnInfo>> GetColumnsAsync(string schema, string table, CancellationToken ct = default)
    {
        EnsureOpen();
        const string sql = """
            SELECT c.COLUMN_NAME, c.DATA_TYPE,
                   c.CHARACTER_MAXIMUM_LENGTH,
                   CASE WHEN c.IS_NULLABLE = 'YES' THEN 1 ELSE 0 END AS IsNullable,
                   CASE WHEN pk.COLUMN_NAME IS NOT NULL THEN 1 ELSE 0 END AS IsPrimaryKey,
                   c.ORDINAL_POSITION
            FROM INFORMATION_SCHEMA.COLUMNS c
            LEFT JOIN (
                SELECT ku.COLUMN_NAME
                FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc
                INNER JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE ku
                    ON tc.CONSTRAINT_NAME = ku.CONSTRAINT_NAME
                WHERE tc.CONSTRAINT_TYPE = 'PRIMARY KEY'
                  AND ku.TABLE_SCHEMA = @schema AND ku.TABLE_NAME = @table
            ) pk ON c.COLUMN_NAME = pk.COLUMN_NAME
            WHERE c.TABLE_SCHEMA = @schema AND c.TABLE_NAME = @table
            ORDER BY c.ORDINAL_POSITION
            """;

        var list = new List<ColumnInfo>();
        await using var cmd = new SqlCommand(sql, _connection);
        cmd.Parameters.AddWithValue("@schema", schema);
        cmd.Parameters.AddWithValue("@table", table);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(new ColumnInfo(
                reader.GetString(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetInt32(2),
                reader.GetInt32(3) == 1,
                reader.GetInt32(4) == 1,
                reader.GetInt32(5)));
        }
        return list;
    }

    public async IAsyncEnumerable<DataTable> ReadBatchesAsync(
        string schema, string table,
        IReadOnlyList<ColumnMapping> columns,
        string? whereFilter,
        int batchSize,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        EnsureOpen();
        var colList = BuildColumnList(columns);
        var where = string.IsNullOrWhiteSpace(whereFilter) ? string.Empty : $" WHERE {whereFilter}";
        var sql = $"SELECT {colList} FROM [{schema}].[{table}]{where}";

        await using var cmd = new SqlCommand(sql, _connection) { CommandTimeout = 3600 };
        await using var reader = await cmd.ExecuteReaderAsync(CommandBehavior.SequentialAccess, ct);

        var schema2 = await reader.GetColumnSchemaAsync(ct);
        int colCount = reader.FieldCount;

        while (!ct.IsCancellationRequested)
        {
            var dt = new DataTable();
            foreach (var col in schema2)
                dt.Columns.Add(col.ColumnName, col.DataType ?? typeof(object));

            int rowCount = 0;
            while (rowCount < batchSize && await reader.ReadAsync(ct))
            {
                var row = dt.NewRow();
                for (int i = 0; i < colCount; i++)
                    row[i] = reader.IsDBNull(i) ? DBNull.Value : reader.GetValue(i);
                dt.Rows.Add(row);
                rowCount++;
            }

            if (dt.Rows.Count == 0) break;
            yield return dt;
            if (dt.Rows.Count < batchSize) break;
        }
    }

    public async Task BulkWriteAsync(
        DataTable batch, string targetSchema, string targetTable,
        IReadOnlyList<ColumnMapping> columnMappings, CancellationToken ct = default)
    {
        EnsureOpen();
        using var bulk = new SqlBulkCopy(_connection!)
        {
            DestinationTableName = $"[{targetSchema}].[{targetTable}]",
            BatchSize = batch.Rows.Count,
            BulkCopyTimeout = 3600
        };

        foreach (var m in columnMappings.Where(m => m.IsEnabled))
            bulk.ColumnMappings.Add(m.SourceColumn, m.TargetColumn);

        await bulk.WriteToServerAsync(batch, ct);
    }

    public async Task TruncateTableAsync(string schema, string table, CancellationToken ct = default)
    {
        EnsureOpen();
        await using var cmd = new SqlCommand($"TRUNCATE TABLE [{schema}].[{table}]", _connection);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task UpsertBatchAsync(
        DataTable batch, string targetSchema, string targetTable,
        IReadOnlyList<ColumnMapping> columnMappings,
        IReadOnlyList<string> primaryKeyColumns, CancellationToken ct = default)
    {
        EnsureOpen();
        // Stage into a temp table then MERGE
        var tempTable = $"#tmp_{Guid.NewGuid():N}";
        var enabledCols = columnMappings.Where(m => m.IsEnabled).ToList();
        var colDefs = string.Join(", ", enabledCols.Select(m => $"[{m.TargetColumn}] NVARCHAR(MAX)"));
        var colNames = string.Join(", ", enabledCols.Select(m => $"[{m.TargetColumn}]"));

        await using (var createCmd = new SqlCommand($"CREATE TABLE {tempTable} ({colDefs})", _connection))
            await createCmd.ExecuteNonQueryAsync(ct);

        using (var bulk = new SqlBulkCopy(_connection!) { DestinationTableName = tempTable, BulkCopyTimeout = 3600 })
        {
            foreach (var m in enabledCols)
                bulk.ColumnMappings.Add(m.SourceColumn, m.TargetColumn);
            await bulk.WriteToServerAsync(batch, ct);
        }

        var onClause = string.Join(" AND ", primaryKeyColumns.Select(k => $"t.[{k}] = s.[{k}]"));
        var updateSet = string.Join(", ", enabledCols
            .Where(m => !primaryKeyColumns.Contains(m.TargetColumn))
            .Select(m => $"t.[{m.TargetColumn}] = s.[{m.TargetColumn}]"));
        var insertCols = string.Join(", ", enabledCols.Select(m => $"[{m.TargetColumn}]"));
        var insertVals = string.Join(", ", enabledCols.Select(m => $"s.[{m.TargetColumn}]"));

        var merge = new StringBuilder();
        merge.AppendLine($"MERGE [{targetSchema}].[{targetTable}] AS t");
        merge.AppendLine($"USING {tempTable} AS s ON {onClause}");
        if (!string.IsNullOrEmpty(updateSet))
            merge.AppendLine($"WHEN MATCHED THEN UPDATE SET {updateSet}");
        merge.AppendLine($"WHEN NOT MATCHED THEN INSERT ({insertCols}) VALUES ({insertVals});");

        await using var mergeCmd = new SqlCommand(merge.ToString(), _connection) { CommandTimeout = 3600 };
        await mergeCmd.ExecuteNonQueryAsync(ct);

        await using var dropCmd = new SqlCommand($"DROP TABLE IF EXISTS {tempTable}", _connection);
        await dropCmd.ExecuteNonQueryAsync(ct);
    }

    private void EnsureOpen()
    {
        if (_connection is null || _connection.State != ConnectionState.Open)
            throw new InvalidOperationException("Connection is not open. Call OpenAsync first.");
    }

    private static string BuildColumnList(IReadOnlyList<ColumnMapping> columns)
    {
        var enabled = columns.Where(c => c.IsEnabled).ToList();
        return enabled.Count == 0 ? "*" : string.Join(", ", enabled.Select(c => $"[{c.SourceColumn}]"));
    }

    public ValueTask DisposeAsync()
    {
        _connection?.Dispose();
        return ValueTask.CompletedTask;
    }
}
