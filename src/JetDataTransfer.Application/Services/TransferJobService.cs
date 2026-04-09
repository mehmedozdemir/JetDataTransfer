using JetDataTransfer.Application.Models;
using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Enums;
using JetDataTransfer.Domain.Interfaces;
using Serilog;
using System.Text.Json;

namespace JetDataTransfer.Application.Services;

public class TransferJobService
{
    private readonly IDatabaseProviderFactory _factory;
    private readonly ICredentialProtector _protector;
    private readonly ITransferHistoryRepository _historyRepo;
    private readonly ITransferJobRepository _jobRepo;
    private readonly TransferPipeline _pipeline;
    private readonly ILogger _logger;

    public TransferJobService(
        IDatabaseProviderFactory factory,
        ICredentialProtector protector,
        ITransferHistoryRepository historyRepo,
        ITransferJobRepository jobRepo,
        TransferPipeline pipeline)
    {
        _factory = factory;
        _protector = protector;
        _historyRepo = historyRepo;
        _jobRepo = jobRepo;
        _pipeline = pipeline;
        _logger = Log.ForContext<TransferJobService>();
    }

    public async Task<TransferHistory> ExecuteAsync(
        TransferJob job,
        IProgress<TransferProgress>? progress = null,
        CancellationToken ct = default)
    {
        var history = new TransferHistory
        {
            TransferJobId = job.Id,
            Status = TransferStatus.Running,
            StartedAt = DateTime.UtcNow
        };
        await _historyRepo.AddAsync(history, ct);

        var tableResults = new List<TableTransferResult>();
        var overallSw = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            var sourceConnStr = _protector.Decrypt(job.SourceConnection.EncryptedConnectionString);
            var targetConnStr = _protector.Decrypt(job.TargetConnection.EncryptedConnectionString);

            await using var sourceProvider = _factory.Create(job.SourceConnection.DatabaseType);
            await using var targetProvider = _factory.Create(job.TargetConnection.DatabaseType);

            await sourceProvider.OpenAsync(sourceConnStr, ct);
            await targetProvider.OpenAsync(targetConnStr, ct);

            foreach (var tableMapping in job.TableMappings.OrderBy(t => t.Order))
            {
                ct.ThrowIfCancellationRequested();
                _logger.Information("Starting table {Schema}.{Table}", tableMapping.SourceSchema, tableMapping.SourceTable);

                // Discover primary keys for UPSERT
                IReadOnlyList<string> pks = Array.Empty<string>();
                if (job.ConflictStrategy == ConflictStrategy.Upsert)
                {
                    var cols = await sourceProvider.GetColumnsAsync(tableMapping.SourceSchema, tableMapping.SourceTable, ct);
                    pks = cols.Where(c => c.IsPrimaryKey).Select(c => c.Name).ToList();
                }

                var result = await _pipeline.RunAsync(
                    sourceProvider, targetProvider,
                    tableMapping, job.ConflictStrategy, job.BatchSize,
                    pks, progress, ct);

                tableResults.Add(result);

                if (!result.Success)
                    _logger.Error("Table {Table} failed: {Error}", tableMapping.SourceTable, result.ErrorMessage);
                else
                    _logger.Information("Table {Table} complete: {Rows} rows in {Duration}", tableMapping.SourceTable, result.RowsWritten, result.Duration);
            }

            history.Status = tableResults.All(r => r.Success) ? TransferStatus.Completed : TransferStatus.Failed;
        }
        catch (OperationCanceledException)
        {
            history.Status = TransferStatus.Cancelled;
            history.ErrorMessage = "Cancelled by user.";
            _logger.Warning("Job {JobId} was cancelled.", job.Id);
        }
        catch (Exception ex)
        {
            history.Status = TransferStatus.Failed;
            history.ErrorMessage = ex.Message;
            _logger.Error(ex, "Job {JobId} failed.", job.Id);
        }
        finally
        {
            history.CompletedAt = DateTime.UtcNow;
            history.TotalRowsRead = tableResults.Sum(r => r.RowsRead);
            history.TotalRowsWritten = tableResults.Sum(r => r.RowsWritten);
            history.AverageRowsPerSecond = overallSw.Elapsed.TotalSeconds > 0
                ? history.TotalRowsWritten / overallSw.Elapsed.TotalSeconds
                : 0;
            history.TableSummaryJson = JsonSerializer.Serialize(tableResults);
            await _historyRepo.UpdateAsync(history, CancellationToken.None);

            job.LastRunAt = DateTime.UtcNow;
            await _jobRepo.UpdateAsync(job, CancellationToken.None);
        }

        return history;
    }
}
