using Microsoft.AspNetCore.Mvc;
using gc.models.canon.results;

namespace gc.api.common.extensions;

public static class ResultExtensions
{
    /// <summary>
    /// Converts a DbResult to an ActionResult with consistent HTTP semantics:
    ///   - IsRecordNotFound → 404 NotFoundObjectResult (ServiceDataResult)
    ///   - HasError (other)  → throws ApplicationException (caught by global handler → 500 + traceId)
    ///   - Success           → 200 OkObjectResult (ServiceDataResult)
    /// </summary>
    public static ActionResult<ServiceDataResult<T>> ToActionServiceDataResult<T>(
        this DbResult<T> dbResult,
        string errorMsg = "",
        string successMsg = "")
    {
        var msgs = dbResult.Messages ?? [];
        if (dbResult.HasError)
        {
            if (!string.IsNullOrEmpty(errorMsg)) msgs.Insert(0, errorMsg);
            if (dbResult.IsRecordNotFound)
                return new NotFoundObjectResult(ServiceDataResult<T>.Create(
                    typeof(T).Name, DateTime.UtcNow.ToString("o"), "404", msgs, default!, isRecordNotFound: true));
            throw new ApplicationException(string.Join(". ", msgs));
        }

        if (!string.IsNullOrEmpty(successMsg)) msgs.Insert(0, successMsg);
        return new OkObjectResult(ServiceDataResult<T>.Create(
            typeof(T).Name, DateTime.UtcNow.ToString("o"), "200", msgs, dbResult.Data!));
    }

    /// <summary>
    /// Converts a DbResult to an ActionResult for mutation operations (no data payload):
    ///   - HasError → throws ApplicationException (caught by global handler → 500 + traceId)
    ///   - Success  → 200 OkObjectResult (ServiceResult)
    /// Note: IsRecordNotFound on a mutation is treated as an error (throw).
    /// </summary>
    public static ActionResult<ServiceResult> ToActionServiceResult(
        this DbResult<object> dbResult,
        string errorMsg = "",
        string successMsg = "")
    {
        var msgs = dbResult.Messages ?? [];
        if (dbResult.HasError)
        {
            if (!string.IsNullOrEmpty(errorMsg)) msgs.Insert(0, errorMsg);
            throw new ApplicationException(string.Join(". ", msgs));
        }

        if (!string.IsNullOrEmpty(successMsg)) msgs.Insert(0, successMsg);
        return new OkObjectResult(ServiceResult.Create(
            "ServiceResult", DateTime.UtcNow.ToString("o"), "200", msgs));
    }

    /// <summary>
    /// Generic overload for mutation operations that return DbResult with any T (e.g. DbResult&lt;string&gt;, DbResult&lt;int&gt;).
    /// </summary>
    public static ActionResult<ServiceResult> ToActionServiceResult<T>(
        this DbResult<T> dbResult,
        string errorMsg = "",
        string successMsg = "")
    {
        var msgs = dbResult.Messages ?? [];
        if (dbResult.HasError)
        {
            if (!string.IsNullOrEmpty(errorMsg)) msgs.Insert(0, errorMsg);
            throw new ApplicationException(string.Join(". ", msgs));
        }

        if (!string.IsNullOrEmpty(successMsg)) msgs.Insert(0, successMsg);
        return new OkObjectResult(ServiceResult.Create(
            "ServiceResult", DateTime.UtcNow.ToString("o"), "200", msgs));
    }
}
