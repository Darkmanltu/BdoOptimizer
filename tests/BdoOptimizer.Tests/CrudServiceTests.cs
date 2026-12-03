using BdoOptimizer.Contracts;
using BdoOptimizer.Data;
using BdoOptimizer.Models;
using BdoOptimizer.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BdoOptimizer.Tests;

public sealed class CrudServiceTests
{
    [Fact]
    public async Task ItemCrudSupportsPagingFilteringAndConflicts()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = await CreateContextAsync(connection);
        var service = new ItemService(db);
        Assert.Equal(ServiceStatus.Success, (await service.CreateAsync(new(1, "Beer", null, 25), default)).Status);
        Assert.Equal(ServiceStatus.Success, (await service.CreateAsync(new(2, "Beer ingredient", null, null), default)).Status);
        Assert.Equal(ServiceStatus.Success, (await service.CreateAsync(new(3, "Wine", null, null), default)).Status);
        Assert.Equal(ServiceStatus.Conflict, (await service.CreateAsync(new(1, "Duplicate", null, null), default)).Status);
        var page = await service.GetPagedAsync("Beer", 2, 1, default);
        Assert.Equal(2, page.TotalCount);
        Assert.Equal(2, Assert.Single(page.Items).Id);
        Assert.Empty((await service.GetPagedAsync(null, int.MaxValue, 100, default)).Items);
        var originalTimestamp = (await service.GetByIdAsync(1, default))!.PriceUpdatedAt;
        Assert.NotNull(originalTimestamp);
        Assert.Equal(ServiceStatus.Success, (await service.UpdateAsync(1, new("Ale", "Description", 25), default)).Status);
        Assert.Equal(originalTimestamp, (await service.GetByIdAsync(1, default))!.PriceUpdatedAt);
        Assert.Equal(ServiceStatus.Success, (await service.UpdateAsync(1, new("Ale", null, null), default)).Status);
        Assert.Null((await service.GetByIdAsync(1, default))!.Price);
        Assert.Null((await service.GetByIdAsync(1, default))!.PriceUpdatedAt);
        Assert.Equal(ServiceStatus.NotFound, (await service.UpdateAsync(999, new("Missing", null, null), default)).Status);
        Assert.Equal(ServiceStatus.Success, (await service.DeleteAsync(3, default)).Status);
        Assert.Equal(ServiceStatus.NotFound, (await service.DeleteAsync(3, default)).Status);
    }

    [Fact]
    public async Task RecipeCrudReplacesIngredientsAndProtectsReferencedItems()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = await CreateContextAsync(connection);
        db.Items.AddRange(Enumerable.Range(1, 4).Select(id => new Item { Id = id, Name = $"Item {id}" }));
        await db.SaveChangesAsync();
        var recipes = new RecipeService(db);
        var items = new ItemService(db);

        var (created, id) = await recipes.CreateAsync(Request(1, (2, 2), (3, 3)), default);
        Assert.Equal(ServiceStatus.Success, created.Status);
        Assert.True(id > 0);
        Assert.Equal(ServiceStatus.Conflict, (await items.DeleteAsync(1, default)).Status);
        Assert.Equal(ServiceStatus.Conflict, (await items.DeleteAsync(2, default)).Status);
        var saved = await recipes.GetByIdAsync(id, default);
        Assert.Equal(1, saved!.OutputItem.Id);
        Assert.Equal(2, saved.Ingredients.Count);
        Assert.Equal(1, (await recipes.GetPagedAsync(1, 20, default)).TotalCount);

        Assert.Equal(ServiceStatus.Success, (await recipes.UpdateAsync(id, Request(1, (2, 5), (4, 1)), default)).Status);
        db.ChangeTracker.Clear();
        saved = await recipes.GetByIdAsync(id, default);
        Assert.Equal([2, 4], saved!.Ingredients.Select(i => i.ItemId));
        Assert.Equal(5, saved.Ingredients[0].Quantity);
        Assert.Equal(ServiceStatus.Success, (await recipes.SetIngredientAsync(id, 3, 7, default)).Status);
        Assert.Equal(ServiceStatus.Success, (await recipes.SetIngredientAsync(id, 3, 8, default)).Status);
        Assert.Equal(ServiceStatus.Success, (await recipes.DeleteIngredientAsync(id, 4, default)).Status);
        Assert.Equal(ServiceStatus.Success, (await recipes.DeleteIngredientAsync(id, 3, default)).Status);
        Assert.Equal(ServiceStatus.Invalid, (await recipes.DeleteIngredientAsync(id, 2, default)).Status);
        Assert.Equal(ServiceStatus.NotFound, (await recipes.DeleteIngredientAsync(id, 4, default)).Status);
        Assert.Equal(ServiceStatus.Success, (await recipes.DeleteAsync(id, default)).Status);
        Assert.Empty(await db.RecipeIngredients.ToListAsync());
        Assert.Equal(ServiceStatus.Success, (await items.DeleteAsync(1, default)).Status);
        Assert.Equal(ServiceStatus.NotFound, (await recipes.DeleteAsync(id, default)).Status);
    }

    [Fact]
    public async Task RecipeValidationRejectsInvalidInputsWithoutChangingExistingRecipe()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = await CreateContextAsync(connection);
        db.Items.AddRange(new Item { Id = 1, Name = "Output" }, new Item { Id = 2, Name = "Ingredient" });
        await db.SaveChangesAsync();
        var service = new RecipeService(db);
        var (result, id) = await service.CreateAsync(Request(1, (2, 1)), default);
        Assert.Equal(ServiceStatus.Success, result.Status);
        Assert.Equal(ServiceStatus.Invalid, (await service.CreateAsync(Request(1), default)).Result.Status);
        Assert.Equal(ServiceStatus.Invalid, (await service.CreateAsync(Request(1, (2, 1), (2, 2)), default)).Result.Status);
        Assert.Equal(ServiceStatus.Invalid, (await service.CreateAsync(Request(1, (1, 1)), default)).Result.Status);
        Assert.Equal(ServiceStatus.Invalid, (await service.CreateAsync(Request(1, (2, 0)), default)).Result.Status);
        Assert.Equal(ServiceStatus.Invalid, (await service.CreateAsync(new RecipeRequest
        {
            Name = "Invalid", OutputItemId = 1, OutputQuantity = 1, Ingredients = [null]
        }, default)).Result.Status);
        Assert.Equal(ServiceStatus.NotFound, (await service.CreateAsync(Request(99, (2, 1)), default)).Result.Status);
        Assert.Equal(ServiceStatus.NotFound, (await service.UpdateAsync(id, Request(1, (99, 1)), default)).Status);
        Assert.Equal(ServiceStatus.NotFound, (await service.UpdateAsync(999, Request(1, (2, 1)), default)).Status);
        Assert.Equal(ServiceStatus.Invalid, (await service.SetIngredientAsync(id, 1, 1, default)).Status);
        Assert.Equal(ServiceStatus.Invalid, (await service.SetIngredientAsync(id, 2, 0, default)).Status);
        Assert.Equal(ServiceStatus.NotFound, (await service.SetIngredientAsync(id, 99, 1, default)).Status);
        Assert.Equal(ServiceStatus.NotFound, (await service.SetIngredientAsync(999, 2, 1, default)).Status);
        db.ChangeTracker.Clear();
        Assert.Equal(2, Assert.Single((await service.GetByIdAsync(id, default))!.Ingredients).ItemId);
    }

    private static RecipeRequest Request(int outputId, params (int ItemId, int Quantity)[] ingredients) => new()
    {
        Name = "Recipe",
        OutputItemId = outputId,
        OutputQuantity = 1,
        Ingredients = ingredients.Select(i => new RecipeIngredientRequest(i.ItemId, i.Quantity)).ToList<RecipeIngredientRequest?>()
    };

    private static async Task<AppDbContext> CreateContextAsync(SqliteConnection connection)
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }
}
