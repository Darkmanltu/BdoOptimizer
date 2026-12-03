using BdoOptimizer.Contracts;
using BdoOptimizer.Data;
using BdoOptimizer.Models;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BdoOptimizer.Services;

public sealed class ItemService(AppDbContext db) : IItemService
{
    private static readonly Expression<Func<Item, ItemResponse>> ItemProjection =
        item => new ItemResponse(item.Id, item.Name, item.Description, item.Price, item.PriceUpdatedAt);

    public async Task<PagedResponse<ItemResponse>> GetPagedAsync(string? name, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = db.Items.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(name))
            query = query.Where(item => item.Name.Contains(name));
        var count = await query.CountAsync(cancellationToken);
        var offset = ((long)page - 1) * pageSize;
        var items = offset > int.MaxValue ? [] : await query.OrderBy(item => item.Id)
            .Skip((int)offset).Take(pageSize).Select(ItemProjection).ToListAsync(cancellationToken);
        return new(items, page, pageSize, count);
    }

    public Task<ItemResponse?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        db.Items.AsNoTracking().Where(item => item.Id == id).Select(ItemProjection).FirstOrDefaultAsync(cancellationToken);

    public async Task<ServiceResult> CreateAsync(CreateItemRequest request, CancellationToken cancellationToken)
    {
        if (await db.Items.AnyAsync(item => item.Id == request.Id, cancellationToken))
            return ServiceResult.Conflict("An item with this ID already exists.");
        db.Items.Add(new Item
        {
            Id = request.Id, Name = request.Name, Description = request.Description, Price = request.Price,
            PriceUpdatedAt = request.Price.HasValue ? DateTimeOffset.UtcNow : null
        });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "PK_Items" })
        {
            return ServiceResult.Conflict("An item with this ID already exists.");
        }
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(int id, UpdateItemRequest request, CancellationToken cancellationToken)
    {
        var item = await db.Items.FindAsync([id], cancellationToken);
        if (item is null)
            return ServiceResult.NotFound("Item not found.");
        item.Name = request.Name;
        item.Description = request.Description;
        if (item.Price != request.Price)
        {
            item.Price = request.Price;
            item.PriceUpdatedAt = request.Price.HasValue ? DateTimeOffset.UtcNow : null;
        }
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.NotFound("Item not found.");
        }
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var item = await db.Items.FindAsync([id], cancellationToken);
        if (item is null)
            return ServiceResult.NotFound("Item not found.");
        if (await db.Recipes.AnyAsync(recipe => recipe.OutputItemId == id, cancellationToken) ||
            await db.RecipeIngredients.AnyAsync(ingredient => ingredient.ItemId == id, cancellationToken))
            return ServiceResult.Conflict("Item is used by a recipe.");
        db.Items.Remove(item);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.NotFound("Item not found.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            return ServiceResult.Conflict("Item is used by a recipe.");
        }
        return ServiceResult.Success();
    }
}
