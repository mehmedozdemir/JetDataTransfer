using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Interfaces;

namespace JetDataTransfer.Application.Services;

/// <summary>
/// Provides schema discovery helpers used by the UI wizard (table list, column list, connection test).
/// </summary>
public class SchemaDiscoveryService
{
    private readonly IDatabaseProviderFactory _factory;
    private readonly ICredentialProtector _protector;

    public SchemaDiscoveryService(IDatabaseProviderFactory factory, ICredentialProtector protector)
    {
        _factory = factory;
        _protector = protector;
    }

    public async Task<bool> TestConnectionAsync(ConnectionProfile profile, CancellationToken ct = default)
    {
        var connStr = _protector.Decrypt(profile.EncryptedConnectionString);
        var provider = _factory.Create(profile.DatabaseType);
        await using var _ = provider;
        return await provider.TestConnectionAsync(connStr, ct);
    }

    public async Task<IReadOnlyList<TableInfo>> GetTablesAsync(ConnectionProfile profile, CancellationToken ct = default)
    {
        var connStr = _protector.Decrypt(profile.EncryptedConnectionString);
        await using var provider = _factory.Create(profile.DatabaseType);
        await provider.OpenAsync(connStr, ct);
        return await provider.GetTablesAsync(ct);
    }

    public async Task<IReadOnlyList<ColumnInfo>> GetColumnsAsync(
        ConnectionProfile profile, string schema, string table, CancellationToken ct = default)
    {
        var connStr = _protector.Decrypt(profile.EncryptedConnectionString);
        await using var provider = _factory.Create(profile.DatabaseType);
        await provider.OpenAsync(connStr, ct);
        return await provider.GetColumnsAsync(schema, table, ct);
    }
}
