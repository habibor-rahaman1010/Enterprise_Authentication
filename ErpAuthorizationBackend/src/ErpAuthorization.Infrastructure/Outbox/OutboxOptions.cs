namespace ErpAuthorization.Infrastructure.Outbox;

/// <summary>
/// Bound from the "Outbox" configuration section.
/// </summary>
public sealed class OutboxOptions
{
    public const string SectionName = "Outbox";

    /// <summary>After this many failed attempts an event is parked as a dead letter.</summary>
    public int MaxRetries { get; set; } = 8;

    /// <summary>How long a server owns a claimed event before another server may retry it.</summary>
    public int LeaseSeconds { get; set; } = 60;

    /// <summary>Processed events older than this are deleted.</summary>
    public int RetentionDays { get; set; } = 7;

    /// <summary>Dead-letter events older than this are deleted.</summary>
    public int FailedRetentionDays { get; set; } = 30;
}
