using BdoOptimizer.Models;

namespace BdoOptimizer.Services;

public interface IItemService
{
    Task<Item?> GetByIdAsync(int id, CancellationToken cancellationToken);
}
