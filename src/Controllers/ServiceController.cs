using BdoOptimizer.Services;
using Microsoft.AspNetCore.Mvc;

namespace BdoOptimizer.Controllers;

public abstract class ServiceController : ControllerBase
{
    protected IActionResult ToActionResult(ServiceResult result) => result.Status switch
    {
        ServiceStatus.Success => NoContent(),
        ServiceStatus.NotFound => Problem(statusCode: StatusCodes.Status404NotFound, detail: result.Error),
        ServiceStatus.Conflict => Problem(statusCode: StatusCodes.Status409Conflict, detail: result.Error),
        ServiceStatus.Invalid => Problem(statusCode: StatusCodes.Status400BadRequest, detail: result.Error),
        _ => throw new InvalidOperationException($"Unexpected service status: {result.Status}")
    };
}
