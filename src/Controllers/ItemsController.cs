using System.ComponentModel.DataAnnotations;
using BdoOptimizer.Contracts;
using BdoOptimizer.Services;
using Microsoft.AspNetCore.Mvc;

namespace BdoOptimizer.Controllers;

[ApiController]
[Route("api/items")]
public sealed class ItemsController(IItemService itemService) : ServiceController
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<ItemResponse>>> GetPaged(
        [FromQuery] string? name, [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20, CancellationToken cancellationToken = default) =>
        Ok(await itemService.GetPagedAsync(name, page, pageSize, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ItemResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var item = await itemService.GetByIdAsync(id, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateItemRequest request, CancellationToken cancellationToken)
    {
        var result = await itemService.CreateAsync(request, cancellationToken);
        if (result.Status != ServiceStatus.Success)
            return ToActionResult(result);
        return CreatedAtAction(nameof(GetById), new { id = request.Id },
            await itemService.GetByIdAsync(request.Id, cancellationToken));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateItemRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await itemService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        ToActionResult(await itemService.DeleteAsync(id, cancellationToken));
}
