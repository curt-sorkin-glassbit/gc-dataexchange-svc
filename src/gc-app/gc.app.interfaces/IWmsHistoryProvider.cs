using gc.models.canon.results;
using gc.app.models.search;
using gc.app.models.famous;

namespace gc.app.interfaces;

public interface IWmsHistoryProvider
{
    Task<DbResult<List<NABCOpenInventoryLine>>> FetchInventoryHistoryLines(string gcid, OpenInventorySearch search);
    Task<DbResult<string>> PostInventoryHistoryUpdate(string gcid, List<NABCOpenInventoryLine> lines, DateTime refreshDateTime, string commodity = "");
    Task<DbResult<List<NABCShipSummaryLine>>> FetchShipmentHistoryLines(string gcid, ShipSummarySearch search);
    Task<DbResult<string>> PostShipmentHistoryUpdate(string gcid, List<NABCShipSummaryLine> lines, DateTime refreshDateTime, string commodity = "");

    Task<DbResult<ValueReplacementFilter>> FetchValueReplacementFilter(string gcid, string filterType);
    Task<DbResult<string>> PostValueReplacementFilter(string gcid, ValueReplacementFilter filter, DateTime refreshDateTime);
}
