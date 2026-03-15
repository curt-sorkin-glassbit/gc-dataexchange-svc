using gc.api.common.extensions;
using gc.app.interfaces;
using gc.app.models.famous;
using gc.app.models.search;
using gc.models.canon.results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace gc_dataexchange_api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NabcController : ControllerBase
{
    private readonly IWmsHistoryProvider _historyProvider;
    private readonly ILogger<NabcController> _logger;

    public NabcController(IWmsHistoryProvider historyProvider, ILogger<NabcController> logger)
    {
        _historyProvider = historyProvider;
        _logger = logger;
    }

    // ── Read endpoints (use east read replica via provider) ──────────────────

    [HttpGet("gcid/{gcid}/app/{app}/datawarehouse/openinventory")]
    [Authorize(Policy = "NabcDataClient")]
    public async Task<ActionResult<ServiceDataResult<List<NABCOpenInventoryLine>>>> GetOpenInventoryLines(
        string gcid, string app,
        [FromQuery] int maxcount = 10000)
    {
        _logger.LogInformation("NABC open inventory requested: gcid={Gcid}, app={App}", gcid, app);
        var search = new OpenInventorySearch { MaxCount = maxcount };
        var result = await _historyProvider.FetchInventoryHistoryLines(gcid, search);
        return result.ToActionServiceDataResult("Failed to fetch open inventory.");
    }

    [HttpGet("gcid/{gcid}/app/{app}/datawarehouse/shipsummary")]
    [Authorize(Policy = "NabcDataClient")]
    public async Task<ActionResult<ServiceDataResult<List<NABCShipSummaryLine>>>> GetShipSummaryLines(
        string gcid, string app,
        [FromQuery] int maxcount = 0,
        [FromQuery] string? orderid = null,
        [FromQuery] string? startdate = null,
        [FromQuery] string? enddate = null)
    {
        _logger.LogInformation("NABC ship summary requested: gcid={Gcid}, app={App}", gcid, app);
        var search = new ShipSummarySearch();
        if (maxcount > 0) search.MaxCount = maxcount;
        if (!string.IsNullOrEmpty(orderid)) search.OrderId = orderid;
        if (!string.IsNullOrEmpty(startdate)) search.ShipDateStart = startdate;
        if (!string.IsNullOrEmpty(enddate)) search.ShipDateEnd = enddate;
        var result = await _historyProvider.FetchShipmentHistoryLines(gcid, search);
        return result.ToActionServiceDataResult("Failed to fetch ship summary.");
    }

    [HttpGet("gcid/{gcid}/app/{app}/valuereplacementfilter/filtertype/{filterType}")]
    [Authorize(Policy = "NabcFilterClient")]
    public async Task<ActionResult<ServiceDataResult<ValueReplacementFilter>>> GetValueReplacementFilter(
        string gcid, string app, string filterType)
    {
        _logger.LogInformation("NABC replacement filter requested: gcid={Gcid}, app={App}, filter={FilterType}", gcid, app, filterType);
        var result = await _historyProvider.FetchValueReplacementFilter(gcid, filterType);
        return result.ToActionServiceDataResult("Failed to fetch replacement filter.");
    }

    // ── Write endpoints (clientbridge adapter posts daily snapshots) ─────────

    [HttpPost("gcid/{gcid}/app/{app}/datawarehouse/shipsummarylist")]
    [Authorize(Policy = "AdapterDataService")]
    public async Task<ActionResult<ServiceResult>> PostShipmentSummary(
        string gcid, string app, [FromBody] List<NABCShipSummaryLine> shipLines)
    {
        _logger.LogInformation("NABC ship summary POST: gcid={Gcid}, app={App}, lines={Count}", gcid, app, shipLines.Count);
        var result = await _historyProvider.PostShipmentHistoryUpdate(gcid, shipLines, DateTime.Now);
        return result.ToActionServiceResult("Failed to update shipment data.");
    }

    [HttpPost("gcid/{gcid}/app/{app}/datawarehouse/openinventorylist")]
    [Authorize(Policy = "AdapterDataService")]
    public async Task<ActionResult<ServiceResult>> PostOpenInventory(
        string gcid, string app, [FromBody] List<NABCOpenInventoryLine> invLines)
    {
        _logger.LogInformation("NABC open inventory POST: gcid={Gcid}, app={App}, lines={Count}", gcid, app, invLines.Count);
        var result = await _historyProvider.PostInventoryHistoryUpdate(gcid, invLines, DateTime.Now);
        return result.ToActionServiceResult("Failed to update inventory data.");
    }

    [HttpPost("gcid/{gcid}/app/{app}/valuereplacementfilterupdate")]
    [Authorize(Policy = "NabcFilterClient")]
    public async Task<ActionResult<ServiceResult>> PostValueReplacementFilter(
        string gcid, string app, [FromBody] ValueReplacementFilter filter)
    {
        _logger.LogInformation("NABC replacement filter POST: gcid={Gcid}, app={App}, filter={Title}", gcid, app, filter.Title);
        var result = await _historyProvider.PostValueReplacementFilter(gcid, filter, DateTime.Now);
        return result.ToActionServiceResult("Failed to update replacement filter.");
    }

    // ── Health/ping ─────────────────────────────────────────────────────────

    [HttpGet("ping")]
    [Authorize(Policy = "NabcDataClient")]
    public ActionResult<string> Ping()
    {
        _logger.LogInformation("Data Exchange API pinged");
        return Ok("Ping! Data Exchange API is alive.");
    }
}
