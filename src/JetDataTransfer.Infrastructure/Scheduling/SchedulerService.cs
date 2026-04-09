using JetDataTransfer.Domain.Entities;
using Quartz;
using Quartz.Impl;

namespace JetDataTransfer.Infrastructure.Scheduling;

public class SchedulerService
{
    private IScheduler? _scheduler;

    public async Task StartAsync(CancellationToken ct = default)
    {
        var factory = new StdSchedulerFactory();
        _scheduler = await factory.GetScheduler(ct);
        await _scheduler.Start(ct);
    }

    public async Task StopAsync(CancellationToken ct = default)
    {
        if (_scheduler is not null)
            await _scheduler.Shutdown(waitForJobsToComplete: true, ct);
    }

    public async Task ScheduleJobAsync(TransferJob job, CancellationToken ct = default)
    {
        if (_scheduler is null || string.IsNullOrEmpty(job.CronExpression)) return;

        var jobDetail = JobBuilder.Create<TransferQuartzJob>()
            .WithIdentity(job.Id.ToString(), "transfers")
            .UsingJobData(TransferQuartzJob.JobIdKey, job.Id.ToString())
            .Build();

        var trigger = TriggerBuilder.Create()
            .WithIdentity($"{job.Id}-trigger", "transfers")
            .WithCronSchedule(job.CronExpression)
            .Build();

        if (await _scheduler.CheckExists(jobDetail.Key, ct))
            await _scheduler.DeleteJob(jobDetail.Key, ct);

        await _scheduler.ScheduleJob(jobDetail, trigger, ct);
    }

    public async Task UnscheduleJobAsync(Guid jobId, CancellationToken ct = default)
    {
        if (_scheduler is null) return;
        var key = new JobKey(jobId.ToString(), "transfers");
        if (await _scheduler.CheckExists(key, ct))
            await _scheduler.DeleteJob(key, ct);
    }

    public async Task<IReadOnlyList<ScheduledJobInfo>> GetScheduledJobsAsync(CancellationToken ct = default)
    {
        if (_scheduler is null) return Array.Empty<ScheduledJobInfo>();

        var result = new List<ScheduledJobInfo>();
        var keys = await _scheduler.GetJobKeys(Quartz.Impl.Matchers.GroupMatcher<JobKey>.AnyGroup(), ct);
        foreach (var key in keys)
        {
            var triggers = await _scheduler.GetTriggersOfJob(key, ct);
            foreach (var trigger in triggers)
            {
                result.Add(new ScheduledJobInfo(
                    Guid.Parse(key.Name),
                    trigger.GetPreviousFireTimeUtc()?.UtcDateTime,
                    trigger.GetNextFireTimeUtc()?.UtcDateTime));
            }
        }
        return result;
    }
}

public record ScheduledJobInfo(Guid JobId, DateTime? LastFired, DateTime? NextFire);
