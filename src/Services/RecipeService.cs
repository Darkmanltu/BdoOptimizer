using BdoOptimizer.Contracts;
using BdoOptimizer.Data;
using BdoOptimizer.Models;
using System.Data;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BdoOptimizer.Services;

public sealed class RecipeService(AppDbContext db) : IRecipeService
{
    private static readonly Expression<Func<Recipe, RecipeResponse>> RecipeProjection = recipe => new RecipeResponse(
        recipe.Id, recipe.Name,
        new ItemResponse(recipe.OutputItem.Id, recipe.OutputItem.Name, recipe.OutputItem.Description,
            recipe.OutputItem.Price, recipe.OutputItem.PriceUpdatedAt),
        recipe.OutputQuantity, recipe.CraftExp, recipe.FromStation,
        recipe.Ingredients.OrderBy(ingredient => ingredient.ItemId)
            .Select(ingredient => new RecipeIngredientResponse(
                ingredient.ItemId, ingredient.Item.Name, ingredient.Quantity, ingredient.Item.Price)).ToList());

    public async Task<PagedResponse<RecipeResponse>> GetPagedAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var count = await db.Recipes.CountAsync(cancellationToken);
        var offset = ((long)page - 1) * pageSize;
        var recipes = offset > int.MaxValue ? [] : await db.Recipes.AsNoTracking().OrderBy(recipe => recipe.Id)
            .Skip((int)offset).Take(pageSize).Select(RecipeProjection).ToListAsync(cancellationToken);
        return new(recipes, page, pageSize, count);
    }

    public async Task<PagedResponse<RecipeSearchResult>> SearchAsync(
        string? name, int? ingredientItemId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = db.Recipes.AsNoTracking();
        var nameFilter = name?.Trim();
        if (!string.IsNullOrEmpty(nameFilter))
            query = query.Where(recipe => recipe.Name.Contains(nameFilter));
        if (ingredientItemId.HasValue)
            query = query.Where(recipe => recipe.Ingredients.Any(
                ingredient => ingredient.ItemId == ingredientItemId.Value));

        var count = await query.CountAsync(cancellationToken);
        var offset = ((long)page - 1) * pageSize;
        var recipes = offset > int.MaxValue
            ? []
            : await query.OrderBy(recipe => recipe.Id)
                .Skip((int)offset)
                .Take(pageSize)
                .Select(recipe => new RecipeSearchResult(
                    recipe.Id,
                    recipe.Name,
                    recipe.OutputQuantity,
                    recipe.CraftExp,
                    recipe.FromStation,
                    new RecipeSearchItemResponse(
                        recipe.OutputItem.Id, recipe.OutputItem.Name, recipe.OutputItem.Price),
                    recipe.Ingredients.OrderBy(ingredient => ingredient.ItemId)
                        .Select(ingredient => new RecipeSearchIngredientResponse(
                            ingredient.ItemId,
                            ingredient.Item.Name,
                            ingredient.Quantity,
                            ingredient.Item.Price,
                            null))
                        .ToList(),
                    null,
                    null,
                    null))
                .ToListAsync(cancellationToken);

        var results = recipes.Select(recipe =>
        {
            var ingredients = recipe.Ingredients.Select(ingredient => ingredient with
            {
                TotalPrice = ingredient.UnitPrice.HasValue
                    ? (decimal?)ingredient.UnitPrice.Value * ingredient.Quantity
                    : null
            }).ToArray();
            var ingredientCost = ingredients.All(ingredient => ingredient.TotalPrice.HasValue)
                ? ingredients.Sum(ingredient => ingredient.TotalPrice.GetValueOrDefault())
                : (decimal?)null;
            var outputValue = recipe.OutputItem.Price is { } outputPrice
                ? (decimal?)outputPrice * recipe.OutputQuantity
                : null;
            var estimatedProfit = ingredientCost.HasValue && outputValue.HasValue
                ? outputValue.Value - ingredientCost.Value
                : (decimal?)null;

            return recipe with
            {
                Ingredients = ingredients,
                IngredientCost = ingredientCost,
                OutputValue = outputValue,
                EstimatedProfit = estimatedProfit
            };
        }).ToList();

        return new(results, page, pageSize, count);
    }

    public Task<RecipeResponse?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        db.Recipes.AsNoTracking().Where(recipe => recipe.Id == id).Select(RecipeProjection).FirstOrDefaultAsync(cancellationToken);

    public async Task<(ServiceResult Result, int Id)> CreateAsync(RecipeRequest request, CancellationToken cancellationToken)
    {
        var id = 0;
        var result = await ExecuteWriteAsync(async () =>
        {
            var (createResult, createdId) = await CreateCoreAsync(request, cancellationToken);
            id = createdId;
            return createResult;
        }, cancellationToken);
        return (result, id);
    }

    private async Task<(ServiceResult Result, int Id)> CreateCoreAsync(RecipeRequest request, CancellationToken cancellationToken)
    {
        var inputValidation = ValidateIngredients(request);
        if (inputValidation is not null)
            return (inputValidation, 0);
        var validation = await ValidateItemsAsync(request, cancellationToken);
        if (validation is not null)
            return (validation, 0);
        var recipe = new Recipe
        {
            Name = request.Name, OutputItemId = request.OutputItemId, OutputQuantity = request.OutputQuantity,
            CraftExp = request.CraftExp, FromStation = request.FromStation,
            Ingredients = request.Ingredients.Select(i => new RecipeIngredient { ItemId = i!.ItemId, Quantity = i.Quantity }).ToList()
        };
        db.Recipes.Add(recipe);
        var result = await SaveAsync(cancellationToken);
        return (result, recipe.Id);
    }

    public Task<ServiceResult> UpdateAsync(int id, RecipeRequest request, CancellationToken cancellationToken) =>
        ExecuteWriteAsync(() => UpdateCoreAsync(id, request, cancellationToken), cancellationToken);

    private async Task<ServiceResult> UpdateCoreAsync(int id, RecipeRequest request, CancellationToken cancellationToken)
    {
        var recipe = await db.Recipes.Include(r => r.Ingredients).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (recipe is null)
            return ServiceResult.NotFound("Recipe not found.");
        var inputValidation = ValidateIngredients(request);
        if (inputValidation is not null)
            return inputValidation;
        var validation = await ValidateItemsAsync(request, cancellationToken);
        if (validation is not null)
            return validation;

        recipe.Name = request.Name;
        recipe.OutputItemId = request.OutputItemId;
        recipe.OutputQuantity = request.OutputQuantity;
        recipe.CraftExp = request.CraftExp;
        recipe.FromStation = request.FromStation;
        var requested = request.Ingredients.ToDictionary(i => i!.ItemId, i => i!.Quantity);
        foreach (var ingredient in recipe.Ingredients.ToList())
        {
            if (requested.Remove(ingredient.ItemId, out var quantity))
                ingredient.Quantity = quantity;
            else
                db.RecipeIngredients.Remove(ingredient);
        }
        foreach (var (itemId, quantity) in requested)
            recipe.Ingredients.Add(new RecipeIngredient { ItemId = itemId, Quantity = quantity });
        return await SaveAsync(cancellationToken);
    }

    public Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken) =>
        ExecuteWriteAsync(() => DeleteCoreAsync(id, cancellationToken), cancellationToken);

    private async Task<ServiceResult> DeleteCoreAsync(int id, CancellationToken cancellationToken)
    {
        var recipe = await db.Recipes.FindAsync([id], cancellationToken);
        if (recipe is null)
            return ServiceResult.NotFound("Recipe not found.");
        db.Recipes.Remove(recipe);
        return await SaveAsync(cancellationToken);
    }

    public Task<ServiceResult> SetIngredientAsync(int id, int itemId, int quantity, CancellationToken cancellationToken) =>
        ExecuteWriteAsync(() => SetIngredientCoreAsync(id, itemId, quantity, cancellationToken), cancellationToken);

    private async Task<ServiceResult> SetIngredientCoreAsync(int id, int itemId, int quantity, CancellationToken cancellationToken)
    {
        if (itemId <= 0 || quantity <= 0)
            return ServiceResult.Invalid("Ingredient item ID and quantity must be positive.");
        var recipe = await db.Recipes.Include(r => r.Ingredients).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (recipe is null)
            return ServiceResult.NotFound("Recipe not found.");
        if (itemId == recipe.OutputItemId)
            return ServiceResult.Invalid("The output item cannot be an ingredient.");
        if (!await db.Items.AnyAsync(item => item.Id == itemId, cancellationToken))
            return ServiceResult.NotFound("Ingredient item not found.");
        var ingredient = recipe.Ingredients.SingleOrDefault(i => i.ItemId == itemId);
        if (ingredient is null)
            recipe.Ingredients.Add(new RecipeIngredient { ItemId = itemId, Quantity = quantity });
        else
            ingredient.Quantity = quantity;
        return await SaveAsync(cancellationToken);
    }

    public Task<ServiceResult> DeleteIngredientAsync(int id, int itemId, CancellationToken cancellationToken) =>
        ExecuteWriteAsync(() => DeleteIngredientCoreAsync(id, itemId, cancellationToken), cancellationToken);

    private async Task<ServiceResult> DeleteIngredientCoreAsync(int id, int itemId, CancellationToken cancellationToken)
    {
        var recipe = await db.Recipes.Include(r => r.Ingredients).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (recipe is null)
            return ServiceResult.NotFound("Recipe not found.");
        var ingredient = recipe.Ingredients.SingleOrDefault(i => i.ItemId == itemId);
        if (ingredient is null)
            return ServiceResult.NotFound("Ingredient not found.");
        if (recipe.Ingredients.Count == 1)
            return ServiceResult.Invalid("A recipe must have at least one ingredient.");
        db.RecipeIngredients.Remove(ingredient);
        return await SaveAsync(cancellationToken);
    }

    private async Task<ServiceResult?> ValidateItemsAsync(RecipeRequest request, CancellationToken cancellationToken)
    {
        var ids = request.Ingredients.Select(i => i!.ItemId).Append(request.OutputItemId).Distinct().ToArray();
        var count = await db.Items.CountAsync(item => ids.Contains(item.Id), cancellationToken);
        return count == ids.Length ? null : ServiceResult.NotFound("One or more referenced items do not exist.");
    }

    private static ServiceResult? ValidateIngredients(RecipeRequest request)
    {
        if (request.Ingredients is null || request.Ingredients.Count == 0 ||
            request.Ingredients.Any(i => i is null || i.ItemId <= 0 || i.Quantity <= 0))
            return ServiceResult.Invalid("A recipe must have at least one valid ingredient.");
        var ids = request.Ingredients.Select(i => i!.ItemId).ToArray();
        if (ids.Distinct().Count() != ids.Length)
            return ServiceResult.Invalid("Ingredient items must be unique.");
        return ids.Contains(request.OutputItemId)
            ? ServiceResult.Invalid("The output item cannot be an ingredient.")
            : null;
    }

    private async Task<ServiceResult> ExecuteWriteAsync(Func<Task<ServiceResult>> action, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            var result = await action();
            if (result.Status == ServiceStatus.Success)
                await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (PostgresException ex) when (ex.SqlState is PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected)
        {
            return ServiceResult.Conflict("The recipe was modified concurrently. Please retry.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected })
        {
            return ServiceResult.Conflict("The recipe was modified concurrently. Please retry.");
        }
    }

    private async Task<ServiceResult> SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.NotFound("The recipe or ingredient no longer exists.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            return ServiceResult.NotFound("A referenced item or recipe no longer exists.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "PK_RecipeIngredients" })
        {
            return ServiceResult.Conflict("The ingredient was added concurrently.");
        }
        return ServiceResult.Success();
    }
}
