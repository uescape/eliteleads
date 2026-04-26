namespace EliteLeads.API.Authorization;

/// <summary>
/// Carries the validated API key metadata that was resolved during request authentication.
/// Stored in <see cref="Microsoft.AspNetCore.Http.HttpContext.Items"/> under the key
/// <see cref="HttpContextItemKey"/> so downstream controllers can read AgencyId
/// without querying the database again.
/// </summary>
public class ApiKeyContext
{
    /// <summary>Key used to store/retrieve this object from <c>HttpContext.Items</c>.</summary>
    public const string HttpContextItemKey = "ApiKeyContext";

    /// <summary>Primary key of the validated <c>ApiKey</c> record.</summary>
    public long ApiKeyId { get; init; }

    /// <summary>Agency that owns the validated API key.</summary>
    public long AgencyId { get; init; }
}
