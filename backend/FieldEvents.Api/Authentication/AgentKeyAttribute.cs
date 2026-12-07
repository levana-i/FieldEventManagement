using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FieldEvents.Api.Authentication;

/// <summary>Requires a valid X-Agent-Key header, compared to the configured Agent:ApiKey.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AgentKeyAttribute : Attribute, IAuthorizationFilter
{
    public const string HeaderName = "X-Agent-Key";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var configuredKey = context.HttpContext.RequestServices
            .GetRequiredService<IConfiguration>()["Agent:ApiKey"];
        var providedKey = context.HttpContext.Request.Headers[HeaderName].ToString();

        if (string.IsNullOrEmpty(configuredKey) || string.IsNullOrEmpty(providedKey)
            || !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(providedKey), Encoding.UTF8.GetBytes(configuredKey)))
        {
            context.Result = new UnauthorizedResult();
        }
    }
}
