using BdoOptimizer.Source;
using Microsoft.AspNetCore.Mvc;

namespace BdoOptimizer.Controllers;

[ApiController]
[Route("api/mktest")]
public sealed class MarketTestController(IMarketSource marketSource) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(MarketTestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Fetch(CancellationToken cancellationToken)
    {
        try
        {
            var items = await marketSource.FetchItemsAsync(cancellationToken);
            return Ok(new MarketTestResponse(
                marketSource.GetType().Name,
                items.Count,
                items.Take(5).ToArray()));
        }
        catch (MarketSourceUnavailableException ex)
        {
            return Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "Market source unavailable",
                detail: ex.Message);
        }
    }
}

public sealed record MarketTestResponse(
    string Source,
    int ItemCount,
    IReadOnlyList<ExternalMarketItem> Sample);
