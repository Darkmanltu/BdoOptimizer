namespace BdoOptimizer.Models;

public sealed class Item
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public long? Price { get; set; }

    public DateTimeOffset? PriceUpdatedAt { get; set; }

    public List<Recipe> Recipes { get; set; } = [];

    public List<RecipeIngredient> RecipeIngredients { get; set; } = [];
}
