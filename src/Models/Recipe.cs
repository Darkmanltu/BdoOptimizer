namespace BdoOptimizer.Models;

public sealed class Recipe
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int OutputItemId { get; set; }

    public Item OutputItem { get; set; } = null!;

    public int OutputQuantity { get; set; } = 1;

    public int CraftExp { get; set; }

    public bool FromStation { get; set; }

    public List<RecipeIngredient> Ingredients { get; set; } = [];
}