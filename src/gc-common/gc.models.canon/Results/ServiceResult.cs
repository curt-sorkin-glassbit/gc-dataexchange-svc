namespace gc.models.canon.results;

public class ServiceResult
{
    public required string ResultType { get; set; }
    public required string ResultDateTime { get; set; }
    public required string HttpCode { get; set; }
    public required List<string> Messages { get; set; }

    public static ServiceResult Create(string resultType, string resultDateTime, string httpCode, List<string> messages)
    {
        return new ServiceResult
        {
            ResultType = resultType,
            ResultDateTime = resultDateTime,
            HttpCode = httpCode,
            Messages = messages
        };
    }

    public bool IsSuccessful()
    {
        return HttpCode.ToLower() switch
        {
            "ok" or "200" or "202" or "created" or "posted" => true,
            _ => false
        };
    }
}
