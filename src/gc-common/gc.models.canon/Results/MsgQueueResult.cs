namespace gc.models.canon.results;

public class MsgQueueResult<T>
{
    public T? Data { get; set; }
    public string MessageId { get; set; } = string.Empty;
    public string PopReceipt { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool HasError { get; set; }
    public List<string> Messages { get; set; } = [];

    public static MsgQueueResult<T> Create(T? data, string messageId, string popReceipt,
        string status, bool hasError = false, List<string>? messages = null)
    {
        return new MsgQueueResult<T>
        {
            Status = status,
            HasError = hasError,
            Messages = messages ?? [],
            Data = data,
            MessageId = messageId,
            PopReceipt = popReceipt
        };
    }
}
