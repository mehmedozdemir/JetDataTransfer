using JetDataTransfer.Domain.Enums;

namespace JetDataTransfer.Domain.Entities;

public class ConnectionProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public DatabaseType DatabaseType { get; set; }

    /// <summary>Connection string — stored encrypted at rest via DPAPI.</summary>
    public string EncryptedConnectionString { get; set; } = string.Empty;

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public string DatabaseName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastTestedAt { get; set; }
    public bool LastTestSucceeded { get; set; }

    public ICollection<TransferJob> SourceJobs { get; set; } = new List<TransferJob>();
    public ICollection<TransferJob> TargetJobs { get; set; } = new List<TransferJob>();
}
