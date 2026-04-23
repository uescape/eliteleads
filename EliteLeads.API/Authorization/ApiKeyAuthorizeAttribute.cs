using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace EliteLeads.API.Authorization;

/// <summary>
/// Action filter attribute that authenticates requests via the <c>X-API-Key</c> HTTP header.
/// Works independently of JWT — intended for machine-to-machine inbound endpoints only.
///
/// <para>Usage: decorate a controller or action with <c>[ApiKeyAuthorize]</c>.</para>
///
/// <para>On success the validated key context is stored in
/// <see cref="ApiKeyContext.HttpContextItemKey"/> so the controller can read AgencyId
/// without re-querying the database.</para>
///
/// <para>Error responses:</para>
/// <list type="bullet">
///   <item>401 – Header absent or key validation failed.</item>
/// </list>
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public class ApiKeyAuthorizeAttribute : Attribute, IAsyncActionFilter
{
    /// <summary>Name of the HTTP header that must carry the API key.</summary>
    public const string HeaderName = "X-API-Key";

    /// <inheritdoc />
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // ── Extract header ────────────────────────────────────────────────────
        if (!context.HttpContext.Request.Headers.TryGetValue(HeaderName, out var rawKey)
            || string.IsNullOrWhiteSpace(rawKey))
        {
            context.Result = new UnauthorizedObjectResult(new
            {
                success = false,
                message = $"Missing required header: {HeaderName}."
            });
            return;
        }

        // ── Resolve service ───────────────────────────────────────────────────
        var apiKeyService = context.HttpContext.RequestServices
            .GetRequiredService<IApiKeyService>();

        // ── Validate key ──────────────────────────────────────────────────────
        var apiKey = await apiKeyService.ValidateKeyAsync(rawKey.ToString());

        if (apiKey == null)
        {
            context.Result = new UnauthorizedObjectResult(new
            {
                success = false,
                message = "Invalid or revoked API key."
            });
            return;
        }

        // ── Agency must be set on the key ─────────────────────────────────────
        if (!apiKey.AgencyId.HasValue)
        {
            context.Result = new UnauthorizedObjectResult(new
            {
                success = false,
                message = "API key is not associated with an agency."
            });
            return;
        }

        // ── Store context for controller use ──────────────────────────────────
        context.HttpContext.Items[ApiKeyContext.HttpContextItemKey] = new ApiKeyContext
        {
            ApiKeyId = apiKey.ApiKeyId,
            AgencyId = apiKey.AgencyId.Value
        };

        // Fire-and-forget last-used update (non-blocking; failure is non-fatal)
        _ = apiKeyService.RecordKeyUsageAsync(apiKey.ApiKeyId);

        await next();
    }
}
