namespace gc.app.models.options;

public class DbConnectionOptions
{
    /// <summary>
    /// Write connection string — points to west (primary) database.
    /// </summary>
    public string? MraDb { get; set; }

    /// <summary>
    /// Read-only connection string — points to east (read replica) database.
    /// </summary>
    public string? MraDbReadOnly { get; set; }
}
