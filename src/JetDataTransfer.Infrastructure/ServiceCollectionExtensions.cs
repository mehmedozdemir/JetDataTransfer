using JetDataTransfer.Application.Services;
using JetDataTransfer.Domain.Interfaces;
using JetDataTransfer.Infrastructure.Data;
using JetDataTransfer.Infrastructure.Providers;
using JetDataTransfer.Infrastructure.Repositories;
using JetDataTransfer.Infrastructure.Scheduling;
using JetDataTransfer.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Quartz;
using System.Runtime.Versioning;

namespace JetDataTransfer.Infrastructure;

public static class ServiceCollectionExtensions
{
    [SupportedOSPlatform("windows")]
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string dbPath)
    {
        // SQLite local database
        services.AddDbContext<AppDbContext>(opts =>
            opts.UseSqlite($"Data Source={dbPath}"));

        // Repositories
        services.AddScoped<IConnectionProfileRepository, ConnectionProfileRepository>();
        services.AddScoped<ITransferJobRepository, TransferJobRepository>();
        services.AddScoped<ITransferHistoryRepository, TransferHistoryRepository>();

        // Provider factory
        services.AddSingleton<IDatabaseProviderFactory, DatabaseProviderFactory>();

        // Credential protector (DPAPI)
        services.AddSingleton<ICredentialProtector, CredentialProtector>();

        // Scheduler
        services.AddSingleton<SchedulerService>();

        // Quartz
        services.AddQuartz();

        return services;
    }

    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<TransferPipeline>();
        services.AddScoped<TransferJobService>();
        services.AddScoped<SchemaDiscoveryService>();
        services.AddScoped<ColumnMappingService>();
        return services;
    }
}
