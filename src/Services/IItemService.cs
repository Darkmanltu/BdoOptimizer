using BdoOptimizer.Contracts;

namespace BdoOptimizer.Services;

public interface IItemService
{
    Task<PagedResponse<ItemResponse>> GetPagedAsync(string? name, int page, int pageSize, CancellationToken cancellationToken);
    Task<ItemResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<ServiceResult> CreateAsync(CreateItemRequest request, CancellationToken cancellationToken);
    Task<ServiceResult> UpdateAsync(int id, UpdateItemRequest request, CancellationToken cancellationToken);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken);
}
