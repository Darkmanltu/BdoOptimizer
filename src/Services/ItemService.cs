using BdoOptimizer.Data;
using BdoOptimizer.Models;
using Microsoft.EntityFrameworkCore;

namespace BdoOptimizer.Services;

public sealed class ItemService(AppDbContext db) : IItemService
{
    public async Task<Item?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await db.Items
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
    }
}
