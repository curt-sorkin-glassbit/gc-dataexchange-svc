using System.Text.Json.Serialization;

namespace gc.app.models.famous;

public class NABCOpenInventoryLine
{
    public string Marketer { get; set; } = "";
    [JsonIgnore]
    public string? Commodity { get; set; }
    public string? Variety { get; set; }
    public string? Grow_Method { get; set; }
    public string? Grow_State { get; set; }
    public string? Grow_Country { get; set; }
    public string? Pack_Size { get; set; }
    public DateTime? Pack_Date { get; set; }
    public DateTime? Receipt_Date { get; set; }
    public int? Volume_LB { get; set; }
}
