using JetDataTransfer.Application.Services;
using JetDataTransfer.Domain.Interfaces;
using Quartz;

namespace JetDataTransfer.Infrastructure.Scheduling;

/// <summary>
/// Quartz IJob that executes a TransferJob by its Guid stored in JobDataMap.
/// </summary>
[DisallowConcurrentExecution]
public class TransferQuartzJob : IJob
{
    private readonly TransferJobService _transferJobService;
    private readonly ITransferJobRepository _jobRepo;

    public const string JobIdKey = "TransferJobId";

    public TransferQuartzJob(TransferJobService transferJobService, ITransferJobRepository jobRepo)
    {
        _transferJobService = transferJobService;
        _jobRepo = jobRepo;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        var cts = context.CancellationToken;
        if (!context.JobDetail.JobDataMap.TryGetValue(JobIdKey, out var idObj) ||
            !Guid.TryParse(idObj?.ToString(), out var jobId))
            return;

        var job = await _jobRepo.GetByIdAsync(jobId, cts);
        if (job is null || !job.IsEnabled) return;

        await _transferJobService.ExecuteAsync(job, progress: null, cts);
    }
}
