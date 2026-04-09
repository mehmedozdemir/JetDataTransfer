using JetDataTransfer.Domain.Enums;

namespace JetDataTransfer.Domain.Interfaces;

public interface IDatabaseProviderFactory
{
    IDatabaseProvider Create(DatabaseType type);
}
