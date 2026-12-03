using System.ComponentModel.DataAnnotations;
using BdoOptimizer.Contracts;
using BdoOptimizer.Services;
using Microsoft.AspNetCore.Mvc;

namespace BdoOptimizer.Controllers;

[ApiController]
[Route("api/recipes")]
public sealed class RecipesController(IRecipeService recipeService) : ServiceController
{
    [HttpGet("search")]
    [ProducesResponseType(typeof(PagedResponse<RecipeSearchResult>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<RecipeSearchResult>>> Search(
        [FromQuery] string? name = null,
        [FromQuery, Range(1, int.MaxValue)] int? ingredientItemId = null,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await recipeService.SearchAsync(name, ingredientItemId, page, pageSize, cancellationToken));

    [HttpGet]
    public async Task<ActionResult<PagedResponse<RecipeResponse>>> GetPaged(
        [FromQuery, Range(1, int.MaxValue)] int page = 1, [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await recipeService.GetPagedAsync(page, pageSize, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RecipeResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var recipe = await recipeService.GetByIdAsync(id, cancellationToken);
        return recipe is null ? NotFound() : Ok(recipe);
    }

    [HttpPost]
    public async Task<IActionResult> Create(RecipeRequest request, CancellationToken cancellationToken)
    {
        var (result, id) = await recipeService.CreateAsync(request, cancellationToken);
        if (result.Status != ServiceStatus.Success)
            return ToActionResult(result);
        return CreatedAtAction(nameof(GetById), new { id }, await recipeService.GetByIdAsync(id, cancellationToken));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, RecipeRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await recipeService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        ToActionResult(await recipeService.DeleteAsync(id, cancellationToken));

    [HttpGet("{id:int}/ingredients/{itemId:int}")]
    public async Task<ActionResult<RecipeIngredientResponse>> GetIngredient(int id, int itemId, CancellationToken cancellationToken)
    {
        var recipe = await recipeService.GetByIdAsync(id, cancellationToken);
        var ingredient = recipe?.Ingredients.FirstOrDefault(i => i.ItemId == itemId);
        return ingredient is null ? NotFound() : Ok(ingredient);
    }

    [HttpPut("{id:int}/ingredients/{itemId:int}")]
    public async Task<IActionResult> SetIngredient(int id, [Range(1, int.MaxValue)] int itemId,
        SetIngredientRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await recipeService.SetIngredientAsync(id, itemId, request.Quantity, cancellationToken));

    [HttpDelete("{id:int}/ingredients/{itemId:int}")]
    public async Task<IActionResult> DeleteIngredient(int id, int itemId, CancellationToken cancellationToken) =>
        ToActionResult(await recipeService.DeleteIngredientAsync(id, itemId, cancellationToken));
}
