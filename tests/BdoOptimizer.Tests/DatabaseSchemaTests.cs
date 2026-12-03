using BdoOptimizer.Data;
using BdoOptimizer.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace BdoOptimizer.Tests;

public sealed class DatabaseSchemaTests
{
    [Fact]
    public async Task PersistsRelatedEntitiesAndNullableMarketPrice()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateContext(connection);
        await db.Database.EnsureCreatedAsync();

        var output = new Item { Id = 123, Name = "Output" };
        var ingredient = new Item { Id = 456, Name = "Ingredient", Price = 100 };
        var recipe = new Recipe
        {
            Name = "Recipe",
            OutputItem = output,
            OutputQuantity = 2,
            Ingredients = [new RecipeIngredient { Item = ingredient, Quantity = 3 }]
        };
        db.Recipes.Add(recipe);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var saved = await db.Recipes.Include(r => r.OutputItem)
            .Include(r => r.Ingredients).ThenInclude(i => i.Item).SingleAsync();
        Assert.Equal(123, saved.OutputItem.Id);
        Assert.Null(saved.OutputItem.Price);
        Assert.Null(saved.OutputItem.PriceUpdatedAt);
        Assert.Equal(456, Assert.Single(saved.Ingredients).Item.Id);
    }

    [Theory]
    [InlineData("INSERT INTO \"Recipes\" (\"Name\", \"OutputItemId\", \"OutputQuantity\", \"CraftExp\", \"FromStation\") VALUES ('Bad', 1, 0, 0, 0)")]
    [InlineData("INSERT INTO \"Recipes\" (\"Name\", \"OutputItemId\", \"OutputQuantity\", \"CraftExp\", \"FromStation\") VALUES ('Bad', 999, 1, 0, 0)")]
    [InlineData("INSERT INTO \"RecipeIngredients\" (\"RecipeId\", \"ItemId\", \"Quantity\") VALUES (1, 1, 0)")]
    [InlineData("INSERT INTO \"RecipeIngredients\" (\"RecipeId\", \"ItemId\", \"Quantity\") VALUES (1, 999, 1)")]
    [InlineData("DELETE FROM \"Items\" WHERE \"Id\" = 1")]
    public async Task RejectsInvalidQuantitiesAndBrokenReferences(string statement)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateContext(connection);
        await db.Database.EnsureCreatedAsync();
        await db.Database.ExecuteSqlRawAsync("INSERT INTO \"Items\" (\"Id\", \"Name\") VALUES (1, 'Item')");
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO \"Recipes\" (\"Id\", \"Name\", \"OutputItemId\", \"OutputQuantity\", \"CraftExp\", \"FromStation\") VALUES (1, 'Recipe', 1, 1, 0, 0)");

        await Assert.ThrowsAsync<SqliteException>(() => db.Database.ExecuteSqlRawAsync(statement));
    }

    [Fact]
    public async Task DeletingRecipeCascadesIngredientsButPreservesItems()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateContext(connection);
        await db.Database.EnsureCreatedAsync();
        await db.Database.ExecuteSqlRawAsync("INSERT INTO \"Items\" (\"Id\", \"Name\") VALUES (1, 'Item')");
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO \"Recipes\" (\"Id\", \"Name\", \"OutputItemId\", \"OutputQuantity\", \"CraftExp\", \"FromStation\") VALUES (1, 'Recipe', 1, 1, 0, 0)");
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO \"RecipeIngredients\" (\"RecipeId\", \"ItemId\", \"Quantity\") VALUES (1, 1, 1)");

        await db.Database.ExecuteSqlRawAsync("DELETE FROM \"Recipes\" WHERE \"Id\" = 1");

        Assert.Empty(await db.RecipeIngredients.ToListAsync());
        Assert.Single(await db.Items.ToListAsync());
    }

    [Fact]
    public void ModelConfiguresIdsNamesAndIndexes()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        using var db = CreateContext(connection);
        var item = db.Model.FindEntityType(typeof(Item))!;
        var recipe = db.Model.FindEntityType(typeof(Recipe))!;

        Assert.Equal(ValueGenerated.Never, item.FindProperty(nameof(Item.Id))!.ValueGenerated);
        Assert.Equal(200, item.FindProperty(nameof(Item.Name))!.GetMaxLength());
        Assert.Equal(200, recipe.FindProperty(nameof(Recipe.Name))!.GetMaxLength());
        Assert.False(recipe.FindProperty(nameof(Recipe.Name))!.IsNullable);
        Assert.Contains(item.GetIndexes(), index => index.Properties.Select(p => p.Name).SequenceEqual([nameof(Item.Name)]));
        Assert.Contains(recipe.GetIndexes(), index => index.Properties.Select(p => p.Name).SequenceEqual([nameof(Recipe.Name)]));
        Assert.Contains(recipe.GetIndexes(), index => index.Properties.Select(p => p.Name).SequenceEqual([nameof(Recipe.OutputItemId)]));
    }

    private static AppDbContext CreateContext(SqliteConnection connection) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
}
