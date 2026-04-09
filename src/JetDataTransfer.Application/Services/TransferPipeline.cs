using System.Data;
using System.Threading.Channels;
using JetDataTransfer.Application.Models;
using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Enums;
using JetDataTransfer.Domain.Interfaces;

namespace JetDataTransfer.Application.Services;

/// <summary>
/// Orchestrates a single table transfer using a producer/consumer Channel:
///   - Producer: reads batches from source via IDatabaseProvider
///   - Consumer: writes each batch to target via IDatabaseProvider
/// </summary>
public class TransferPipeline
{
    private const int ChannelCapacity = 4; // max in-flight batches

    public async Task<TableTransferResult> RunAsync(
        IDatabaseProvider source,
        IDatabaseProvider target,
        TableMapping tableMapping,
        ConflictStrategy conflictStrategy,
        int batchSize,
        IReadOnlyList<string> primaryKeyColumns,
        IProgress<TransferProgress>? progress,
        CancellationToken ct = default)
    {
        var runId = Guid.NewGuid();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        long rowsRead = 0, rowsWritten = 0;
        string? error = null;

        var channel = Channel.CreateBounded<DataTable>(new BoundedChannelOptions(ChannelCapacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = true
        });

        var enabledColumns = tableMapping.ColumnMappings
            .Where(c => c.IsEnabled)
            .OrderBy(c => c.Order)
            .ToList();

        // Truncate before streaming if Overwrite strategy
        if (conflictStrategy == ConflictStrategy.Overwrite)
            await target.TruncateTableAsync(tableMapping.TargetSchema, tableMapping.TargetTable, ct);

        // Producer
        var producer = Task.Run(async () =>
        {
            try
            {
                await foreach (var batch in source.ReadBatchesAsync(
                    tableMapping.SourceSchema, tableMapping.SourceTable,
                    enabledColumns, tableMapping.WhereFilter, batchSize, ct))
                {
                    rowsRead += batch.Rows.Count;
                    await channel.Writer.WriteAsync(batch, ct);
                }
            }
            finally
            {
                channel.Writer.Complete();
            }
        }, ct);

        // Consumer
        var consumer = Task.Run(async () =>
        {
            await foreach (var batch in channel.Reader.ReadAllAsync(ct))
            {
                switch (conflictStrategy)
                {
                    case ConflictStrategy.Insert:
                    case ConflictStrategy.Overwrite:
                        await target.BulkWriteAsync(batch,
                            tableMapping.TargetSchema, tableMapping.TargetTable,
                            enabledColumns, ct);
                        break;
                    case ConflictStrategy.Upsert:
                        await target.UpsertBatchAsync(batch,
                            tableMapping.TargetSchema, tableMapping.TargetTable,
                            enabledColumns, primaryKeyColumns, ct);
                        break;
                }

                rowsWritten += batch.Rows.Count;

                // Report progress
                if (progress is not null)
                {
                    var elapsed = sw.Elapsed;
                    var rps = elapsed.TotalSeconds > 0 ? rowsWritten / elapsed.TotalSeconds : 0;
                    progress.Report(new TransferProgress(
                        runId,
                        $"{tableMapping.SourceSchema}.{tableMapping.SourceTable}",
                        rowsRead, rowsWritten, -1, rps,
                        rps * 0 /* bytes unknown here, filled by caller */,
                        elapsed, null, "Writing"));
                }
            }
        }, ct);

        try
        {
            await Task.WhenAll(producer, consumer);
        }
        catch (OperationCanceledException)
        {
            error = "Transfer was cancelled.";
        }
        catch (Exception ex)
        {
            error = ex.Message;
        }

        return new TableTransferResult(
            tableMapping.SourceSchema, tableMapping.SourceTable,
            rowsRead, rowsWritten, sw.Elapsed, error);
    }
}
