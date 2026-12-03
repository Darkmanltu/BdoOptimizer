using System.Net;
using System.Net.Http.Json;
using BdoOptimizer.Contracts;
using BdoOptimizer.Controllers;
using BdoOptimizer.Data;
using BdoOptimizer.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BdoOptimizer.Tests;

public sealed class CrudApiTests
{
    [Fact]
    public async Task HttpCrudValidatesModelsAndMaintainsRelationships()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        using var server = new TestServer(new WebHostBuilder()
            .ConfigureServices(services =>
            {
                services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
                services.AddScoped<IItemService, ItemService>();
                services.AddScoped<IRecipeService, RecipeService>();
                services.AddControllers().AddApplicationPart(typeof(ItemsController).Assembly);
                services.AddProblemDetails();
            })
            .Configure(app =>
            {
                app.UseExceptionHandler();
                app.UseRouting();
                app.UseEndpoints(endpoints => endpoints.MapControllers());
            }));
        using (var scope = server.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync();
        using var client = server.CreateClient();

        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/items", new { id = 1, name = "Output", price = 100 })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/items", new { id = 2, name = "Ingredient", price = 20 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/items", new { id = 1, name = "Duplicate" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/items", new { id = 3, name = "Bad", price = -1 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/items?page=0")).StatusCode);

        var recipe = new
        {
            name = "Recipe", outputItemId = 1, outputQuantity = 2,
            ingredients = new[] { new { itemId = 2, quantity = 3 } }
        };
        var response = await client.PostAsJsonAsync("/api/recipes", recipe);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var saved = await response.Content.ReadFromJsonAsync<RecipeResponse>();
        Assert.NotNull(saved);
        Assert.Single(saved.Ingredients);
        var recipeUrl = $"/api/recipes/{saved.Id}";

        var searchResponse = await client.GetAsync("/api/recipes/search?name=ecip&ingredientItemId=2");
        Assert.Equal(HttpStatusCode.OK, searchResponse.StatusCode);
        var search = await searchResponse.Content.ReadFromJsonAsync<PagedResponse<RecipeSearchResult>>();
        var searchResult = Assert.Single(search!.Items);
        Assert.Equal("Output", searchResult.OutputItem.Name);
        Assert.Equal(60m, searchResult.IngredientCost);
        Assert.Equal(200m, searchResult.OutputValue);
        Assert.Equal(140m, searchResult.EstimatedProfit);

        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync("/api/items/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync("/api/items/2")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/recipes",
            new { name = "Invalid", outputItemId = 1, outputQuantity = 1, ingredients = new[] { new { itemId = 2, quantity = 0 } } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/recipes",
            new { name = "Invalid", outputItemId = 1, outputQuantity = 1, ingredients = new object?[] { null } })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/api/recipes",
            new { name = "Invalid", outputItemId = 1, outputQuantity = 1, ingredients = new[] { new { itemId = 999, quantity = 1 } } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"{recipeUrl}/ingredients/2", new { quantity = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.DeleteAsync($"{recipeUrl}/ingredients/2")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(recipeUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(recipeUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync("/api/items/1")).StatusCode);
    }
}
