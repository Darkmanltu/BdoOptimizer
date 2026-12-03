using System.ComponentModel.DataAnnotations;

namespace BdoOptimizer.Contracts;

public sealed record ItemResponse(int Id, string Name, string? Description, long? Price, DateTimeOffset? PriceUpdatedAt);

public sealed record CreateItemRequest(
    [Range(1, int.MaxValue)] int Id,
    [Required, StringLength(200)] string Name,
    [StringLength(2000)] string? Description,
    [Range(0, long.MaxValue)] long? Price);

public sealed record UpdateItemRequest(
    [Required, StringLength(200)] string Name,
    [StringLength(2000)] string? Description,
    [Range(0, long.MaxValue)] long? Price);

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
