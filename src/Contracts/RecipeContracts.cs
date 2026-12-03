using System.ComponentModel.DataAnnotations;

namespace BdoOptimizer.Contracts;

public sealed record RecipeIngredientResponse(int ItemId, string Name, int Quantity, long? UnitPrice);

public sealed record RecipeResponse(
    int Id, string Name, ItemResponse OutputItem, int OutputQuantity, int CraftExp, bool FromStation,
    IReadOnlyList<RecipeIngredientResponse> Ingredients);

public sealed record RecipeSearchItemResponse(int Id, string Name, long? Price);

public sealed record RecipeSearchIngredientResponse(
    int ItemId, string Name, int Quantity, long? UnitPrice, decimal? TotalPrice);

public sealed record RecipeSearchResult(
    int Id, string Name, int OutputQuantity, int CraftExp, bool FromStation,
    RecipeSearchItemResponse OutputItem,
    IReadOnlyList<RecipeSearchIngredientResponse> Ingredients,
    decimal? IngredientCost, decimal? OutputValue, decimal? EstimatedProfit);

public sealed record RecipeIngredientRequest(
    [Range(1, int.MaxValue)] int ItemId,
    [Range(1, int.MaxValue)] int Quantity);

public sealed record SetIngredientRequest([Range(1, int.MaxValue)] int Quantity);

public sealed class RecipeRequest : IValidatableObject
{
    [Required, StringLength(200)]
    public string Name { get; init; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int OutputItemId { get; init; }

    [Range(1, int.MaxValue)]
    public int OutputQuantity { get; init; }

    [Range(0, int.MaxValue)]
    public int CraftExp { get; init; }

    public bool FromStation { get; init; }

    [Required, MinLength(1)]
    public List<RecipeIngredientRequest?> Ingredients { get; init; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Ingredients is null)
            yield break;
        if (Ingredients.Any(ingredient => ingredient is null))
            yield return new ValidationResult("Ingredients cannot contain null entries.", [nameof(Ingredients)]);
        var ids = Ingredients.Where(ingredient => ingredient is not null).Select(ingredient => ingredient!.ItemId).ToArray();
        if (ids.Distinct().Count() != ids.Length)
            yield return new ValidationResult("Ingredient items must be unique.", [nameof(Ingredients)]);
        if (ids.Contains(OutputItemId))
            yield return new ValidationResult("The output item cannot be an ingredient.", [nameof(Ingredients)]);
    }
}
