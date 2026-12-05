using DatabaseExtensions.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace DevFest.Api.Controllers;

[ApiController]
public abstract class BaseController : ControllerBase
{
    protected ILogger Logger =>
        HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(GetType());

    protected string? ClientIp
    {
        get
        {
            var ip = HttpContext.Connection.RemoteIpAddress;
            if (ip is null) return null;
            return (ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip).ToString();
        }
    }

    protected ActionResult<T> ToActionResult<T>(ServiceResult<T> result) =>
        result.IsSuccess ? Ok(result.Value) : ToProblem(result);

    protected ObjectResult ToProblem(ServiceResult result)
    {
        var status = result.Status switch
        {
            ResultStatus.NotFound => StatusCodes.Status404NotFound,
            ResultStatus.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };

        return Problem(detail: result.Error, statusCode: status);
    }
}