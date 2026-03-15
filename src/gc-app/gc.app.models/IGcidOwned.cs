namespace gc.app.models;

/// <summary>
/// Implemented by request body models that carry a gcid.
/// Used by ValidateGcidClaimAttribute to confirm the body gcid
/// matches the client_gcid JWT claim.
/// </summary>
public interface IGcidOwned
{
    string Gcid { get; }
}
