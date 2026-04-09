using JetDataTransfer.Domain.Enums;
using JetDataTransfer.Domain.Interfaces;

namespace JetDataTransfer.Infrastructure.Providers;

public class DatabaseProviderFactory : IDatabaseProviderFactory
{
    public IDatabaseProvider Create(DatabaseType type) => type switch
    {
        DatabaseType.SqlServer  => new MssqlProvider(),
        DatabaseType.PostgreSql => new PostgreSqlProvider(),
        DatabaseType.Oracle     => new OracleProvider(),
        _ => throw new NotSupportedException($"Database type '{type}' is not supported.")
    };
}
