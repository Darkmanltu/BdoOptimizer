using BdoOptimizer.Services;
using BdoOptimizer.Source;
using Microsoft.AspNetCore.Mvc;

namespace BdoOptimizer.Controllers;

[ApiController]
[Route("api/market")]
public sealed class MarketController(IMarketSource marketSource, IMarketSyncService marketSyncService)
    : ControllerBase
{
    [HttpGet("preview")]
    [ProducesResponseType(typeof(MarketPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Preview(CancellationToken cancellationToken)
    {
        try
        {
            var items = await marketSource.FetchItemsAsync(cancellationToken);
            return Ok(new MarketPreviewResponse(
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

    [HttpPost("sync")]
    [ProducesResponseType(typeof(MarketSyncResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Sync(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await marketSyncService.SyncAsync(cancellationToken));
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

public sealed record MarketPreviewResponse(
    string Source,
    int ItemCount,
    IReadOnlyList<ExternalMarketItem> Sample);
