namespace gc.models.canon.telemetry;

public class TelemetryEntry
{
    public string Timestamp { get; set; } = "";
    public string Message { get; set; } = "";
    public string SeverityLevel { get; set; } = "";
    public string? OperationId { get; set; }
    public string? OperationName { get; set; }
    public Dictionary<string, string> CustomDimensions { get; set; } = new();
}
