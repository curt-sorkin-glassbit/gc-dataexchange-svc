namespace gc.app.models;

/// <summary>
/// Implemented by request body models that carry an app identifier.
/// Used by ValidateGcidClaimAttribute to confirm the body app
/// matches the route app parameter.
/// </summary>
public interface IAppOwned
{
    string App { get; }
}
