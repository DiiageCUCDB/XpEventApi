using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using DevFest.Api.Options;
using DevFest.Application.Common;
using Microsoft.Extensions.Options;

namespace DevFest.Api.Middleware;

public sealed class RateLimitingMiddleware(
    RequestDelegate next,
    IRateLimiter rateLimiter,
    IOptions<RateLimitingOptions> options)
{
    private readonly RateLimitingOptions _options = options.Value;

    public async Task InvokeAsync(HttpContext context)
    {
        if (!_options.Enabled)
        {
            await next(context);
            return;
        }

        var clientAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(clientAddress)));
        var rule = new RateLimitRule(_options.TokenLimit,
            (double)_options.TokensPerPeriod / _options.ReplenishmentPeriodSeconds);
        var decision = await rateLimiter.ConsumeAsync(key, rule, context.RequestAborted);

        context.Response.Headers["RateLimit-Limit"] = _options.TokenLimit.ToString(CultureInfo.InvariantCulture);
        context.Response.Headers["RateLimit-Remaining"] =
            decision.RemainingTokens.ToString(CultureInfo.InvariantCulture);

        if (decision.Allowed)
        {
            await next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.Response.Headers.RetryAfter = Math.Max(1, decision.RetryAfterSeconds)
            .ToString(CultureInfo.InvariantCulture);
    }
}