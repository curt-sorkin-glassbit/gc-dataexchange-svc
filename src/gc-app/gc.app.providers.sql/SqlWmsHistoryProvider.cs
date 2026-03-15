using System.Text;
using System.Text.Json;
using Dapper;
using gc.app.interfaces;
using gc.app.models.famous;
using gc.app.models.options;
using gc.app.models.search;
using gc.models.canon.results;
using Microsoft.Data.SqlClient;

namespace gc.app.providers.sql;

public class SqlWmsHistoryProvider : IWmsHistoryProvider
{
    private readonly string _readConnString;
    private readonly string _writeConnString;

    public SqlWmsHistoryProvider(DbConnectionOptions connOptions)
    {
        _writeConnString = connOptions.MraDb
            ?? throw new InvalidOperationException("MraDb connection string not configured");
        _readConnString = connOptions.MraDbReadOnly ?? _writeConnString;
    }

    // ── Inventory History ────────────────────────────────────────────────────

    public async Task<DbResult<List<NABCOpenInventoryLine>>> FetchInventoryHistoryLines(string gcid, OpenInventorySearch search)
    {
        var sql = new StringBuilder("SELECT ");
        if (search.MaxCount > 0)
            sql.Append($" TOP {search.MaxCount} ");
        sql.Append(" snapshot FROM [dataexchange].InventoryHistory WHERE gcid=@gcid ");

        var dp = new DynamicParameters();
        dp.Add("gcid", gcid);

        if (!string.IsNullOrEmpty(search.Commodity))
        {
            sql.Append(" AND commodity=@commodity ");
            dp.Add("commodity", search.Commodity);
        }

        return await FetchSnapshotList<NABCOpenInventoryLine>(sql.ToString(), dp, useReadReplica: true);
    }

    public async Task<DbResult<string>> PostInventoryHistoryUpdate(string gcid, List<NABCOpenInventoryLine> lines, DateTime refreshDateTime, string commodity = "")
    {
        try
        {
            using var conn = new SqlConnection(_writeConnString);
            await conn.OpenAsync();
            using var txn = conn.BeginTransaction();

            // Delete existing rows
            var deleteSql = new StringBuilder("DELETE FROM [dataexchange].InventoryHistory WHERE gcid=@gcid ");
            var deleteParams = new DynamicParameters();
            deleteParams.Add("gcid", gcid);
            if (!string.IsNullOrEmpty(commodity))
            {
                deleteSql.Append(" AND commodity=@commodity");
                deleteParams.Add("commodity", commodity);
            }
            await conn.ExecuteAsync(deleteSql.ToString(), deleteParams, txn);

            // Insert new rows
            const string insertSql = """
                INSERT INTO [dataexchange].InventoryHistory
                    (gcid, lastUpdated, [lastUpdatedTimezone-offset], lastUpdatedTicks,
                     inventoryDate, commodity,
                     modelVersion, storageFormat, storageSchema, snapHash, snapshot)
                VALUES
                    (@gcid, @lastUpdated, @lastUpdatedTzOffset, @lastUpdatedTicks,
                     @inventoryDate, @commodity,
                     @modelVersion, @storageFormat, @storageSchema, @snapHash, @snapshot)
                """;

            foreach (var line in lines)
            {
                await conn.ExecuteAsync(insertSql, new
                {
                    gcid,
                    lastUpdated = refreshDateTime,
                    lastUpdatedTzOffset = refreshDateTime.ToString("o"),
                    lastUpdatedTicks = refreshDateTime.Ticks,
                    inventoryDate = refreshDateTime,
                    commodity = string.IsNullOrEmpty(line.Commodity) ? commodity : line.Commodity,
                    modelVersion = "1.0.0",
                    storageFormat = "json",
                    storageSchema = nameof(NABCOpenInventoryLine),
                    snapHash = "",
                    snapshot = JsonSerializer.Serialize(line)
                }, txn);
            }

            txn.Commit();
            return DbResult<string>.Create("Ok", "Ok", messages: [$"{lines.Count} lines updated."]);
        }
        catch (Exception ex)
        {
            return DbResult<string>.Create("", "Error", true, [ex.Message]);
        }
    }

    // ── Shipment History ─────────────────────────────────────────────────────

    public async Task<DbResult<List<NABCShipSummaryLine>>> FetchShipmentHistoryLines(string gcid, ShipSummarySearch search)
    {
        var sql = new StringBuilder("SELECT ");
        if (search.MaxCount > 0)
            sql.Append($" TOP {search.MaxCount} ");
        sql.Append(" snapshot FROM [dataexchange].ShipmentHistory WHERE gcid=@gcid ");

        var dp = new DynamicParameters();
        dp.Add("gcid", gcid);

        if (!string.IsNullOrEmpty(search.Commodity))
        {
            sql.Append(" AND commodity=@commodity ");
            dp.Add("commodity", search.Commodity);
        }
        if (!string.IsNullOrEmpty(search.ShipDateStart))
        {
            sql.Append(" AND shipmentDate>=@shipStartDate ");
            dp.Add("shipStartDate", search.ShipDateStart);
        }
        if (!string.IsNullOrEmpty(search.ShipDateEnd))
        {
            sql.Append(" AND shipmentDate<=@shipEndDate ");
            dp.Add("shipEndDate", search.ShipDateEnd);
        }

        return await FetchSnapshotList<NABCShipSummaryLine>(sql.ToString(), dp, useReadReplica: true);
    }

    public async Task<DbResult<string>> PostShipmentHistoryUpdate(string gcid, List<NABCShipSummaryLine> lines, DateTime refreshDateTime, string commodity = "")
    {
        try
        {
            using var conn = new SqlConnection(_writeConnString);
            await conn.OpenAsync();
            using var txn = conn.BeginTransaction();

            // Delete existing rows for this date
            var deleteSql = new StringBuilder("DELETE FROM [dataexchange].ShipmentHistory WHERE gcid=@gcid AND shipmentDate=@shipmentDate ");
            var deleteParams = new DynamicParameters();
            deleteParams.Add("gcid", gcid);
            deleteParams.Add("shipmentDate", refreshDateTime);
            if (!string.IsNullOrEmpty(commodity))
            {
                deleteSql.Append(" AND commodity=@commodity");
                deleteParams.Add("commodity", commodity);
            }
            await conn.ExecuteAsync(deleteSql.ToString(), deleteParams, txn);

            // Insert new rows
            const string insertSql = """
                INSERT INTO [dataexchange].ShipmentHistory
                    (gcid, lastUpdated, [lastUpdatedTimezone-offset], lastUpdatedTicks,
                     shipmentDate, commodity, orderNbr,
                     modelVersion, storageFormat, storageSchema, snapHash, snapshot)
                VALUES
                    (@gcid, @lastUpdated, @lastUpdatedTzOffset, @lastUpdatedTicks,
                     @shipmentDate, @commodity, @orderNbr,
                     @modelVersion, @storageFormat, @storageSchema, @snapHash, @snapshot)
                """;

            foreach (var line in lines)
            {
                await conn.ExecuteAsync(insertSql, new
                {
                    gcid,
                    lastUpdated = refreshDateTime,
                    lastUpdatedTzOffset = refreshDateTime.ToString("o"),
                    lastUpdatedTicks = refreshDateTime.Ticks,
                    shipmentDate = line.Ship_Date,
                    commodity,
                    orderNbr = line.OrderId ?? "",
                    modelVersion = "1.0.0",
                    storageFormat = "json",
                    storageSchema = nameof(NABCShipSummaryLine),
                    snapHash = "",
                    snapshot = JsonSerializer.Serialize(line)
                }, txn);
            }

            txn.Commit();
            return DbResult<string>.Create("Ok", "Ok", messages: [$"{lines.Count} lines updated."]);
        }
        catch (Exception ex)
        {
            return DbResult<string>.Create("", "Error", true, [ex.Message]);
        }
    }

    // ── Replacement Filter ───────────────────────────────────────────────────

    public async Task<DbResult<ValueReplacementFilter>> FetchValueReplacementFilter(string gcid, string filterType)
    {
        const string sql = "SELECT snapshot FROM [dataexchange].ReplacementFilter WHERE gcid=@gcid AND filterType=@filterType";
        var dp = new DynamicParameters();
        dp.Add("gcid", gcid);
        dp.Add("filterType", filterType);

        return await FetchSnapshot<ValueReplacementFilter>(sql, dp, useReadReplica: true);
    }

    public async Task<DbResult<string>> PostValueReplacementFilter(string gcid, ValueReplacementFilter filter, DateTime refreshDateTime)
    {
        try
        {
            using var conn = new SqlConnection(_writeConnString);
            await conn.OpenAsync();
            using var txn = conn.BeginTransaction();

            // Delete existing
            await conn.ExecuteAsync(
                "DELETE FROM [dataexchange].ReplacementFilter WHERE gcid=@gcid AND filterType=@filterType",
                new { gcid, filterType = filter.Title }, txn);

            // Insert new
            const string insertSql = """
                INSERT INTO [dataexchange].ReplacementFilter
                    (gcid, lastUpdated, [lastUpdatedTimezone-offset], lastUpdatedTicks,
                     filterType,
                     modelVersion, storageFormat, storageSchema, snapHash, snapshot)
                VALUES
                    (@gcid, @lastUpdated, @lastUpdatedTzOffset, @lastUpdatedTicks,
                     @filterType,
                     @modelVersion, @storageFormat, @storageSchema, @snapHash, @snapshot)
                """;

            await conn.ExecuteAsync(insertSql, new
            {
                gcid,
                lastUpdated = refreshDateTime,
                lastUpdatedTzOffset = refreshDateTime.ToString("o"),
                lastUpdatedTicks = refreshDateTime.Ticks,
                filterType = filter.Title,
                modelVersion = "1.0.0",
                storageFormat = "json",
                storageSchema = nameof(ValueReplacementFilter),
                snapHash = "",
                snapshot = JsonSerializer.Serialize(filter)
            }, txn);

            txn.Commit();
            return DbResult<string>.Create("Ok", "Ok");
        }
        catch (Exception ex)
        {
            return DbResult<string>.Create("", "Error", true, [ex.Message]);
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private async Task<DbResult<List<T>>> FetchSnapshotList<T>(string sql, DynamicParameters dp, bool useReadReplica = false)
    {
        try
        {
            var connStr = useReadReplica ? _readConnString : _writeConnString;
            using var conn = new SqlConnection(connStr);
            var rows = await conn.QueryAsync<string>(sql, dp);
            var results = rows
                .Select(json => JsonSerializer.Deserialize<T>(json))
                .Where(item => item != null)
                .Select(item => item!)
                .ToList();
            return DbResult<List<T>>.Create(results, "Ok");
        }
        catch (Exception ex)
        {
            return DbResult<List<T>>.Create([], "Error", true, [ex.Message]);
        }
    }

    private async Task<DbResult<T>> FetchSnapshot<T>(string sql, DynamicParameters dp, bool useReadReplica = false)
    {
        try
        {
            var connStr = useReadReplica ? _readConnString : _writeConnString;
            using var conn = new SqlConnection(connStr);
            var json = await conn.QueryFirstOrDefaultAsync<string>(sql, dp);
            if (json == null)
                return DbResult<T>.Create(default!, "NotFound", true, ["Record not found."], isRecordNotFound: true);
            var result = JsonSerializer.Deserialize<T>(json);
            return DbResult<T>.Create(result!, "Ok");
        }
        catch (Exception ex)
        {
            return DbResult<T>.Create(default!, "Error", true, [ex.Message]);
        }
    }
}
