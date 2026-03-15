namespace gc.app.models.famous;

public class NABCShipSummaryLine
{
    public string? OrderId { get; set; }
    public string? Marketer { get; set; }
    public int? Volume_LB { get; set; }
    public decimal? Total_Dollars { get; set; }
    public string? Gtin { get; set; }
    public string? Variety { get; set; }
    public string? Grow_Method { get; set; }
    public string? Grow_State { get; set; }
    public string? Grow_Country { get; set; }
    public string? Pack_Size { get; set; }
    public string? Customer_Type { get; set; }
    public string? Customer_Name { get; set; }
    public string? Destination_Country { get; set; }
    public string? Destination_State { get; set; }
    public string? Destination_ZipCode { get; set; }
    public DateTime Ship_Date { get; set; }
    public DateTime Pack_Date { get; set; }
    public DateTime Receipt_Date { get; set; }
    public decimal Truck_Charges { get; set; }
    public string Pas { get; set; } = "";
}
