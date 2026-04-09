using System.Data;
using System.Runtime.CompilerServices;
using System.Text;
using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Interfaces;
using Npgsql;

namespace JetDataTransfer.Infrastructure.Providers;

public class PostgreSqlProvider : IDatabaseProvider
{
    private NpgsqlConnection? _connection;

    public async Task OpenAsync(string connectionString, CancellationToken ct = default)
    {
        _connection = new NpgsqlConnection(connectionString);
        await _connection.OpenAsync(ct);
    }

    public async Task<bool> TestConnectionAsync(string connectionString, CancellationToken ct = default)
    {
        try
        {
            await using var conn = new NpgsqlConnection(connectionString);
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
            SELECT table_schema, table_name,
                   (SELECT reltuples::bigint FROM pg_class WHERE relname = table_name) AS row_count
            FROM information_schema.tables
            WHERE table_type = 'BASE TABLE'
              AND table_schema NOT IN ('pg_catalog', 'information_schema')
            ORDER BY table_schema, table_name
            """;

        var list = new List<TableInfo>();
        await using var cmd = new NpgsqlCommand(sql, _connection);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            list.Add(new TableInfo(reader.GetString(0), reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetInt64(2)));
        return list;
    }

    public async Task<IReadOnlyList<ColumnInfo>> GetColumnsAsync(string schema, string table, CancellationToken ct = default)
    {
        EnsureOpen();
        const string sql = """
            SELECT c.column_name, c.udt_name,
                   c.character_maximum_length,
                   CASE WHEN c.is_nullable = 'YES' THEN true ELSE false END,
                   CASE WHEN pk.column_name IS NOT NULL THEN true ELSE false END,
                   c.ordinal_position
            FROM information_schema.columns c
            LEFT JOIN (
                SELECT ku.column_name
                FROM information_schema.table_constraints tc
                INNER JOIN information_schema.key_column_usage ku
                    ON tc.constraint_name = ku.constraint_name
                WHERE tc.constraint_type = 'PRIMARY KEY'
                  AND ku.table_schema = @schema AND ku.table_name = @table
            ) pk ON c.column_name = pk.column_name
            WHERE c.table_schema = @schema AND c.table_name = @table
            ORDER BY c.ordinal_position
            """;

        var list = new List<ColumnInfo>();
        await using var cmd = new NpgsqlCommand(sql, _connection);
        cmd.Parameters.AddWithValue("@schema", schema);
        cmd.Parameters.AddWithValue("@table", table);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(new ColumnInfo(
                reader.GetString(0), reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetInt32(2),
                reader.GetBoolean(3), reader.GetBoolean(4),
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
        var sql = $"SELECT {colList} FROM \"{schema}\".\"{table}\"{where}";

        await using var cmd = new NpgsqlCommand(sql, _connection) { CommandTimeout = 3600 };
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
        var cols = string.Join(", ", enabled.Select(m => $"\"{m.TargetColumn}\""));

        await using var writer = await _connection!.BeginBinaryImportAsync(
            $"COPY \"{targetSchema}\".\"{targetTable}\" ({cols}) FROM STDIN (FORMAT BINARY)", ct);

        foreach (DataRow row in batch.Rows)
        {
            ct.ThrowIfCancellationRequested();
            await writer.StartRowAsync(ct);
            foreach (var m in enabled)
            {
                var val = row[m.SourceColumn];
                if (val is DBNull or null)
                    await writer.WriteNullAsync(ct);
                else
                    await writer.WriteAsync(val, ct);
            }
        }

        await writer.CompleteAsync(ct);
    }

    public async Task TruncateTableAsync(string schema, string table, CancellationToken ct = default)
    {
        EnsureOpen();
        await using var cmd = new NpgsqlCommand($"TRUNCATE TABLE \"{schema}\".\"{table}\"", _connection);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task UpsertBatchAsync(
        DataTable batch, string targetSchema, string targetTable,
        IReadOnlyList<ColumnMapping> columnMappings,
        IReadOnlyList<string> primaryKeyColumns, CancellationToken ct = default)
    {
        EnsureOpen();
        var enabled = columnMappings.Where(m => m.IsEnabled).ToList();

        // Build INSERT ... ON CONFLICT DO UPDATE
        var colNames = string.Join(", ", enabled.Select(m => $"\"{m.TargetColumn}\""));
        var paramNames = string.Join(", ", enabled.Select((_, i) => $"@p{i}"));
        var conflictCols = string.Join(", ", primaryKeyColumns.Select(k => $"\"{k}\""));
        var updateSet = string.Join(", ", enabled
            .Where(m => !primaryKeyColumns.Contains(m.TargetColumn))
            .Select(m => $"\"{m.TargetColumn}\" = EXCLUDED.\"{m.TargetColumn}\""));

        var sb = new StringBuilder();
        sb.Append($"INSERT INTO \"{targetSchema}\".\"{targetTable}\" ({colNames}) VALUES ({paramNames})");
        sb.Append($" ON CONFLICT ({conflictCols})");
        sb.Append(string.IsNullOrEmpty(updateSet) ? " DO NOTHING" : $" DO UPDATE SET {updateSet}");

        var sql = sb.ToString();

        await using var cmd = new NpgsqlCommand(sql, _connection) { CommandTimeout = 3600 };
        for (int i = 0; i < enabled.Count; i++)
            cmd.Parameters.Add(new NpgsqlParameter($"@p{i}", DBNull.Value));

        await cmd.PrepareAsync(ct);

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
        return enabled.Count == 0 ? "*" : string.Join(", ", enabled.Select(c => $"\"{c.SourceColumn}\""));
    }

    public ValueTask DisposeAsync()
    {
        _connection?.Dispose();
        return ValueTask.CompletedTask;
    }
}
