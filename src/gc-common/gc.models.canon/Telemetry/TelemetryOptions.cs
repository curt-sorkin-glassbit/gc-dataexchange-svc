namespace gc.models.canon.telemetry;

public class AzureMonitorOptions
{
    public string ConnectionString { get; set; } = "";
    public string AppId { get; set; } = "";
    public string ApiKey { get; set; } = "";
    /// <summary>
    /// When set, telemetry queries filter to this cloud role name (service.name in OpenTelemetry).
    /// Leave empty to return data from all services in the Application Insights resource.
    /// </summary>
    public string CloudRoleName { get; set; } = "";
}
