namespace gc.models.canon.telemetry;

/// <summary>
/// Represents a health heartbeat from a clientbridge instance,
/// parsed from Application Insights customDimensions.
/// </summary>
public class HeartbeatEntry
{
    public string SiteId { get; set; } = "";
    public string MachineName { get; set; } = "";
    public string Status { get; set; } = "Healthy";
    public long MemoryMb { get; set; }
    public long MemoryThresholdMb { get; set; }
    public double UptimeMinutes { get; set; }
    public string Version { get; set; } = "";
    public string Timestamp { get; set; } = "";
}
