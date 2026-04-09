using System.Data;
using System.Runtime.CompilerServices;
using System.Text;
using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Interfaces;
using Oracle.ManagedDataAccess.Client;

namespace JetDataTransfer.Infrastructure.Providers;

public class OracleProvider : IDatabaseProvider
{
    private OracleConnection? _connection;

    public async Task OpenAsync(string connectionString, CancellationToken ct = default)
    {
        _connection = new OracleConnection(connectionString);
        await _connection.OpenAsync(ct);
    }

    public async Task<bool> TestConnectionAsync(string connectionString, CancellationToken ct = default)
    {
        try
        {
            await using var conn = new OracleConnection(connectionString);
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
            SELECT owner, table_name, num_rows
            FROM all_tables
            WHERE owner NOT IN ('SYS','SYSTEM','OUTLN','XDB','MDSYS','CTXSYS','ORDSYS','WMSYS','APEX_PUBLIC_USER')
            ORDER BY owner, table_name
            """;

        var list = new List<TableInfo>();
        await using var cmd = new OracleCommand(sql, _connection);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            list.Add(new TableInfo(reader.GetString(0), reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetInt64(2)));
        return list;
    }

    public async Task<IReadOnlyList<ColumnInfo>> GetColumnsAsync(string schema, string table, CancellationToken ct = default)
    {
        EnsureOpen();
        const string sql = """
            SELECT c.column_name, c.data_type, c.char_length,
                   CASE WHEN c.nullable = 'Y' THEN 1 ELSE 0 END AS is_nullable,
                   CASE WHEN pk.column_name IS NOT NULL THEN 1 ELSE 0 END AS is_pk,
                   c.column_id
            FROM all_tab_columns c
            LEFT JOIN (
                SELECT ac.column_name
                FROM all_constraints ac2
                INNER JOIN all_cons_columns ac
                    ON ac2.constraint_name = ac.constraint_name
                WHERE ac2.constraint_type = 'P'
                  AND ac2.owner = :schema AND ac2.table_name = :tbl
            ) pk ON c.column_name = pk.column_name
            WHERE c.owner = :schema AND c.table_name = :tbl
            ORDER BY c.column_id
            """;

        var list = new List<ColumnInfo>();
        await using var cmd = new OracleCommand(sql, _connection);
        cmd.Parameters.Add("schema", schema.ToUpperInvariant());
        cmd.Parameters.Add("tbl", table.ToUpperInvariant());
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(new ColumnInfo(
                reader.GetString(0), reader.GetString(1),
                reader.IsDBNull(2) ? null : (int?)reader.GetDecimal(2),
                reader.GetInt32(3) == 1, reader.GetInt32(4) == 1,
                reader.GetInt32(5)));
        }
        return list;
    }

    public async IAsyncEnumerable<DataTable> ReadBatchesAsync(
        string schema, string table,
        IReadOnlyList<ColumnMapping> columns,
        string? whereFilter, int batchSize,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        EnsureOpen();
        var colList = BuildColumnList(columns);
        var where = string.IsNullOrWhiteSpace(whereFilter) ? string.Empty : $" WHERE {whereFilter}";
        var sql = $"SELECT {colList} FROM \"{schema.ToUpperInvariant()}\".\"{table.ToUpperInvariant()}\"{where}";

        await using var cmd = new OracleCommand(sql, _connection) { CommandTimeout = 3600 };
        await using var reader = await cmd.ExecuteReaderAsync(CommandBehavior.SequentialAccess, ct);

        int colCount = reader.FieldCount;
        var colNames = Enumerable.Range(0, colCount).Select(i => reader.GetName(i)).ToArray();
        var colTypes = Enumerable.Range(0, colCount).Select(i => reader.GetFieldType(i)).ToArray();

        while (!ct.IsCancellationRequested)
        {
            var dt = new DataTable();
            for (int i = 0; i < colCount; i++)
                dt.Columns.Add(colNames[i], colTypes[i]);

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
        var enabled = columnMappings.Where(m => m.IsEnabled).ToList();
        using var bulk = new OracleBulkCopy(_connection!)
        {
            DestinationTableName = $"\"{targetSchema.ToUpperInvariant()}\".\"{targetTable.ToUpperInvariant()}\"",
            BatchSize = batch.Rows.Count,
            BulkCopyTimeout = 3600
        };
        foreach (var m in enabled)
            bulk.ColumnMappings.Add(m.SourceColumn, m.TargetColumn.ToUpperInvariant());

        bulk.WriteToServer(batch);
        await Task.CompletedTask;
    }

    public async Task TruncateTableAsync(string schema, string table, CancellationToken ct = default)
    {
        EnsureOpen();
        await using var cmd = new OracleCommand(
            $"TRUNCATE TABLE \"{schema.ToUpperInvariant()}\".\"{table.ToUpperInvariant()}\"", _connection);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task UpsertBatchAsync(
        DataTable batch, string targetSchema, string targetTable,
        IReadOnlyList<ColumnMapping> columnMappings,
        IReadOnlyList<string> primaryKeyColumns, CancellationToken ct = default)
    {
        EnsureOpen();
        var enabled = columnMappings.Where(m => m.IsEnabled).ToList();
        var target = $"\"{targetSchema.ToUpperInvariant()}\".\"{targetTable.ToUpperInvariant()}\"";

        // Oracle MERGE
        var onClause = string.Join(" AND ", primaryKeyColumns.Select(k => $"t.\"{k.ToUpperInvariant()}\" = s.\"{k.ToUpperInvariant()}\""));
        var updateSet = string.Join(", ", enabled
            .Where(m => !primaryKeyColumns.Contains(m.TargetColumn, StringComparer.OrdinalIgnoreCase))
            .Select(m => $"t.\"{m.TargetColumn.ToUpperInvariant()}\" = s.\"{m.TargetColumn.ToUpperInvariant()}\""));
        var insertCols = string.Join(", ", enabled.Select(m => $"\"{m.TargetColumn.ToUpperInvariant()}\""));
        var srcVals = string.Join(", ", enabled.Select(m => $"s.\"{m.TargetColumn.ToUpperInvariant()}\""));

        var sb = new StringBuilder();
        sb.AppendLine($"MERGE INTO {target} t USING (");
        sb.AppendLine("  SELECT " + string.Join(", ", enabled.Select((m, i) => $":{i} AS \"{m.TargetColumn.ToUpperInvariant()}\"")) + " FROM DUAL");
        sb.AppendLine($") s ON ({onClause})");
        if (!string.IsNullOrEmpty(updateSet))
            sb.AppendLine($"WHEN MATCHED THEN UPDATE SET {updateSet}");
        sb.AppendLine($"WHEN NOT MATCHED THEN INSERT ({insertCols}) VALUES ({srcVals})");

        var sql = sb.ToString();

        await using var cmd = new OracleCommand(sql, _connection) { CommandTimeout = 3600, BindByName = false };
        for (int i = 0; i < enabled.Count; i++)
            cmd.Parameters.Add(i.ToString(), DBNull.Value);

        foreach (DataRow row in batch.Rows)
        {
            ct.ThrowIfCancellationRequested();
            for (int i = 0; i < enabled.Count; i++)
            {
                var val = row[enabled[i].SourceColumn];
                cmd.Parameters[i].Value = val is DBNull ? DBNull.Value : val;
            }
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    private void EnsureOpen()
    {
        if (_connection is null || _connection.State != ConnectionState.Open)
            throw new InvalidOperationException("Connection is not open. Call OpenAsync first.");
    }

    private static string BuildColumnList(IReadOnlyList<ColumnMapping> columns)
    {
        var enabled = columns.Where(c => c.IsEnabled).ToList();
        return enabled.Count == 0 ? "*" : string.Join(", ", enabled.Select(c => $"\"{c.SourceColumn.ToUpperInvariant()}\""));
    }

    public ValueTask DisposeAsync()
    {
        _connection?.Dispose();
        return ValueTask.CompletedTask;
    }
}
