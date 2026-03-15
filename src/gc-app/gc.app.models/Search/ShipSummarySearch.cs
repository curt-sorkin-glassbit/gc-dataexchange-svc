namespace gc.app.models.search;

public class ShipSummarySearch
{
    public int MaxCount { get; set; } = 0;
    public string OrderId { get; set; } = "";
    public string Commodity { get; set; } = "";
    public string ShipDateStart { get; set; } = "";
    public string ShipDateEnd { get; set; } = "";
}
